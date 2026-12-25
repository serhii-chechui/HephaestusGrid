using System;
using System.Collections.Generic;
using Unity.Collections;
using UnityEngine;
using UnityEngine.Rendering;

namespace WTFGames.Hephaestus.Grid
{
    /// <summary>
    /// Renders the map of a <see cref="GridSurface"/> with one compute dispatch and one draw call per frame,
    /// whatever the cell count or shape. A compute shader resolves each cell's style (base grid, highlight
    /// layers, pulse, focus fade, camera culling) into an instance buffer; a procedural shader expands every
    /// instance into the cell polygon (fill + outline) from <c>SV_VertexID</c>. The draw goes through a hidden
    /// <see cref="MeshRenderer"/>, so it takes part in sorting layers like any sprite.
    /// </summary>
    [ExecuteAlways]
    [DisallowMultipleComponent]
    public sealed class GridRenderer : MonoBehaviour
    {
        private const string ComputeResourcePath = "HephaestusGrid/GridInstanceBuilder";
        private const string ShaderName = "Hephaestus/Grid/Procedural";
        private const string KernelName = "BuildInstances";
        private const int ThreadGroupSize = 64;
        private const int InstanceStride = sizeof(float) * 12;
        private const int MaxVertexCount = 1 << 24;
        private const uint HiddenBit = 1u << 31;

        private static readonly int CellCentersId = Shader.PropertyToID("_CellCenters");
        private static readonly int CellStatesId = Shader.PropertyToID("_CellStates");
        private static readonly int StylesId = Shader.PropertyToID("_Styles");
        private static readonly int InstancesId = Shader.PropertyToID("_Instances");
        private static readonly int CellCountId = Shader.PropertyToID("_CellCount");
        private static readonly int StyleCountId = Shader.PropertyToID("_StyleCount");
        private static readonly int GridTimeId = Shader.PropertyToID("_GridTime");
        private static readonly int VisibilityId = Shader.PropertyToID("_Visibility");
        private static readonly int CellRadiusId = Shader.PropertyToID("_CellRadius");
        private static readonly int CullRectId = Shader.PropertyToID("_CullRect");
        private static readonly int FocusId = Shader.PropertyToID("_Focus");
        private static readonly int CornersId = Shader.PropertyToID("_Corners");
        private static readonly int CornerCountId = Shader.PropertyToID("_CornerCount");

        [SerializeField] private GridSurface surface;
        [SerializeField] private GridStyle style;

        [Header("Sorting")]
        [SerializeField] private string sortingLayerName = "Default";
        [SerializeField] private int sortingOrder;

        [Header("Visibility")]
        [SerializeField] private bool visibleOnEnable = true;
        [SerializeField, Min(0f)] private float fadeDuration = 0.25f;
        [SerializeField] private bool hideBlockedCells = true;

        [Tooltip("Cells outside this orthographic camera's view are skipped. Empty = Camera.main.")]
        [SerializeField] private Camera cullingCamera;

        [Header("Shaders (empty = package defaults)")]
        [SerializeField] private ComputeShader computeShader;
        [SerializeField] private Shader shader;

        private GridStyleGpu[] _styleData = Array.Empty<GridStyleGpu>();
        private uint[] _states = Array.Empty<uint>();
        private Vector2[] _corners = Array.Empty<Vector2>();

        private GraphicsBuffer _centersBuffer;
        private GraphicsBuffer _statesBuffer;
        private GraphicsBuffer _stylesBuffer;
        private GraphicsBuffer _cornersBuffer;
        private GraphicsBuffer _instancesBuffer;

        private GameObject _meshObject;
        private MeshRenderer _meshRenderer;
        private Mesh _mesh;
        private Material _material;
        private ComputeShader _compute;
        private GridStyle _defaultStyle;
        private int _kernel = -1;

        private GridMap _map;
        private int _surfaceVersion = -1;
        private float _cellRadius;
        private float _appliedLineWidth = -1f;
        private bool _statesDirty;
        private bool _warnedUnsupported;

        private float _visibility;
        private float _targetVisibility;
        private bool _hasFocus;
        private Vector2 _focusLocal;

        /// <summary>The surface whose map is drawn.</summary>
        public GridSurface Surface
        {
            get => surface;
            set
            {
                if (surface == value)
                {
                    return;
                }

                surface = value;
                _surfaceVersion = -1;
            }
        }

        public GridStyle Style
        {
            get => style;
            set
            {
                style = value;
                _appliedLineWidth = -1f;
            }
        }

        /// <summary>True while the grid is shown or fading in.</summary>
        public bool IsVisible => _targetVisibility > 0f;

