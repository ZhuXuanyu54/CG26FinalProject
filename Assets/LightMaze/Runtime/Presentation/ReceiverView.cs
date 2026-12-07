using LightMaze.Gameplay;
using LightMaze.Optics;
using UnityEngine;
using UnityEngine.Rendering;

namespace LightMaze.Presentation
{
    public sealed class ReceiverView : MonoBehaviour
    {
        private const int RingSegments = 36;

        private LightReceiver _receiver;
        private Renderer _targetRenderer;
        private Material _material;
        private Color _offColor;
        private Color _onColor;

        private Mesh _chargeRingMesh;
        private Material _chargeRingMaterial;
        private Mesh _conduitMesh;
        private Material _conduitMaterial;
        private Vector3 _gateWorldPos;
        private bool _hasConduit;

        public void Bind(
            LightReceiver receiver,
            Renderer targetRenderer,
            Color offColor,
            Color onColor)
        {
            Bind(receiver, targetRenderer, offColor, onColor, new Vector3(7.4f, 0.04f, 0f), true);
        }

        public void Bind(
            LightReceiver receiver,
            Renderer targetRenderer,
            Color offColor,
            Color onColor,
            Vector3 gateConduitTargetWorld,
            bool showConduit)
        {
            Unsubscribe();
            _receiver = receiver;
            _targetRenderer = targetRenderer;
            _offColor = offColor;
            _onColor = onColor;
            _gateWorldPos = gateConduitTargetWorld;
            _hasConduit = showConduit;

            if (_material != null)
            {
                RuntimeMaterialUtility.DestroyRuntimeObject(_material);
            }

            _material = RuntimeMaterialUtility.CreateLit(_offColor, 0.25f, 0.78f);
            if (_targetRenderer != null)
            {
                _targetRenderer.sharedMaterial = _material;
            }

            EnsureVisualOverlays();
            Subscribe();
            ApplyIntensity(_receiver != null ? _receiver.ReceivedIntensity : 0f);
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
            RuntimeMaterialUtility.DestroyRuntimeObject(_material);
            RuntimeMaterialUtility.DestroyRuntimeObject(_chargeRingMesh);
            RuntimeMaterialUtility.DestroyRuntimeObject(_chargeRingMaterial);
            RuntimeMaterialUtility.DestroyRuntimeObject(_conduitMesh);
            RuntimeMaterialUtility.DestroyRuntimeObject(_conduitMaterial);
        }

        private void Subscribe()
        {
            if (_receiver != null)
            {
                _receiver.IntensityChanged -= OnIntensityChanged;
                _receiver.IntensityChanged += OnIntensityChanged;
                _receiver.StateChanged -= OnReceiverStateChanged;
                _receiver.StateChanged += OnReceiverStateChanged;
            }
        }

        private void Unsubscribe()
        {
            if (_receiver != null)
            {
                _receiver.IntensityChanged -= OnIntensityChanged;
                _receiver.StateChanged -= OnReceiverStateChanged;
            }
        }

        private void OnIntensityChanged(LightReceiver receiver, float intensity)
        {
            ApplyIntensity(intensity);
        }

        private void OnReceiverStateChanged(LightReceiver receiver, bool isLit)
        {
            ApplyIntensity(receiver != null ? receiver.ReceivedIntensity : 0f);
        }

        private void EnsureVisualOverlays()
        {
            if (_chargeRingMesh == null)
            {
                GameObject ringGo = new GameObject("Charge Ring Overlay");
                ringGo.transform.SetParent(transform, false);
                ringGo.transform.position = new Vector3(transform.position.x, 0.03f, transform.position.z);
                MeshFilter mf = ringGo.AddComponent<MeshFilter>();
                MeshRenderer mr = ringGo.AddComponent<MeshRenderer>();
                mr.shadowCastingMode = ShadowCastingMode.Off;
                mr.receiveShadows = false;

                _chargeRingMesh = new Mesh { name = "Receiver Charge Ring Mesh" };
                _chargeRingMesh.MarkDynamic();
                mf.sharedMesh = _chargeRingMesh;

                _chargeRingMaterial = RuntimeMaterialUtility.CreateAdditiveUnlit(Color.white);
                mr.sharedMaterial = _chargeRingMaterial;
            }

            if (_hasConduit && _conduitMesh == null)
            {
                GameObject conduitGo = new GameObject("Gate Power Conduit");
                conduitGo.transform.SetParent(transform, false);
                MeshFilter mf = conduitGo.AddComponent<MeshFilter>();
                MeshRenderer mr = conduitGo.AddComponent<MeshRenderer>();
                mr.shadowCastingMode = ShadowCastingMode.Off;
                mr.receiveShadows = false;

                _conduitMesh = new Mesh { name = "Receiver Gate Conduit Mesh" };
                _conduitMesh.MarkDynamic();
                mf.sharedMesh = _conduitMesh;

                _conduitMaterial = RuntimeMaterialUtility.CreateAdditiveUnlit(Color.white);
                mr.sharedMaterial = _conduitMaterial;
            }
        }

