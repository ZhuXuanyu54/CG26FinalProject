using System.Collections.Generic;
using LightMaze.Gameplay;
using LightMaze.Optics;
using UnityEngine;
using UnityEngine.Rendering;

namespace LightMaze.Presentation
{
    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
    public sealed class LabAtmosphereView : MonoBehaviour
    {
        private const int MoteCount = 96;

        private struct Mote
        {
            public Vector3 Position;
            public Vector3 Velocity;
            public float Size;
            public float Phase;
        }

        private Mote[] _motes;
        private Mesh _mesh;
        private Material _material;
        private Vector3[] _vertices;
        private Vector2[] _uvs;
        private Vector2[] _uv2s;
        private Color[] _colors;
        private int[] _triangles;
        private Vector2 _roomHalfExtents = new Vector2(9f, 7f);

        public void Configure(Vector2 roomHalfExtents)
        {
            _roomHalfExtents = roomHalfExtents;
            EnsureResources();
        }

        private void Awake()
        {
            EnsureResources();
        }

        private void Update()
        {
            if (!Application.isPlaying || _motes == null || _mesh == null)
            {
                return;
            }

            float dt = Time.deltaTime;
            float t = Time.time;
            IReadOnlyList<BeamEmitter> emitters = OpticalSceneRegistry.Emitters;
            Camera cam = Camera.main;
            Vector3 right = cam != null ? cam.transform.right : Vector3.right;
            Vector3 up = cam != null ? cam.transform.up : Vector3.up;

            for (int i = 0; i < MoteCount; i++)
            {
                Mote mote = _motes[i];
                mote.Position += mote.Velocity * dt;
                if (mote.Position.x > _roomHalfExtents.x) mote.Position.x = -_roomHalfExtents.x;
                if (mote.Position.x < -_roomHalfExtents.x) mote.Position.x = _roomHalfExtents.x;
                if (mote.Position.z > _roomHalfExtents.y) mote.Position.z = -_roomHalfExtents.y;
                if (mote.Position.z < -_roomHalfExtents.y) mote.Position.z = _roomHalfExtents.y;
                if (mote.Position.y > 1.7f) mote.Position.y = 0.15f;
                if (mote.Position.y < 0.15f) mote.Position.y = 1.7f;
                _motes[i] = mote;

                Vector2 p2 = new Vector2(mote.Position.x, mote.Position.z);
                Color litColor = new Color(0.28f, 0.58f, 0.82f, 0.16f * (0.65f + 0.35f * Mathf.Sin(t * 2.2f + mote.Phase)));

                float bestBeamBoost = 0f;
                Color beamColor = litColor;
                for (int e = 0; e < emitters.Count; e++)
                {
                    BeamEmitter emitter = emitters[e];
                    if (emitter == null || !emitter.isActiveAndEnabled)
                    {
                        continue;
                    }

                    IReadOnlyList<BeamSegment2D> segs = emitter.LastTraceResult.Segments;
                    for (int s = 0; s < segs.Count; s++)
                    {
                        BeamSegment2D seg = segs[s];
                        float dist = OpticsMath2D.DistancePointToSegment(p2, new Segment2D(seg.Start, seg.End));
                        if (dist < 1.25f)
                        {
                            float boost = (1f - dist / 1.25f) * Mathf.Clamp01(seg.StartIntensity);
                            if (boost > bestBeamBoost)
                            {
                                bestBeamBoost = boost;
                                beamColor = OpticalColorUtility.ToDisplayColor(seg.ColorMask, emitter.BeamColor);
                            }
                        }
                    }
                }

                if (bestBeamBoost > 0.01f)
                {
                    litColor = Color.Lerp(litColor, beamColor, 0.85f);
                    litColor.a = Mathf.Clamp(0.14f + bestBeamBoost * 0.95f, 0f, 1.1f);
                }

                int v = i * 4;
                Vector3 u = right * mote.Size;
                Vector3 w = up * mote.Size;
                _vertices[v] = mote.Position - u - w;
                _vertices[v + 1] = mote.Position + u - w;
                _vertices[v + 2] = mote.Position + u + w;
                _vertices[v + 3] = mote.Position - u + w;

                _colors[v] = litColor;
                _colors[v + 1] = litColor;
                _colors[v + 2] = litColor;
                _colors[v + 3] = litColor;
            }

            _mesh.vertices = _vertices;
            _mesh.colors = _colors;
            _mesh.RecalculateBounds();
        }

        private void OnDestroy()
        {
            RuntimeMaterialUtility.DestroyRuntimeObject(_mesh);
            RuntimeMaterialUtility.DestroyRuntimeObject(_material);
        }

        private void EnsureResources()
        {
            if (_mesh != null)
            {
                return;
            }

            _mesh = new Mesh { name = "LightMaze Tyndall Motes Mesh" };
            _mesh.MarkDynamic();
            GetComponent<MeshFilter>().sharedMesh = _mesh;

            _material = RuntimeMaterialUtility.CreateFlare(1.1f);
            MeshRenderer mr = GetComponent<MeshRenderer>();
            mr.sharedMaterial = _material;
            mr.shadowCastingMode = ShadowCastingMode.Off;
            mr.receiveShadows = false;

            _motes = new Mote[MoteCount];
            _vertices = new Vector3[MoteCount * 4];
            _uvs = new Vector2[MoteCount * 4];
            _uv2s = new Vector2[MoteCount * 4];
            _colors = new Color[MoteCount * 4];
            _triangles = new int[MoteCount * 6];

            System.Random rng = new System.Random(2026);
            for (int i = 0; i < MoteCount; i++)
            {
                float x = (float)(rng.NextDouble() * 2.0 - 1.0) * _roomHalfExtents.x;
                float z = (float)(rng.NextDouble() * 2.0 - 1.0) * _roomHalfExtents.y;
                float y = 0.2f + (float)rng.NextDouble() * 1.4f;
                _motes[i] = new Mote
                {
                    Position = new Vector3(x, y, z),
                    Velocity = new Vector3(
                        ((float)rng.NextDouble() - 0.5f) * 0.25f,
                        ((float)rng.NextDouble() - 0.5f) * 0.08f,
                        ((float)rng.NextDouble() - 0.5f) * 0.25f),
                    Size = 0.06f + (float)rng.NextDouble() * 0.06f,
                    Phase = (float)rng.NextDouble() * Mathf.PI * 2f
                };

                int v = i * 4;
                _uvs[v] = new Vector2(0f, 0f);
                _uvs[v + 1] = new Vector2(1f, 0f);
                _uvs[v + 2] = new Vector2(1f, 1f);
                _uvs[v + 3] = new Vector2(0f, 1f);
                Vector2 mode = new Vector2(2f, 0f);
                _uv2s[v] = mode;
                _uv2s[v + 1] = mode;
                _uv2s[v + 2] = mode;
                _uv2s[v + 3] = mode;

                int t = i * 6;
                _triangles[t] = v;
                _triangles[t + 1] = v + 1;
                _triangles[t + 2] = v + 2;
                _triangles[t + 3] = v;
                _triangles[t + 4] = v + 2;
                _triangles[t + 5] = v + 3;
            }

            _mesh.vertices = _vertices;
            _mesh.uv = _uvs;
            _mesh.uv2 = _uv2s;
            _mesh.colors = _colors;
            _mesh.triangles = _triangles;
        }
    }
}