        /// <summary>Current fade value, 0..1.</summary>
        public float Visibility => _visibility;

        private GridStyle ActiveStyle
        {
            get
            {
                if (style != null)
                {
                    return style;
                }

                if (_defaultStyle == null)
                {
                    _defaultStyle = ScriptableObject.CreateInstance<GridStyle>();
                    _defaultStyle.hideFlags = HideFlags.HideAndDontSave;
                }

                return _defaultStyle;
            }
        }

        /// <summary>Fades the grid in (or shows it at once).</summary>
        public void Show(bool instant = false) => SetVisible(true, instant);

        /// <summary>Fades the grid out (or hides it at once). A hidden grid costs no draw call and no dispatch.</summary>
        public void Hide(bool instant = false) => SetVisible(false, instant);

        public void SetVisible(bool visible, bool instant = false)
        {
            _targetVisibility = visible ? 1f : 0f;
            if (instant || fadeDuration <= 0f || !Application.isPlaying)
            {
                _visibility = _targetVisibility;
            }
        }

        /// <summary>Base-grid lines fade out around this point when the style has a focus radius.</summary>
        public void SetFocus(Vector3 worldPosition)
        {
            _hasFocus = true;
            _focusLocal = transform.InverseTransformPoint(worldPosition);
        }

        public void ClearFocus() => _hasFocus = false;

        /// <summary>Adds or removes <paramref name="cell"/> from highlight layer <paramref name="layer"/>.</summary>
        public void SetHighlight(GridCoord cell, int layer, bool highlighted)
        {
            var bit = LayerBit(layer);
            if (!EnsureMap() || !_map.TryGetIndex(cell, out var index))
            {
                return;
            }

            var state = highlighted ? _states[index] | bit : _states[index] & ~bit;
            if (state != _states[index])
            {
                _states[index] = state;
                _statesDirty = true;
            }
        }

        /// <summary>Replaces the contents of highlight layer <paramref name="layer"/> with <paramref name="cells"/>.</summary>
        public void SetHighlights(int layer, IEnumerable<GridCoord> cells)
        {
            ClearHighlights(layer);
            if (cells == null || !EnsureMap())
            {
                return;
            }

            var bit = LayerBit(layer);
            foreach (var cell in cells)
            {
                if (_map.TryGetIndex(cell, out var index))
                {
                    _states[index] |= bit;
                }
            }

            _statesDirty = true;
        }

        public void ClearHighlights(int layer)
        {
            var mask = ~LayerBit(layer);
            for (var i = 0; i < _states.Length; i++)
            {
                _states[i] &= mask;
            }

            _statesDirty = true;
        }

        public void ClearAllHighlights()
        {
            for (var i = 0; i < _states.Length; i++)
            {
                _states[i] &= HiddenBit;
            }

            _statesDirty = true;
        }

        public bool HasHighlight(GridCoord cell, int layer) =>
            _map != null && _map.TryGetIndex(cell, out var index) && (_states[index] & LayerBit(layer)) != 0;

        private void Reset()
        {
            surface = GetComponent<GridSurface>();
        }

        private void OnEnable()
        {
            if (surface == null)
            {
                surface = GetComponent<GridSurface>();
            }

            SetVisible(visibleOnEnable, true);
            _surfaceVersion = -1;
#if UNITY_EDITOR
            UnityEditor.EditorApplication.update += OnEditorUpdate;
#endif
        }

        private void OnDisable()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.update -= OnEditorUpdate;
#endif
            ReleaseAll();
        }

        private void OnDestroy()
        {
            ReleaseAll();
            DestroySafely(_defaultStyle);
            _defaultStyle = null;
        }

        private void OnValidate()
        {
            _appliedLineWidth = -1f;
            if (_meshRenderer != null)
            {
                ApplySorting();
            }
        }

        private void LateUpdate()
        {
            Render();
        }

#if UNITY_EDITOR
        // In edit mode LateUpdate runs only when the scene changes. A rebuild caused by anything else (cell data
        // edited, undo, script reload) would leave the grid without a mesh until then, so redraw from here.
        private void OnEditorUpdate()
        {
            if (Application.isPlaying || this == null || !isActiveAndEnabled || !NeedsEditorRedraw())
            {
                return;
            }

            Render();
            UnityEditor.SceneView.RepaintAll();
        }

        private bool NeedsEditorRedraw() =>
            surface != null && _visibility > 0f && !_warnedUnsupported &&
            (_map == null || _surfaceVersion != surface.Version || _meshRenderer == null || _statesDirty ||
             !Mathf.Approximately(_appliedLineWidth, ActiveStyle.lineWidth));
#endif

