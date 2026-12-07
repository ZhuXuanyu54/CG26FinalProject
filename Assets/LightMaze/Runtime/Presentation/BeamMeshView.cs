using System.Collections.Generic;
using LightMaze.Gameplay;
using LightMaze.Optics;
using UnityEngine;
using UnityEngine.Rendering;

namespace LightMaze.Presentation
{
    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
    public sealed class BeamMeshView : MonoBehaviour
    {
        [SerializeField, Min(0.01f)] private float width = 0.12f;
        [SerializeField] private float beamHeight = 0.45f;

        private const int MaxDynamicLights = 4;

        private BeamEmitter _emitter;
        private Mesh _beamMesh;
        private Material _beamMaterial;

        private Mesh _flareMesh;
        private Material _flareMaterial;
        private GameObject _flareObject;
        private readonly List<Light> _hotspotLights = new List<Light>(MaxDynamicLights);

        public void Bind(BeamEmitter emitter, float height, float beamWidth)
        {
            Unsubscribe();

            _emitter = emitter;
            beamHeight = height;
            width = Mathf.Max(0.01f, beamWidth);
            EnsureResources();

            if (_beamMaterial != null)
            {
                RuntimeMaterialUtility.DestroyRuntimeObject(_beamMaterial);
            }

            _beamMaterial = RuntimeMaterialUtility.CreateBeam(Color.white);
            GetComponent<MeshRenderer>().sharedMaterial = _beamMaterial;

            Subscribe();
            if (_emitter != null)
            {
                BuildMesh(_emitter.LastTraceResult);
            }
        }

        private void Awake()
        {
            EnsureResources();
        }

        private void OnEnable()
        {
            Subscribe();
        }

        private void OnDisable()
        {
            Unsubscribe();
        }

        private void OnDestroy()
        {
            Unsubscribe();
            RuntimeMaterialUtility.DestroyRuntimeObject(_beamMesh);
            RuntimeMaterialUtility.DestroyRuntimeObject(_beamMaterial);
            RuntimeMaterialUtility.DestroyRuntimeObject(_flareMesh);
            RuntimeMaterialUtility.DestroyRuntimeObject(_flareMaterial);
        }

        private void Subscribe()
        {
            if (_emitter != null)
            {
                _emitter.TraceUpdated -= BuildMesh;
                _emitter.TraceUpdated += BuildMesh;
            }
        }

        private void Unsubscribe()
        {
            if (_emitter != null)
            {
                _emitter.TraceUpdated -= BuildMesh;
            }
        }

        private void EnsureResources()
        {
            if (_beamMesh == null)
            {
                _beamMesh = new Mesh { name = "LightMaze Procedural Beam Mesh" };
                _beamMesh.MarkDynamic();
                GetComponent<MeshFilter>().sharedMesh = _beamMesh;
            }

            if (_flareObject == null)
            {
                _flareObject = new GameObject("Beam Flares & Floor Pools");
                _flareObject.transform.SetParent(transform, false);
                MeshFilter mf = _flareObject.AddComponent<MeshFilter>();
                MeshRenderer mr = _flareObject.AddComponent<MeshRenderer>();
                mr.shadowCastingMode = ShadowCastingMode.Off;
                mr.receiveShadows = false;

                _flareMesh = new Mesh { name = "LightMaze Beam Flares Mesh" };
                _flareMesh.MarkDynamic();
                mf.sharedMesh = _flareMesh;

                _flareMaterial = RuntimeMaterialUtility.CreateFlare(1.35f);
                mr.sharedMaterial = _flareMaterial;
            }

            if (_hotspotLights.Count == 0 && Application.isPlaying)
            {
                for (int i = 0; i < MaxDynamicLights; i++)
                {
                    GameObject lightGo = new GameObject($"Beam Hotspot Light {i + 1}");
                    lightGo.transform.SetParent(transform, false);
                    Light pt = lightGo.AddComponent<Light>();
                    pt.type = LightType.Point;
                    pt.range = 3.8f;
                    pt.shadows = LightShadows.None;
                    pt.enabled = false;
                    _hotspotLights.Add(pt);
                }
            }
        }