        private void ApplyIntensity(float intensity)
        {
            float threshold = _receiver != null ? _receiver.ActivationThreshold : 1f;
            float ratio = threshold > 1e-6f ? Mathf.Clamp01(intensity / threshold) : 0f;
            bool isLit = _receiver != null && _receiver.IsLit;

            Color targetOnColor = _onColor;
            if (_receiver != null && _receiver.RequiredColorMask != OpticalColorMask.None)
            {
                targetOnColor = OpticalColorUtility.ToDisplayColor(_receiver.RequiredColorMask, _onColor);
            }

            Color displayColor = Color.Lerp(_offColor, targetOnColor, ratio);
            float emissionBoost = isLit ? 2.6f : (ratio > 0.05f ? 1.25f : 0f);
            RuntimeMaterialUtility.SetColor(_material, displayColor, ratio > 0.01f, emissionBoost);

            UpdateChargeRing(ratio, isLit, targetOnColor);
            UpdateConduit(ratio, isLit, targetOnColor);
        }

        private void UpdateChargeRing(float ratio, bool isLit, Color activeColor)
        {
            if (_chargeRingMesh == null || _receiver == null)
            {
                return;
            }

            float innerR = _receiver.Radius * 1.18f;
            float outerR = _receiver.Radius * 1.44f;
            int totalSegments = RingSegments;

            Vector3[] verts = new Vector3[(totalSegments + 1) * 2];
            Color[] cols = new Color[(totalSegments + 1) * 2];
            int[] tris = new int[totalSegments * 6];

            Color dimBg = new Color(0.14f, 0.24f, 0.34f, 0.35f);
            Color litCol = isLit
                ? new Color(activeColor.r * 1.3f, activeColor.g * 1.3f, activeColor.b * 1.3f, 0.95f)
                : new Color(activeColor.r, activeColor.g, activeColor.b, 0.8f);

            for (int i = 0; i <= totalSegments; i++)
            {
                float t = (float)i / totalSegments;
                float angle = t * Mathf.PI * 2f;
                Vector3 dir = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));

                // Account for parent scale if attached to scaled primitive
                Vector3 localInner = transform.InverseTransformPoint(
                    new Vector3(transform.position.x, 0.03f, transform.position.z) + dir * innerR);
                Vector3 localOuter = transform.InverseTransformPoint(
                    new Vector3(transform.position.x, 0.03f, transform.position.z) + dir * outerR);

                int v = i * 2;
                verts[v] = localInner;
                verts[v + 1] = localOuter;

                Color c = t <= ratio ? litCol : dimBg;
                cols[v] = c;
                cols[v + 1] = c;

                if (i < totalSegments)
                {
                    int tri = i * 6;
                    tris[tri] = v;
                    tris[tri + 1] = v + 1;
                    tris[tri + 2] = v + 3;
                    tris[tri + 3] = v;
                    tris[tri + 4] = v + 3;
                    tris[tri + 5] = v + 2;
                }
            }

            _chargeRingMesh.Clear();
            _chargeRingMesh.vertices = verts;
            _chargeRingMesh.colors = cols;
            _chargeRingMesh.triangles = tris;
            _chargeRingMesh.RecalculateBounds();
        }

        private void UpdateConduit(float ratio, bool isLit, Color activeColor)
        {
            if (!_hasConduit || _conduitMesh == null)
            {
                return;
            }

            Vector3 startW = new Vector3(transform.position.x, 0.024f, transform.position.z);
            Vector3 endW = new Vector3(_gateWorldPos.x, 0.024f, _gateWorldPos.z);
            Vector3 delta = endW - startW;
            if (delta.sqrMagnitude < 1e-4f)
            {
                _conduitMesh.Clear();
                return;
            }

            Vector3 perp = Vector3.Cross(delta.normalized, Vector3.up) * 0.055f;
            Vector3[] verts =
            {
                transform.InverseTransformPoint(startW - perp),
                transform.InverseTransformPoint(startW + perp),
                transform.InverseTransformPoint(endW + perp),
                transform.InverseTransformPoint(endW - perp)
            };

            Color c = isLit
                ? new Color(activeColor.r * 1.2f, activeColor.g * 1.2f, activeColor.b * 1.2f, 0.85f)
                : new Color(0.12f, 0.22f, 0.30f, 0.18f + ratio * 0.25f);

            _conduitMesh.Clear();
            _conduitMesh.vertices = verts;
            _conduitMesh.colors = new[] { c, c, c, c };
            _conduitMesh.triangles = new[] { 0, 1, 2, 0, 2, 3 };
            _conduitMesh.RecalculateBounds();
        }
    }
}