        private void Render()
        {
            if (!EnsureMap() || !EnsureGpuResources())
            {
                return;
            }

            if (Application.isPlaying && !Mathf.Approximately(_visibility, _targetVisibility))
            {
                var step = fadeDuration > 0f ? Time.unscaledDeltaTime / fadeDuration : 1f;
                _visibility = Mathf.MoveTowards(_visibility, _targetVisibility, step);
            }

            var drawn = _visibility > 0f && _map.CellCount > 0;
            _meshRenderer.enabled = drawn;
            if (!drawn)
            {
                return;
            }

            SyncMeshTransform();

            UploadStyle();
            if (_statesDirty)
            {
                _statesBuffer.SetData(_states);
                _statesDirty = false;
            }

            Dispatch();
        }

        private bool EnsureMap()
        {
            if (surface == null)
            {
                return false;
            }

            if (_map != null && _surfaceVersion == surface.Version)
            {
                return true;
            }

            ReleaseGpuResources();
            if (_map != null)
            {
                _map.BlockedChanged -= OnBlockedChanged;
            }

            _map = surface.Map;
            _surfaceVersion = surface.Version;
            _map.BlockedChanged += OnBlockedChanged;

            _states = new uint[_map.CellCount];
            for (var i = 0; i < _states.Length; i++)
            {
                _states[i] = hideBlockedCells && _map.IsBlocked(i) ? HiddenBit : 0u;
            }

            _statesDirty = true;
            return true;
        }

        private bool EnsureGpuResources()
        {
            if (_instancesBuffer != null || _map.CellCount == 0)
            {
                return _instancesBuffer != null;
            }

            if (!SystemInfo.supportsComputeShaders)
            {
                if (!_warnedUnsupported)
                {
                    Debug.LogWarning($"{nameof(GridRenderer)}: compute shaders are not supported on this device; the grid is not drawn.", this);
                    _warnedUnsupported = true;
                }

                return false;
            }

            _compute = computeShader != null ? computeShader : Resources.Load<ComputeShader>(ComputeResourcePath);
            var drawShader = shader != null ? shader : Shader.Find(ShaderName);
            if (_compute == null || drawShader == null)
            {
                Debug.LogError($"{nameof(GridRenderer)}: grid shaders are missing.", this);
                return false;
            }

            var layout = _map.Layout;
            var cornerCount = layout.CornerCount;
            var vertexCount = (long)_map.CellCount * cornerCount * 9;
            if (vertexCount > MaxVertexCount)
            {
                Debug.LogError($"{nameof(GridRenderer)}: {_map.CellCount} cells are too many to draw in one call.", this);
                return false;
            }

            _kernel = _compute.FindKernel(KernelName);

            var centers = new Vector2[_map.CellCount];
            for (var i = 0; i < centers.Length; i++)
            {
                centers[i] = layout.CellToLocal(_map.GetCell(i));
            }

            _corners = new Vector2[cornerCount * 2];
            layout.GetCorners(_corners);
            _cellRadius = GridPolygonUtility.BoundingRadius(_corners, cornerCount);

            _centersBuffer = new GraphicsBuffer(GraphicsBuffer.Target.Structured, centers.Length, sizeof(float) * 2);
            _centersBuffer.SetData(centers);
            _statesBuffer = new GraphicsBuffer(GraphicsBuffer.Target.Structured, _states.Length, sizeof(uint));
            _cornersBuffer = new GraphicsBuffer(GraphicsBuffer.Target.Structured, _corners.Length, sizeof(float) * 2);
            _instancesBuffer = new GraphicsBuffer(GraphicsBuffer.Target.Structured, _map.CellCount, InstanceStride);
            _statesDirty = true;
            _appliedLineWidth = -1f;

            _material = new Material(drawShader) { name = "GridProcedural (Instance)", hideFlags = HideFlags.HideAndDontSave };
            _material.SetBuffer(InstancesId, _instancesBuffer);
            _material.SetBuffer(CornersId, _cornersBuffer);
            _material.SetInt(CornerCountId, cornerCount);

            _mesh = BuildMesh((int)vertexCount, _map.LocalBounds);
            CreateMeshObject();
            return true;
        }

