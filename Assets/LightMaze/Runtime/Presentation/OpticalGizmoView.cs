using System.Collections.Generic;
using LightMaze.Gameplay;
using LightMaze.Optics;
using UnityEngine;
using UnityEngine.Rendering;

namespace LightMaze.Presentation
{
    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
    public sealed class OpticalGizmoView : MonoBehaviour
    {
        private MirrorInteractionController _interaction;
        private float _beamHeight = 0.45f;
        private bool _showHint;
        private Mesh _mesh;
        private Material _material;

        private readonly List<Vector3> _verts = new List<Vector3>(512);
        private readonly List<Color> _cols = new List<Color>(512);
        private readonly List<int> _tris = new List<int>(1024);

        public bool ShowHint
        {
            get => _showHint;
            set => _showHint = value;
        }

        public void Configure(MirrorInteractionController interaction, float beamHeight)
        {
            _interaction = interaction;
            _beamHeight = beamHeight;
            EnsureResources();
        }

        private void Awake()
        {
            EnsureResources();
        }

        private void LateUpdate()
        {
            if (_mesh == null)
            {
                return;
            }

            if (Input.GetKeyDown(KeyCode.H))
            {
                _showHint = !_showHint;
            }

            RebuildGizmo();
        }

        private void OnDestroy()
        {
            RuntimeMaterialUtility.DestroyRuntimeObject(_mesh);
            RuntimeMaterialUtility.DestroyRuntimeObject(_material);
        }

        private void EnsureResources()
        {
            if (_mesh == null)
            {
                _mesh = new Mesh { name = "LightMaze Optical Gizmo Mesh" };
                _mesh.MarkDynamic();
                GetComponent<MeshFilter>().sharedMesh = _mesh;
            }

            if (_material == null)
            {
                _material = RuntimeMaterialUtility.CreateAdditiveUnlit(Color.white);
                MeshRenderer mr = GetComponent<MeshRenderer>();
                mr.sharedMaterial = _material;
                mr.shadowCastingMode = ShadowCastingMode.Off;
                mr.receiveShadows = false;
            }
        }

        private void RebuildGizmo()
        {
            _verts.Clear();
            _cols.Clear();
            _tris.Clear();

            IInteractableOptical selected = _interaction != null ? _interaction.SelectedOptical : null;
            float y = _beamHeight + 0.04f;

            if (selected != null)
            {
                Vector2 center = selected.Position2D;
                float ringR = Mathf.Max(1.35f, selected.InteractionRadius * 1.18f);

                if (selected.CanRotate)
                {
                    // Outer rotation ring
                    Color ringCol = new Color(0.22f, 0.92f, 1.0f, 0.78f);
                    AddRing(center, ringR - 0.035f, ringR + 0.035f, y, 48, ringCol);

                    // Degree ticks every 15 degrees
                    for (int deg = 0; deg < 360; deg += 15)
                    {
                        float rad = deg * Mathf.Deg2Rad;
                        Vector2 dir = new Vector2(Mathf.Cos(rad), Mathf.Sin(rad));
                        float tickLen = (deg % 45 == 0) ? 0.16f : 0.08f;
                        AddLineQuad(
                            center + dir * (ringR - tickLen),
                            center + dir * ringR,
                            y,
                            0.018f,
                            new Color(0.35f, 0.95f, 1f, deg % 45 == 0 ? 0.75f : 0.35f));
                    }

                    // Current tangent handle knob on ring
                    float tanRad = selected.TangentAngleDegrees * Mathf.Deg2Rad;
                    Vector2 tanDir = new Vector2(Mathf.Cos(tanRad), Mathf.Sin(tanRad));
                    AddRing(center + tanDir * ringR, 0.02f, 0.13f, y + 0.01f, 16, new Color(1f, 0.92f, 0.35f, 0.95f));
                    AddRing(center - tanDir * ringR, 0.02f, 0.11f, y + 0.01f, 16, new Color(0.45f, 0.96f, 1f, 0.85f));
                }

                // Dashed surface normal line for mirrors / splitters / Fresnel
                if (selected is MirrorSurface mirror)
                {
                    float tanRad = mirror.TangentAngleDegrees * Mathf.Deg2Rad;
                    Vector2 norm = new Vector2(-Mathf.Sin(tanRad), Mathf.Cos(tanRad));
                    for (int s = -3; s <= 3; s++)
                    {
                        if (s == 0) continue;
                        float d0 = s * 0.28f;
                        float d1 = d0 + Mathf.Sign(s) * 0.14f;
                        AddLineQuad(
                            center + norm * d0,
                            center + norm * d1,
                            y,
                            0.016f,
                            new Color(0.45f, 1f, 0.72f, 0.65f));
                    }

                    DrawIncidenceArcs(mirror, y + 0.01f);
                }
            }

            if (_showHint)
            {
                IReadOnlyList<IInteractableOptical> all = OpticalSceneRegistry.Interactables;
                for (int i = 0; i < all.Count; i++)
                {
                    IInteractableOptical opt = all[i];
                    if (opt == null || !opt.HasSolutionHint)
                    {
                        continue;
                    }

                    float rad = opt.SolutionAngleDegrees * Mathf.Deg2Rad;
                    Vector2 dir = new Vector2(Mathf.Cos(rad), Mathf.Sin(rad));
                    if (opt is PrismSurface prism)
                    {
                        Prism2D ghost = new Prism2D(opt.SolutionPosition, prism.Radius, opt.SolutionAngleDegrees);
                        Color gc = new Color(0.25f, 1f, 0.58f, 0.52f);
                        AddLineQuad(ghost.V0, ghost.V1, y, 0.03f, gc);
                        AddLineQuad(ghost.V1, ghost.V2, y, 0.03f, gc);
                        AddLineQuad(ghost.V2, ghost.V0, y, 0.03f, gc);
                    }
                    else
                    {
                        float half = opt is MirrorSurface m ? m.Length * 0.5f : 1.0f;
                        AddLineQuad(
                            opt.SolutionPosition - dir * half,
                            opt.SolutionPosition + dir * half,
                            y,
                            0.05f,
                            new Color(0.25f, 1f, 0.58f, 0.48f));
                    }
                }
            }

            _mesh.Clear();
            if (_verts.Count > 0)
            {
                _mesh.SetVertices(_verts);
                _mesh.SetColors(_cols);
                _mesh.SetTriangles(_tris, 0);
                _mesh.RecalculateBounds();
            }
        }

