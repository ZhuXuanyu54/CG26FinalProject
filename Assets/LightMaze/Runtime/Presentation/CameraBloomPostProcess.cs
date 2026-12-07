using UnityEngine;

namespace LightMaze.Presentation
{
    [RequireComponent(typeof(Camera))]
    public sealed class CameraBloomPostProcess : MonoBehaviour
    {
        [SerializeField] private bool bloomEnabled = true;
        [SerializeField, Range(0.2f, 2.5f)] private float threshold = 1.05f;
        [SerializeField, Range(0f, 1f)] private float softKnee = 0.35f;
        [SerializeField, Range(0f, 2.5f)] private float bloomIntensity = 0.6f;
        [SerializeField, Range(0.6f, 2.0f)] private float exposure = 1.08f;
        [SerializeField, Range(0f, 1.5f)] private float sharpness = 0.45f;

        private Material _material;
        private Camera _camera;
        private float _hazardTarget;
        private float _hazardCurrent;
        private RenderTexture _glassBackdrop;

        /// <summary>最近一帧的磨砂模糊背景（已色调映射），HUD 毛玻璃面板采样用；可能为 null。</summary>
        public static Texture GlassBackdrop { get; private set; }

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
            if (_glassBackdrop != null)
            {
                if (GlassBackdrop == _glassBackdrop)
                {
                    GlassBackdrop = null;
                }

                _glassBackdrop.Release();
                RuntimeMaterialUtility.DestroyRuntimeObject(_glassBackdrop);
                _glassBackdrop = null;
            }
        }

        /// <summary>
        /// 毛玻璃背景：把当前画面缩到 1/16 再帐篷滤波放大到 1/4，得到一张柔和的模糊图，
        /// 供 HUD 面板按屏幕坐标采样，实现"透出背后光束"的磨砂玻璃效果。
        /// </summary>
        private void UpdateGlassBackdrop(RenderTexture source)
        {
            int w = Mathf.Max(4, source.width / 4);
            int h = Mathf.Max(4, source.height / 4);
            if (_glassBackdrop == null || _glassBackdrop.width != w || _glassBackdrop.height != h)
            {
                if (_glassBackdrop != null)
                {
                    _glassBackdrop.Release();
                    RuntimeMaterialUtility.DestroyRuntimeObject(_glassBackdrop);
                }

                _glassBackdrop = new RenderTexture(w, h, 0, RenderTextureFormat.ARGB32)
                {
                    name = "LightMaze Glass Backdrop",
                    filterMode = FilterMode.Bilinear,
                    wrapMode = TextureWrapMode.Clamp,
                    hideFlags = HideFlags.HideAndDontSave
                };
                _glassBackdrop.Create();
            }

            RenderTextureFormat format = RenderTextureFormat.DefaultHDR;
            RenderTexture a = RenderTexture.GetTemporary(Mathf.Max(2, source.width / 2), Mathf.Max(2, source.height / 2), 0, format);
            RenderTexture b = RenderTexture.GetTemporary(Mathf.Max(2, source.width / 4), Mathf.Max(2, source.height / 4), 0, format);
            RenderTexture c = RenderTexture.GetTemporary(Mathf.Max(2, source.width / 8), Mathf.Max(2, source.height / 8), 0, format);
            RenderTexture d = RenderTexture.GetTemporary(Mathf.Max(2, source.width / 16), Mathf.Max(2, source.height / 16), 0, format);
            a.filterMode = b.filterMode = c.filterMode = d.filterMode = FilterMode.Bilinear;

            Graphics.Blit(source, a, _material, 1);
            Graphics.Blit(a, b, _material, 1);
            Graphics.Blit(b, c, _material, 1);
            Graphics.Blit(c, d, _material, 1);
            Graphics.Blit(d, _glassBackdrop, _material, 4);

            RenderTexture.ReleaseTemporary(a);
            RenderTexture.ReleaseTemporary(b);
            RenderTexture.ReleaseTemporary(c);
            RenderTexture.ReleaseTemporary(d);

            GlassBackdrop = _glassBackdrop;
        }

        private void OnRenderImage(RenderTexture source, RenderTexture destination)
        {
            if (!EnsureMaterial())
            {
                Graphics.Blit(source, destination);
                return;
            }

            _material.SetFloat("_Exposure", exposure);
            UpdateGlassBackdrop(source);

            if (!bloomEnabled)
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
            _material.SetFloat("_Sharpness", sharpness);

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