        private void UploadStyle()
        {
            var activeStyle = ActiveStyle;
            var styleCount = 1 + activeStyle.highlights.Count;

            if (_stylesBuffer == null || _stylesBuffer.count != styleCount)
            {
                _stylesBuffer?.Release();
                _stylesBuffer = new GraphicsBuffer(GraphicsBuffer.Target.Structured, styleCount, GridStyleGpu.Stride);
                _styleData = new GridStyleGpu[styleCount];
            }

            _styleData[0] = new GridStyleGpu
            {
                Fill = ToGpuColor(activeStyle.fillColor),
                Line = ToGpuColor(activeStyle.lineColor),
                Pulse = new Vector4(0f, 0f, 1f, 0f)
            };

            for (var i = 0; i < activeStyle.highlights.Count; i++)
            {
                var highlight = activeStyle.highlights[i];
                _styleData[i + 1] = new GridStyleGpu
                {
                    Fill = ToGpuColor(highlight.fillColor),
                    Line = ToGpuColor(highlight.lineColor),
                    Pulse = new Vector4(highlight.pulseAmount, highlight.pulseSpeed, 0f, 0f)
                };
            }

            _stylesBuffer.SetData(_styleData);

            if (!Mathf.Approximately(_appliedLineWidth, activeStyle.lineWidth))
            {
                var cornerCount = _map.Layout.CornerCount;
                var outer = new Vector2[cornerCount];
                var inner = new Vector2[cornerCount];
                _map.Layout.GetCorners(outer);
                GridPolygonUtility.Inset(outer, cornerCount, activeStyle.lineWidth, inner);
                Array.Copy(outer, 0, _corners, 0, cornerCount);
                Array.Copy(inner, 0, _corners, cornerCount, cornerCount);
                _cornersBuffer.SetData(_corners);
                _appliedLineWidth = activeStyle.lineWidth;
            }
        }

        private void Dispatch()
        {
            var activeStyle = ActiveStyle;
            var time = Application.isPlaying ? Time.unscaledTime : Time.realtimeSinceStartup;

            _compute.SetBuffer(_kernel, CellCentersId, _centersBuffer);
            _compute.SetBuffer(_kernel, CellStatesId, _statesBuffer);
            _compute.SetBuffer(_kernel, StylesId, _stylesBuffer);
            _compute.SetBuffer(_kernel, InstancesId, _instancesBuffer);
            _compute.SetInt(CellCountId, _map.CellCount);
            _compute.SetInt(StyleCountId, _stylesBuffer.count);
            _compute.SetFloat(GridTimeId, time);
            _compute.SetFloat(VisibilityId, _visibility);
            _compute.SetFloat(CellRadiusId, _cellRadius);
            _compute.SetVector(CullRectId, CalculateCullRect());
            _compute.SetVector(FocusId, _hasFocus && activeStyle.focusRadius > 0f
                ? new Vector4(_focusLocal.x, _focusLocal.y, activeStyle.focusRadius, activeStyle.focusFalloff)
                : Vector4.zero);

            var groups = (_map.CellCount + ThreadGroupSize - 1) / ThreadGroupSize;
            _compute.Dispatch(_kernel, groups, 1, 1);
        }

        private Vector4 CalculateCullRect()
        {
            var unbounded = new Vector4(float.MinValue, float.MinValue, float.MaxValue, float.MaxValue);
            if (!Application.isPlaying)
            {
                return unbounded;
            }

            var cam = cullingCamera != null ? cullingCamera : Camera.main;
            if (cam == null || !cam.orthographic)
            {
                return unbounded;
            }

            var depth = Mathf.Abs(cam.transform.InverseTransformPoint(transform.position).z);
            var min = new Vector2(float.MaxValue, float.MaxValue);
            var max = new Vector2(float.MinValue, float.MinValue);
            for (var i = 0; i < 4; i++)
            {
                var viewport = new Vector3(i & 1, i >> 1, depth);
                Vector2 local = transform.InverseTransformPoint(cam.ViewportToWorldPoint(viewport));
                min = Vector2.Min(min, local);
                max = Vector2.Max(max, local);
            }

            return new Vector4(min.x, min.y, max.x, max.y);
        }

        private void OnBlockedChanged(GridMap map, GridCoord cell)
        {
            if (!hideBlockedCells || map != _map || !map.TryGetIndex(cell, out var index))
            {
                return;
            }

            _states[index] = map.IsBlocked(index) ? _states[index] | HiddenBit : _states[index] & ~HiddenBit;
            _statesDirty = true;
        }

        private void CreateMeshObject()
        {
            _meshObject = new GameObject($"{name} (Grid Mesh)")
            {
                hideFlags = HideFlags.HideAndDontSave,
                layer = gameObject.layer
            };
            SyncMeshTransform();

            _meshObject.AddComponent<MeshFilter>().sharedMesh = _mesh;
            _meshRenderer = _meshObject.AddComponent<MeshRenderer>();
            _meshRenderer.sharedMaterial = _material;
            _meshRenderer.shadowCastingMode = ShadowCastingMode.Off;
            _meshRenderer.receiveShadows = false;
            _meshRenderer.lightProbeUsage = LightProbeUsage.Off;
            _meshRenderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
            _meshRenderer.allowOcclusionWhenDynamic = false;
            ApplySorting();
        }