        private void DrawIncidenceArcs(MirrorSurface mirror, float y)
        {
            EntityId mirrorId = mirror.ElementId;
            IReadOnlyList<BeamEmitter> emitters = OpticalSceneRegistry.Emitters;
            for (int e = 0; e < emitters.Count; e++)
            {
                BeamEmitter emitter = emitters[e];
                if (emitter == null || !emitter.isActiveAndEnabled) continue;

                IReadOnlyList<BeamSegment2D> segs = emitter.LastTraceResult.Segments;
                for (int i = 0; i < segs.Count - 1; i++)
                {
                    if (!segs[i].EndElementId.Equals(mirrorId))
                    {
                        continue;
                    }

                    Vector2 hitPt = segs[i].End;
                    Vector2 inDir = (segs[i].Start - hitPt).normalized;
                    Vector2 outDir = (segs[i + 1].End - hitPt).normalized;
                    float tanRad = mirror.TangentAngleDegrees * Mathf.Deg2Rad;
                    Vector2 norm = new Vector2(-Mathf.Sin(tanRad), Mathf.Cos(tanRad));
                    if (Vector2.Dot(inDir, norm) < 0f) norm = -norm;

                    float aNorm = Mathf.Atan2(norm.y, norm.x);
                    float aIn = Mathf.Atan2(inDir.y, inDir.x);
                    float aOut = Mathf.Atan2(outDir.y, outDir.x);

                    AddArc(hitPt, 0.55f, aNorm, aIn, y, new Color(1f, 0.85f, 0.28f, 0.72f));
                    AddArc(hitPt, 0.68f, aNorm, aOut, y, new Color(0.32f, 0.95f, 1f, 0.72f));
                    return;
                }
            }
        }

        private void AddArc(Vector2 center, float radius, float aStart, float aEnd, float y, Color color)
        {
            float delta = Mathf.DeltaAngle(aStart * Mathf.Rad2Deg, aEnd * Mathf.Rad2Deg) * Mathf.Deg2Rad;
            int steps = 12;
            for (int i = 0; i < steps; i++)
            {
                float t0 = aStart + delta * ((float)i / steps);
                float t1 = aStart + delta * ((float)(i + 1) / steps);
                Vector2 p0 = center + new Vector2(Mathf.Cos(t0), Mathf.Sin(t0)) * radius;
                Vector2 p1 = center + new Vector2(Mathf.Cos(t1), Mathf.Sin(t1)) * radius;
                AddLineQuad(p0, p1, y, 0.018f, color);
            }
        }

        private void AddRing(Vector2 center, float innerR, float outerR, float y, int segments, Color color)
        {
            int baseVert = _verts.Count;
            for (int i = 0; i <= segments; i++)
            {
                float a = (float)i / segments * Mathf.PI * 2f;
                Vector2 d = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                _verts.Add(OpticsPlaneXZ.ToWorld(center + d * innerR, y));
                _verts.Add(OpticsPlaneXZ.ToWorld(center + d * outerR, y));
                _cols.Add(color);
                _cols.Add(color);

                if (i < segments)
                {
                    int v = baseVert + i * 2;
                    _tris.Add(v); _tris.Add(v + 1); _tris.Add(v + 3);
                    _tris.Add(v); _tris.Add(v + 3); _tris.Add(v + 2);
                }
            }
        }

        private void AddLineQuad(Vector2 a, Vector2 b, float y, float halfWidth, Color color)
        {
            Vector2 d = b - a;
            if (d.sqrMagnitude < 1e-8f) return;
            Vector2 perp = new Vector2(-d.y, d.x).normalized * halfWidth;

            int v = _verts.Count;
            _verts.Add(OpticsPlaneXZ.ToWorld(a - perp, y));
            _verts.Add(OpticsPlaneXZ.ToWorld(a + perp, y));
            _verts.Add(OpticsPlaneXZ.ToWorld(b + perp, y));
            _verts.Add(OpticsPlaneXZ.ToWorld(b - perp, y));
            _cols.Add(color);
            _cols.Add(color);
            _cols.Add(color);
            _cols.Add(color);
            _tris.Add(v); _tris.Add(v + 1); _tris.Add(v + 2);
            _tris.Add(v); _tris.Add(v + 2); _tris.Add(v + 3);
        }
    }
}