        private void BuildMesh(RayTraceResult traceResult)
        {
            EnsureResources();
            if (traceResult == null || traceResult.Segments.Count == 0)
            {
                _beamMesh.Clear();
                _flareMesh?.Clear();
                DisableLights();
                return;
            }

            int segmentCount = traceResult.Segments.Count;
            Vector3[] vertices = new Vector3[segmentCount * 4];
            Vector2[] uv = new Vector2[segmentCount * 4];
            Vector2[] uv2 = new Vector2[segmentCount * 4];
            Color[] colors = new Color[segmentCount * 4];
            int[] triangles = new int[segmentCount * 6];

            // Wide ribbon so the shader renders a crisp plasma core + soft glowing aura
            float visualHalfWidth = width * 2.15f;
            Color fallbackBeamColor = _emitter != null ? _emitter.BeamColor : new Color(1f, 0.78f, 0.22f, 1f);
            float cumulativeDistance = 0f;

            for (int segmentIndex = 0; segmentIndex < segmentCount; segmentIndex++)
            {
                BeamSegment2D segment = traceResult.Segments[segmentIndex];
                Vector2 delta = segment.End - segment.Start;
                float segLen = delta.magnitude;
                Vector2 perpendicular = delta.sqrMagnitude > 1e-10f
                    ? new Vector2(-delta.y, delta.x).normalized
                    : Vector2.up;

                float startVisual = ToVisualIntensity(segment.StartIntensity);
                float endVisual = ToVisualIntensity(segment.EndIntensity);
                Vector2 startOffset = perpendicular * visualHalfWidth * Mathf.Lerp(0.58f, 1.05f, startVisual);
                Vector2 endOffset = perpendicular * visualHalfWidth * Mathf.Lerp(0.58f, 1.05f, endVisual);

                Vector3 startLeft = OpticsPlaneXZ.ToWorld(segment.Start - startOffset, beamHeight);
                Vector3 startRight = OpticsPlaneXZ.ToWorld(segment.Start + startOffset, beamHeight);
                Vector3 endRight = OpticsPlaneXZ.ToWorld(segment.End + endOffset, beamHeight);
                Vector3 endLeft = OpticsPlaneXZ.ToWorld(segment.End - endOffset, beamHeight);

                int vertex = segmentIndex * 4;
                vertices[vertex] = transform.InverseTransformPoint(startLeft);
                vertices[vertex + 1] = transform.InverseTransformPoint(startRight);
                vertices[vertex + 2] = transform.InverseTransformPoint(endRight);
                vertices[vertex + 3] = transform.InverseTransformPoint(endLeft);

                float u0 = cumulativeDistance;
                float u1 = cumulativeDistance + segLen;
                cumulativeDistance = u1;

                uv[vertex] = new Vector2(u0, 0f);
                uv[vertex + 1] = new Vector2(u0, 1f);
                uv[vertex + 2] = new Vector2(u1, 1f);
                uv[vertex + 3] = new Vector2(u1, 0f);

                uv2[vertex] = new Vector2(0f, 0f);
                uv2[vertex + 1] = new Vector2(0f, 1f);
                uv2[vertex + 2] = new Vector2(1f, 1f);
                uv2[vertex + 3] = new Vector2(1f, 0f);

                Color segHue = OpticalColorUtility.ToDisplayColor(segment.ColorMask, fallbackBeamColor);
                Color startColor = new Color(segHue.r, segHue.g, segHue.b, Mathf.Clamp(startVisual, 0.08f, 1.4f));
                Color endColor = new Color(segHue.r, segHue.g, segHue.b, Mathf.Clamp(endVisual, 0.08f, 1.4f));
                colors[vertex] = startColor;
                colors[vertex + 1] = startColor;
                colors[vertex + 2] = endColor;
                colors[vertex + 3] = endColor;

                int triangle = segmentIndex * 6;
                triangles[triangle] = vertex;
                triangles[triangle + 1] = vertex + 1;
                triangles[triangle + 2] = vertex + 2;
                triangles[triangle + 3] = vertex;
                triangles[triangle + 4] = vertex + 2;
                triangles[triangle + 5] = vertex + 3;
            }

            _beamMesh.Clear();
            _beamMesh.vertices = vertices;
            _beamMesh.uv = uv;
            _beamMesh.uv2 = uv2;
            _beamMesh.colors = colors;
            _beamMesh.triangles = triangles;
            _beamMesh.RecalculateNormals();
            _beamMesh.RecalculateBounds();

            BuildFlaresAndLights(traceResult, fallbackBeamColor);
        }

