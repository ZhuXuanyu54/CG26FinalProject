using UnityEngine;

namespace LightMaze.Presentation
{
    [RequireComponent(typeof(Camera))]
    public sealed class CameraBloomPostProcess : MonoBehaviour
    {
        [SerializeField] private bool bloomEnabled = true;
        [SerializeField, Range(0.2f, 2.5f)] private float threshold = 0.85f;
        [SerializeField, Range(0f, 1f)] private float softKnee = 0.55f;
        [SerializeField, Range(0f, 2.5f)] private float bloomIntensity = 0.85f;
        [SerializeField, Range(0.6f, 2.0f)] private float exposure = 1.18f;

        private Material _material;
        private Camera _camera;
        private float _hazardTarget;
        private float _hazardCurrent;

        public bool BloomEnabled
        {
            get => bloomEnabled;
            set => bloomEnabled = value;
        }

        public void SetHazardAlarm(bool active)
        {
            _hazardTarget = active ? 1f : 0f;
        }

        private void Awake()
        {
            _camera = GetComponent<Camera>();
            if (_camera != null)
            {
                _camera.allowHDR = true;
            }
        }

        private void Update()
        {
            float target = _hazardTarget > 0.5f
                ? 0.55f + 0.45f * Mathf.Sin(Time.unscaledTime * 8f)
                : 0f;
            _hazardCurrent = Mathf.MoveTowards(_hazardCurrent, target, Time.unscaledDeltaTime * 4f);
        }

        private void OnDestroy()
        {
            RuntimeMaterialUtility.DestroyRuntimeObject(_material);
            _material = null;
        }

        private void OnRenderImage(RenderTexture source, RenderTexture destination)
        {
            if (!EnsureMaterial() || !bloomEnabled)
            {
                Graphics.Blit(source, destination);
                return;
            }

            int width = Mathf.Max(2, source.width / 2);
            int height = Mathf.Max(2, source.height / 2);
            RenderTextureFormat format = RenderTextureFormat.DefaultHDR;

            RenderTexture[] pyramid = new RenderTexture[4];
            for (int level = 0; level < pyramid.Length; level++)
            {
                pyramid[level] = RenderTexture.GetTemporary(width, height, 0, format);
                pyramid[level].filterMode = FilterMode.Bilinear;
                width = Mathf.Max(2, width / 2);
                height = Mathf.Max(2, height / 2);
            }

            _material.SetFloat("_Threshold", threshold);
            _material.SetFloat("_SoftKnee", softKnee);
            _material.SetFloat("_BloomIntensity", bloomIntensity);
            _material.SetFloat("_Exposure", exposure);
            _material.SetFloat("_HazardPulse", _hazardCurrent);

            // Pass 0: Prefilter
            Graphics.Blit(source, pyramid[0], _material, 0);

            // Pass 1: Downsample pyramid
            for (int level = 1; level < pyramid.Length; level++)
            {
                Graphics.Blit(pyramid[level - 1], pyramid[level], _material, 1);
            }

            // Pass 2: Additive tent upsample
            for (int level = pyramid.Length - 1; level > 0; level--)
            {
                Graphics.Blit(pyramid[level], pyramid[level - 1], _material, 2);
            }

            // Pass 3: Composite + ACES + Vignette
            _material.SetTexture("_BloomTex", pyramid[0]);
            Graphics.Blit(source, destination, _material, 3);

            for (int level = 0; level < pyramid.Length; level++)
            {
                RenderTexture.ReleaseTemporary(pyramid[level]);
            }
        }

        private bool EnsureMaterial()
        {
            if (_material != null)
            {
                return true;
            }

            Shader shader = RuntimeMaterialUtility.LoadBloomShader();
            if (shader == null || !shader.isSupported || shader.name == "Hidden/InternalErrorShader")
            {
                return false;
            }

            _material = new Material(shader)
            {
                hideFlags = HideFlags.HideAndDontSave
            };
            return true;
        }
    }
}