        // The mesh object is a hidden root object rather than a child, so it never touches the scene hierarchy
        // or prefab instances; it follows this transform instead.
        private void SyncMeshTransform()
        {
            var meshTransform = _meshObject.transform;
            meshTransform.SetPositionAndRotation(transform.position, transform.rotation);
            meshTransform.localScale = transform.lossyScale;
            _meshObject.layer = gameObject.layer;
        }

        private void ApplySorting()
        {
            _meshRenderer.sortingLayerID = SortingLayer.NameToID(sortingLayerName);
            _meshRenderer.sortingOrder = sortingOrder;
        }

        private static Mesh BuildMesh(int vertexCount, Rect localBounds)
        {
            var mesh = new Mesh { name = "GridProcedural", hideFlags = HideFlags.HideAndDontSave };
            mesh.SetVertexBufferParams(vertexCount,
                new VertexAttributeDescriptor(VertexAttribute.Position, VertexAttributeFormat.Float32, 3));

            using (var vertices = new NativeArray<Vector3>(vertexCount, Allocator.Temp))
            {
                mesh.SetVertexBufferData(vertices, 0, 0, vertexCount, 0, MeshUpdateFlags.DontRecalculateBounds);
            }

            var indexFormat = vertexCount > ushort.MaxValue ? IndexFormat.UInt32 : IndexFormat.UInt16;
            mesh.SetIndexBufferParams(vertexCount, indexFormat);
            if (indexFormat == IndexFormat.UInt32)
            {
                using (var indices = new NativeArray<int>(vertexCount, Allocator.Temp))
                {
                    var data = indices;
                    for (var i = 0; i < vertexCount; i++)
                    {
                        data[i] = i;
                    }

                    mesh.SetIndexBufferData(indices, 0, 0, vertexCount, MeshUpdateFlags.DontRecalculateBounds);
                }
            }
            else
            {
                using (var indices = new NativeArray<ushort>(vertexCount, Allocator.Temp))
                {
                    var data = indices;
                    for (var i = 0; i < vertexCount; i++)
                    {
                        data[i] = (ushort)i;
                    }

                    mesh.SetIndexBufferData(indices, 0, 0, vertexCount, MeshUpdateFlags.DontRecalculateBounds);
                }
            }

            var flags = MeshUpdateFlags.DontRecalculateBounds | MeshUpdateFlags.DontValidateIndices;
            mesh.SetSubMesh(0, new SubMeshDescriptor(0, vertexCount, MeshTopology.Triangles), flags);
            mesh.bounds = new Bounds(localBounds.center, new Vector3(localBounds.width, localBounds.height, 0.1f));
            return mesh;
        }

        private static Vector4 ToGpuColor(Color color) =>
            QualitySettings.activeColorSpace == ColorSpace.Linear ? (Vector4)color.linear : (Vector4)color;

        private static uint LayerBit(int layer)
        {
            if (layer < 0 || layer >= GridStyle.MaxHighlightLayers)
            {
                throw new ArgumentOutOfRangeException(nameof(layer), layer,
                    $"Highlight layer must be in 0..{GridStyle.MaxHighlightLayers - 1}.");
            }

            return 1u << layer;
        }

        private void ReleaseAll()
        {
            ReleaseGpuResources();
            if (_map != null)
            {
                _map.BlockedChanged -= OnBlockedChanged;
                _map = null;
            }
        }

        private void ReleaseGpuResources()
        {
            _centersBuffer?.Release();
            _statesBuffer?.Release();
            _stylesBuffer?.Release();
            _cornersBuffer?.Release();
            _instancesBuffer?.Release();
            _centersBuffer = null;
            _statesBuffer = null;
            _stylesBuffer = null;
            _cornersBuffer = null;
            _instancesBuffer = null;

            DestroySafely(_meshObject);
            DestroySafely(_mesh);
            DestroySafely(_material);
            _meshObject = null;
            _meshRenderer = null;
            _mesh = null;
            _material = null;
        }

        private static void DestroySafely(UnityEngine.Object target)
        {
            if (target == null)
            {
                return;
            }

            if (Application.isPlaying)
            {
                Destroy(target);
            }
            else
            {
                DestroyImmediate(target);
            }
        }
    }
}