        private void BuildFlaresAndLights(RayTraceResult traceResult, Color fallbackColor)
        {
            if (_flareMesh == null)
            {
                return;
            }

            IReadOnlyList<BeamSegment2D> segments = traceResult.Segments;
            IReadOnlyList<BeamHotspot2D> hotspots = traceResult.Hotspots;

            int quadCount = hotspots.Count + segments.Count;
            if (quadCount == 0)
            {
                _flareMesh.Clear();
                DisableLights();
                return;
            }

            Vector3[] verts = new Vector3[quadCount * 4];
            Vector2[] uvs = new Vector2[quadCount * 4];
            Vector2[] uv2s = new Vector2[quadCount * 4];
            Color[] cols = new Color[quadCount * 4];
            int[] tris = new int[quadCount * 6];
            int q = 0;

            // Floor glow pools beneath each segment midpoint
            for (int i = 0; i < segments.Count; i++)
            {
                BeamSegment2D seg = segments[i];
                Vector2 mid = (seg.Start + seg.End) * 0.5f;
                float len = Vector2.Distance(seg.Start, seg.End);
                float halfW = Mathf.Clamp(len * 0.45f, 0.55f, 2.6f);
                float avgI = ToVisualIntensity((seg.StartIntensity + seg.EndIntensity) * 0.5f) * 0.55f;
                Color col = OpticalColorUtility.ToDisplayColor(seg.ColorMask, fallbackColor);
                col.a = avgI;

                Vector2 dir = len > 1e-4f ? (seg.End - seg.Start) / len : Vector2.right;
                Vector2 perp = new Vector2(-dir.y, dir.x);
                AddOrientedFloorQuad(
                    verts, uvs, uv2s, cols, tris, q++,
                    OpticsPlaneXZ.ToWorld(mid, 0.015f),
                    new Vector3(dir.x, 0f, dir.y) * halfW,
                    new Vector3(perp.x, 0f, perp.y) * 1.15f,
                    col,
                    1f);
            }

            // Diffraction star flares at every optical interaction point
            for (int i = 0; i < hotspots.Count; i++)
            {
                BeamHotspot2D hs = hotspots[i];
                float size = hs.Kind == OpticalElementKind.Receiver
                    ? 0.62f
                    : (hs.Kind == OpticalElementKind.Absorber ? 0.34f : 0.48f);
                float visI = ToVisualIntensity(hs.Intensity) * (hs.IsTotalInternalReflection ? 1.35f : 1.0f);
                Color col = OpticalColorUtility.ToDisplayColor(hs.ColorMask, fallbackColor);
                col.a = visI;

                AddBillboardHorizontalQuad(
                    verts, uvs, uv2s, cols, tris, q++,
                    OpticsPlaneXZ.ToWorld(hs.Position, beamHeight + 0.02f),
                    size,
                    col,
                    0f);
            }

            _flareMesh.Clear();
            _flareMesh.vertices = verts;
            _flareMesh.uv = uvs;
            _flareMesh.uv2 = uv2s;
            _flareMesh.colors = cols;
            _flareMesh.triangles = tris;
            _flareMesh.RecalculateBounds();

            UpdateDynamicLights(hotspots, fallbackColor);
        }

        private void UpdateDynamicLights(IReadOnlyList<BeamHotspot2D> hotspots, Color fallbackColor)
        {
            if (!Application.isPlaying || _hotspotLights.Count == 0)
            {
                return;
            }

            int lightIndex = 0;
            for (int i = 0; i < hotspots.Count && lightIndex < _hotspotLights.Count; i++)
            {
                BeamHotspot2D hs = hotspots[i];
                if (hs.Intensity < 0.14f)
                {
                    continue;
                }

                Light pt = _hotspotLights[lightIndex++];
                pt.enabled = true;
                pt.transform.position = OpticsPlaneXZ.ToWorld(hs.Position, beamHeight * 0.85f);
                pt.color = OpticalColorUtility.ToDisplayColor(hs.ColorMask, fallbackColor);
                pt.intensity = Mathf.Clamp(hs.Intensity * 2.1f, 0.35f, 3.2f);
            }

            for (int i = lightIndex; i < _hotspotLights.Count; i++)
            {
                _hotspotLights[i].enabled = false;
            }
        }

        private void DisableLights()
        {
            for (int i = 0; i < _hotspotLights.Count; i++)
            {
                if (_hotspotLights[i] != null)
                {
                    _hotspotLights[i].enabled = false;
                }
            }
        }

        private void AddOrientedFloorQuad(
            Vector3[] verts,
            Vector2[] uvs,
            Vector2[] uv2s,
            Color[] cols,
            int[] tris,
            int quadIndex,
            Vector3 centerWorld,
            Vector3 axisU,
            Vector3 axisV,
            Color color,
            float mode)
        {
            int v = quadIndex * 4;
            verts[v] = transform.InverseTransformPoint(centerWorld - axisU - axisV);
            verts[v + 1] = transform.InverseTransformPoint(centerWorld + axisU - axisV);
            verts[v + 2] = transform.InverseTransformPoint(centerWorld + axisU + axisV);
            verts[v + 3] = transform.InverseTransformPoint(centerWorld - axisU + axisV);
            WriteQuadAttributes(uvs, uv2s, cols, tris, quadIndex, color, mode);
        }

        private void AddBillboardHorizontalQuad(
            Vector3[] verts,
            Vector2[] uvs,
            Vector2[] uv2s,
            Color[] cols,
            int[] tris,
            int quadIndex,
            Vector3 centerWorld,
            float halfSize,
            Color color,
            float mode)
        {
            int v = quadIndex * 4;
            Vector3 u = new Vector3(halfSize, 0f, 0f);
            Vector3 w = new Vector3(0f, 0f, halfSize);
            verts[v] = transform.InverseTransformPoint(centerWorld - u - w);
            verts[v + 1] = transform.InverseTransformPoint(centerWorld + u - w);
            verts[v + 2] = transform.InverseTransformPoint(centerWorld + u + w);
            verts[v + 3] = transform.InverseTransformPoint(centerWorld - u + w);
            WriteQuadAttributes(uvs, uv2s, cols, tris, quadIndex, color, mode);
        }

        private static void WriteQuadAttributes(
            Vector2[] uvs,
            Vector2[] uv2s,
            Color[] cols,
            int[] tris,
            int quadIndex,
            Color color,
            float mode)
        {
            int v = quadIndex * 4;
            uvs[v] = new Vector2(0f, 0f);
            uvs[v + 1] = new Vector2(1f, 0f);
            uvs[v + 2] = new Vector2(1f, 1f);
            uvs[v + 3] = new Vector2(0f, 1f);

            Vector2 m = new Vector2(mode, 0f);
            uv2s[v] = m;
            uv2s[v + 1] = m;
            uv2s[v + 2] = m;
            uv2s[v + 3] = m;

            cols[v] = color;
            cols[v + 1] = color;
            cols[v + 2] = color;
            cols[v + 3] = color;

            int t = quadIndex * 6;
            tris[t] = v;
            tris[t + 1] = v + 1;
            tris[t + 2] = v + 2;
            tris[t + 3] = v;
            tris[t + 4] = v + 2;
            tris[t + 5] = v + 3;
        }

        private static float ToVisualIntensity(float intensity)
        {
            return Mathf.Sqrt(Mathf.Clamp(intensity, 0f, 2.2f));
        }
    }
}
