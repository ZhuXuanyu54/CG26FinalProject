using System;
using System.Collections.Generic;
using LightMaze.Gameplay;
using LightMaze.Optics;
using UnityEngine;

namespace LightMaze.Presentation
{
    /// <summary>
    /// 清透毛玻璃 HUD：
    /// - 面板采样 <see cref="CameraBloomPostProcess.GlassBackdrop"/> 的模糊画面，叠加淡色、圆角、细描边、顶部高光与柔和投影；
    /// - 所有布局使用"虚拟单位"并按屏幕高度缩放，字号同步放大（而非缩放贴图），Retina 下文字依旧锐利；
    /// - 信息分区：左上关卡卡片、右上状态/开关卡片、右侧沙盒工具箱、底部居中胶囊操作栏。
    /// </summary>
    public sealed class DemoHud : MonoBehaviour
    {
        private const float ReferenceHeight = 860f;
        private const float Pad = 14f;

        private TwoReceiverGoal _goal;
        private MirrorInteractionController _interaction;
        private RayPropagationSystem _propagation;
        private CameraBloomPostProcess _bloom;
        private OrbitCameraController _orbitCamera;
        private OpticalGizmoView _gizmo;
        private OpticalAudioSynthesizer _audio;
        private LightReceiver[] _receivers;
        private string _levelName;
        private string _objective;
        private string _hint;
        private int _levelIndex;
        private int _levelCount;
        private bool _isSandbox;

        private Action _resetRequested;
        private Action _previousRequested;
        private Action _nextRequested;
        private Action<int> _levelSelectRequested;
        private Action<string> _sandboxActionRequested;

        // Visual resources
        private float _styleScale = -1f;
        private Material _glassMaterial;
        private bool _glassShaderChecked;
        private readonly List<Texture2D> _ownedTextures = new List<Texture2D>();
        private Texture2D _fallbackPanelTex;
        private Texture2D _blackTex;

        private GUIStyle _eyebrowStyle;
        private GUIStyle _titleStyle;
        private GUIStyle _bodyStyle;
        private GUIStyle _mutedStyle;
        private GUIStyle _badgeStyle;
        private GUIStyle _successStyle;
        private GUIStyle _dangerBannerStyle;
        private GUIStyle _starOnStyle;
        private GUIStyle _starOffStyle;
        private GUIStyle _buttonStyle;
        private GUIStyle _activeButtonStyle;
        private GUIStyle _chipStyle;
        private GUIStyle _activeChipStyle;
        private GUIStyle _metricStyle;

        private float _s = 1f;
        private float _vw;
        private float _vh;

        private enum GlassKind
        {
            Panel,
            Badge,
            BadgeLit,
            Danger,
            Success
        }

        public void Configure(
            TwoReceiverGoal goal,
            MirrorInteractionController interaction,
            LightReceiver[] receivers,
            string levelName,
            string objective,
            string hint,
            int levelIndex,
            int levelCount,
            Action resetRequested,
            Action previousRequested,
            Action nextRequested)
        {
            ConfigureExtended(
                goal,
                interaction,
                null,
                null,
                null,
                null,
                null,
                receivers,
                levelName,
                objective,
                hint,
                levelIndex,
                levelCount,
                false,
                resetRequested,
                previousRequested,
                nextRequested,
                null,
                null);
        }

        public void ConfigureExtended(
            TwoReceiverGoal goal,
            MirrorInteractionController interaction,
            RayPropagationSystem propagation,
            CameraBloomPostProcess bloom,
            OrbitCameraController orbitCamera,
            OpticalGizmoView gizmo,
            OpticalAudioSynthesizer audioSynthesizer,
            LightReceiver[] receivers,
            string levelName,
            string objective,
            string hint,
            int levelIndex,
            int levelCount,
            bool isSandbox,
            Action resetRequested,
            Action previousRequested,
            Action nextRequested,
            Action<int> levelSelectRequested,
            Action<string> sandboxActionRequested)
        {
            _goal = goal;
            _interaction = interaction;
            _propagation = propagation;
            _bloom = bloom;
            _orbitCamera = orbitCamera;
            _gizmo = gizmo;
            _audio = audioSynthesizer;
            _receivers = receivers;
            _levelName = levelName;
            _objective = objective;
            _hint = hint;
            _levelIndex = levelIndex;
            _levelCount = Mathf.Max(1, levelCount);
            _isSandbox = isSandbox;
            _resetRequested = resetRequested;
            _previousRequested = previousRequested;
            _nextRequested = nextRequested;
            _levelSelectRequested = levelSelectRequested;
            _sandboxActionRequested = sandboxActionRequested;
        }

        private void OnDestroy()
        {
            ReleaseTextures();
            RuntimeMaterialUtility.DestroyRuntimeObject(_glassMaterial);
            _glassMaterial = null;
        }

        private void OnGUI()
        {
            _s = Mathf.Clamp(Screen.height / ReferenceHeight, 0.85f, 3f);
            _vw = Screen.width / _s;
            _vh = Screen.height / _s;
            EnsureStyles();

            float leftBottom = DrawLevelCard();
            float rightBottom = DrawStatusCard();
            if (_isSandbox)
            {
                rightBottom = DrawSandboxToolbar(rightBottom + 10f);
            }

            DrawWorldSpaceBadges();
            float bottomTop = DrawBottomControlBar();
            DrawBanner(bottomTop);
        }

        // ───────────────────────────── Layout blocks ─────────────────────────────

        private float DrawLevelCard()
        {
            float rightCardWidth = 300f;
            float width = Mathf.Clamp(_vw - rightCardWidth - 3f * 16f, 260f, 540f);
            float x = 16f;
            float y = 14f;
            float inner = width - Pad * 2f;

            string eyebrow = _isSandbox
                ? "LIGHT MAZE · SANDBOX"
                : $"LIGHT MAZE · LEVEL {_levelIndex + 1:00} / {_levelCount:00}";
            string title = $"第 {_levelIndex + 1}/{_levelCount} 关 · {_levelName}";
            string objective = _objective ?? string.Empty;
            string hint = string.IsNullOrEmpty(_hint) ? string.Empty : "提示：" + _hint;

            float hTitle = VHeight(_titleStyle, title, inner);
            float hObjective = string.IsNullOrEmpty(objective) ? 0f : VHeight(_bodyStyle, objective, inner);
            float hHint = string.IsNullOrEmpty(hint) ? 0f : VHeight(_mutedStyle, hint, inner);
            float height = Pad + 16f + 2f + hTitle + (hObjective > 0f ? 4f + hObjective : 0f) + (hHint > 0f ? 3f + hHint : 0f) + Pad;

            Rect card = new Rect(x, y, width, height);
            DrawGlass(card, GlassKind.Panel, 16f);

            float cy = y + Pad;
            GUI.Label(R(x + Pad, cy, inner, 16f), eyebrow, _eyebrowStyle);
            cy += 18f;
            ShadowLabel(R(x + Pad, cy, inner, hTitle), title, _titleStyle);
            cy += hTitle;
            if (hObjective > 0f)
            {
                cy += 4f;
                GUI.Label(R(x + Pad, cy, inner, hObjective), objective, _bodyStyle);
                cy += hObjective;
            }

            if (hHint > 0f)
            {
                cy += 3f;
                GUI.Label(R(x + Pad, cy, inner, hHint), hint, _mutedStyle);
            }

            return card.yMax;
        }

        private float DrawStatusCard()
        {
            float width = 300f;
            float x = _vw - 16f - width;
            float y = 14f;
            float inner = width - Pad * 2f;

            bool showStars = !_isSandbox && _goal != null;
            bool showChips = _levelSelectRequested != null && _levelCount > 1;
            int toggleCount = (_orbitCamera != null ? 1 : 0) + (_bloom != null ? 1 : 0) + (_gizmo != null ? 1 : 0) + (_audio != null ? 1 : 0);
            int toggleRows = (toggleCount + 1) / 2;

            float height = Pad;
            if (showStars) height += 26f + 10f;
            if (showChips) height += 26f + 10f;
            if (toggleRows > 0) height += toggleRows * 30f + (toggleRows - 1) * 6f + 10f;
            height += Pad - 10f;
            height = Mathf.Max(height, 44f);

            Rect card = new Rect(x, y, width, height);
            DrawGlass(card, GlassKind.Panel, 16f);

            float cy = y + Pad;
            if (showStars)
            {
                for (int s = 1; s <= 3; s++)
                {
                    GUI.Label(R(x + Pad + (s - 1) * 22f, cy, 22f, 26f), "★", _goal.CurrentStars >= s ? _starOnStyle : _starOffStyle);
                }

                GUI.Label(R(x + Pad + 76f, cy + 1f, inner - 76f, 24f), $"总光强  {_goal.TotalReceivedIntensity:0.00}", _metricStyle);
                cy += 26f + 10f;
            }

            if (showChips)
            {
                float gap = 5f;
                float chip = Mathf.Min(30f, (inner - gap * (_levelCount - 1)) / _levelCount);
                for (int i = 0; i < _levelCount; i++)
                {
                    GUIStyle st = i == _levelIndex ? _activeChipStyle : _chipStyle;
                    if (GUI.Button(R(x + Pad + i * (chip + gap), cy, chip, 26f), (i + 1).ToString(), st))
                    {
                        _levelSelectRequested?.Invoke(i);
                    }
                }

                cy += 26f + 10f;
            }

            if (toggleRows > 0)
            {
                float colW = (inner - 6f) * 0.5f;
                int slot = 0;

                if (_orbitCamera != null)
                {
                    if (GUI.Button(SlotRect(x, cy, colW, slot++), _orbitCamera.IsTopDownMode ? "3D 视角 (V)" : "俯视图 (V)", _buttonStyle))
                    {
                        _orbitCamera.ToggleTopDownMode();
                    }
                }

                if (_bloom != null)
                {
                    if (GUI.Button(SlotRect(x, cy, colW, slot++), _bloom.BloomEnabled ? "泛光 · 开" : "泛光 · 关", _bloom.BloomEnabled ? _activeButtonStyle : _buttonStyle))
                    {
                        _bloom.BloomEnabled = !_bloom.BloomEnabled;
                    }
                }

                if (_gizmo != null)
                {
                    if (GUI.Button(SlotRect(x, cy, colW, slot++), _gizmo.ShowHint ? "提示 · 开" : "提示 (H)", _gizmo.ShowHint ? _activeButtonStyle : _buttonStyle))
                    {
                        _gizmo.ShowHint = !_gizmo.ShowHint;
                    }
                }

                if (_audio != null)
                {
                    if (GUI.Button(SlotRect(x, cy, colW, slot), _audio.Muted ? "静音 (M)" : "音效 · 开", !_audio.Muted ? _activeButtonStyle : _buttonStyle))
                    {
                        _audio.Muted = !_audio.Muted;
                    }
                }
            }

            return card.yMax;
        }

        private Rect SlotRect(float cardX, float top, float colW, int slot)
        {
            int col = slot % 2;
            int row = slot / 2;
            return R(cardX + Pad + col * (colW + 6f), top + row * 36f, colW, 30f);
        }

        private float DrawSandboxToolbar(float top)
        {
            float width = 300f;
            float x = _vw - 16f - width;
            float inner = width - Pad * 2f;
            float colW = (inner - 6f) * 0.5f;
            float height = Pad + 22f + 8f + 3f * 30f + 2f * 6f + Pad;

            Rect box = new Rect(x, top, width, height);
            DrawGlass(box, GlassKind.Panel, 16f);

            GUI.Label(R(x + Pad, top + Pad, inner, 22f), "光学沙盒实验台", _titleStyle);
            float cy = top + Pad + 30f;

            string[] labels = { "+ 高反镜", "+ 分光镜", "+ 三棱镜", "切换光源颜色", "删除选中", "重置实验台" };
            string[] actions = { "add_mirror", "add_splitter", "add_prism", "cycle_color", "delete_selected", "reset_sandbox" };
            for (int i = 0; i < labels.Length; i++)
            {
                int col = i % 2;
                int row = i / 2;
                if (GUI.Button(R(x + Pad + col * (colW + 6f), cy + row * 36f, colW, 30f), labels[i], _buttonStyle))
                {
                    _sandboxActionRequested?.Invoke(actions[i]);
                }
            }

            return box.yMax;
        }

        private void DrawWorldSpaceBadges()
        {
            Camera cam = Camera.main;
            if (cam == null)
            {
                return;
            }

            if (_receivers != null)
            {
                for (int i = 0; i < _receivers.Length; i++)
                {
                    LightReceiver rec = _receivers[i];
                    if (rec == null || !rec.isActiveAndEnabled) continue;

                    Vector3 screen = cam.WorldToScreenPoint(rec.transform.position + new Vector3(0f, 0.72f, 0f));
                    if (screen.z <= 0f) continue;

                    string colorTag = rec.RequiredColorMask == OpticalColorMask.None
                        ? string.Empty
                        : $"{OpticalColorUtility.FormatChineseName(rec.RequiredColorMask)} · ";
                    string txt = $"{colorTag}{rec.ReceivedIntensity:0.00} / {rec.ActivationThreshold:0.00}";

                    float w = Mathf.Max(112f, VWidth(_badgeStyle, txt) + 28f);
                    float h = 28f;
                    Rect badge = new Rect(screen.x / _s - w * 0.5f, (Screen.height - screen.y) / _s - h * 0.5f, w, h);
                    DrawGlass(badge, rec.IsLit ? GlassKind.BadgeLit : GlassKind.Badge, h * 0.5f);
                    GUI.Label(R(badge), txt, _badgeStyle);
                }
            }

            IReadOnlyList<HazardCore> hazards = OpticalSceneRegistry.Hazards;
            for (int i = 0; i < hazards.Count; i++)
            {
                HazardCore hazard = hazards[i];
                if (hazard == null || !hazard.isActiveAndEnabled) continue;

                Vector3 screen = cam.WorldToScreenPoint(hazard.transform.position + new Vector3(0f, 0.78f, 0f));
                if (screen.z <= 0f) continue;

                float w = 104f;
                float h = 26f;
                Rect badge = new Rect(screen.x / _s - w * 0.5f, (Screen.height - screen.y) / _s - h * 0.5f, w, h);
                DrawGlass(badge, hazard.IsTriggered ? GlassKind.Danger : GlassKind.Badge, h * 0.5f);
                GUI.Label(R(badge), hazard.IsTriggered ? "⚠ 警报触发" : "⚠ 禁区核心", _badgeStyle);
            }
        }

        private float DrawBottomControlBar()
        {
            float height = 64f;
            float width = Mathf.Min(_vw - 32f, 1000f);
            float x = (_vw - width) * 0.5f;
            float y = _vh - height - 16f;
            Rect bar = new Rect(x, y, width, height);
            DrawGlass(bar, GlassKind.Panel, 22f);

            IInteractableOptical selected = _interaction != null ? _interaction.SelectedOptical : null;
            string infoLine1 = selected != null
                ? $"{selected.DisplayTitle}  ·  角度 {selected.TangentAngleDegrees:0.0}°"
                : "左键拖动镜子 / 棱镜，拖外圈蓝环旋转";
            string infoLine2 = selected != null
                ? selected.DisplayMetrics
                : (_propagation != null
                    ? $"反射 {_propagation.TotalReflections} · 分束 {_propagation.TotalSplits} · 折射 {_propagation.TotalRefractions} · 全反射 {_propagation.TotalInternalReflections}    右键旋转视角 · Shift 精调 · Ctrl 5° 吸附"
                    : "右键旋转视角 · Shift 精调 · Ctrl 5° 吸附");

            float buttonsWidth = 4f * 46f + 3f * 4f + 14f + 3f * 86f + 2f * 6f;
            float textWidth = Mathf.Max(120f, width - buttonsWidth - 22f * 2f - 12f);

            GUI.Label(R(x + 22f, y + 11f, textWidth, 22f), infoLine1, _bodyStyle);
            GUI.Label(R(x + 22f, y + 34f, textWidth, 20f), infoLine2, _mutedStyle);

            float btnX = x + width - 22f - buttonsWidth;
            float btnY = y + (height - 34f) * 0.5f;
            bool prevEnabled = GUI.enabled;
            bool canRotate = selected != null && selected.CanRotate && _interaction != null;

            GUI.enabled = canRotate;
            string[] stepLabels = { "-1°", "-0.1°", "+0.1°", "+1°" };
            float[] steps = { -1f, -0.1f, 0.1f, 1f };
            for (int i = 0; i < 4; i++)
            {
                if (GUI.Button(R(btnX + i * 50f, btnY, 46f, 34f), stepLabels[i], _buttonStyle))
                {
                    _interaction.StepSelectedAngle(steps[i]);
                }
            }

            float navX = btnX + 4f * 46f + 3f * 4f + 14f;

            GUI.enabled = _levelIndex > 0 && _previousRequested != null;
            if (GUI.Button(R(navX, btnY, 86f, 34f), "上一关 (P)", _buttonStyle))
            {
                _previousRequested?.Invoke();
            }

            GUI.enabled = _resetRequested != null;
            if (GUI.Button(R(navX + 92f, btnY, 86f, 34f), "重置 (R)", _buttonStyle))
            {
                _resetRequested?.Invoke();
            }

            GUI.enabled = _nextRequested != null && (_isSandbox || (_goal != null && _goal.IsSolved));
            string nextLabel = _levelIndex + 1 < _levelCount ? "下一关 (N)" : "重玩 (N)";
            if (GUI.Button(R(navX + 184f, btnY, 86f, 34f), nextLabel, _activeButtonStyle))
            {
                _nextRequested?.Invoke();
            }

            GUI.enabled = prevEnabled;
            return y;
        }

        private void DrawBanner(float bottomBarTop)
        {
            string text;
            GlassKind kind;
            GUIStyle style;

            if (_propagation != null && _propagation.AnyHazardTriggered)
            {
                text = "⚠ 激光击中感光警报核心！请调整光路避开红色危险核心";
                kind = GlassKind.Danger;
                style = _dangerBannerStyle;
            }
            else if (_goal != null && _goal.IsSolved && !_isSandbox)
            {
                string starStr = new string('★', _goal.CurrentStars) + new string('☆', 3 - _goal.CurrentStars);
                text = _levelIndex + 1 < _levelCount
                    ? $"机关开启！{starStr}   按 N 进入下一关"
                    : $"全关卡通过！{starStr}";
                kind = GlassKind.Success;
                style = _successStyle;
            }
            else
            {
                return;
            }

            float w = Mathf.Min(_vw - 32f, VWidth(style, text) + 56f);
            float h = 46f;
            Rect banner = new Rect((_vw - w) * 0.5f, bottomBarTop - h - 14f, w, h);
            DrawGlass(banner, kind, h * 0.5f);
            GUI.Label(R(banner), text, style);
        }

        // ───────────────────────────── Glass rendering ─────────────────────────────

        private void DrawGlass(Rect virtualRect, GlassKind kind, float radius)
        {
            if (Event.current == null || Event.current.type != EventType.Repaint)
            {
                return;
            }

            Rect px = R(virtualRect);
            Material mat = EnsureGlassMaterial();
            if (mat == null)
            {
                Color prev = GUI.color;
                GUI.color = kind == GlassKind.Danger ? new Color(1f, 0.55f, 0.55f, 1f) : Color.white;
                GUI.DrawTexture(px, _fallbackPanelTex);
                GUI.color = prev;
                return;
            }

            Texture backdrop = CameraBloomPostProcess.GlassBackdrop;
            float margin = 16f * _s;
            float sw = Mathf.Max(1f, Screen.width);
            float sh = Mathf.Max(1f, Screen.height);

            Color tint = new Color(0.035f, 0.06f, 0.10f, 0.52f);
            Color border = new Color(0.62f, 0.88f, 1f, 0.34f);
            Color glow = new Color(0.35f, 0.8f, 1f, 0.05f);
            float shadow = 0.38f;
            float sheen = 1f;

            switch (kind)
            {
                case GlassKind.Badge:
                    tint.a = 0.5f;
                    shadow = 0.28f;
                    break;
                case GlassKind.BadgeLit:
                    tint = new Color(0.03f, 0.12f, 0.10f, 0.5f);
                    border = new Color(0.40f, 1f, 0.75f, 0.85f);
                    glow = new Color(0.30f, 1f, 0.70f, 0.22f);
                    shadow = 0.28f;
                    break;
                case GlassKind.Danger:
                    tint = new Color(0.22f, 0.025f, 0.04f, 0.58f);
                    border = new Color(1f, 0.40f, 0.42f, 0.85f);
                    glow = new Color(1f, 0.25f, 0.28f, 0.25f);
                    break;
                case GlassKind.Success:
                    tint = new Color(0.03f, 0.13f, 0.09f, 0.55f);
                    border = new Color(0.45f, 1f, 0.70f, 0.85f);
                    glow = new Color(0.35f, 1f, 0.65f, 0.22f);
                    break;
            }

            mat.SetVector("_ScreenUV", new Vector4(px.x / sw, 1f - px.yMax / sh, px.width / sw, px.height / sh));
            mat.SetVector("_RectPx", new Vector4(px.width, px.height, radius * _s, margin));
            mat.SetColor("_Tint", tint);
            mat.SetColor("_BorderColor", border);
            mat.SetColor("_GlowColor", glow);
            mat.SetVector("_Params", new Vector4(Mathf.Max(1f, _s), sheen, shadow, backdrop != null ? 1f : 0f));

            Rect quad = new Rect(px.x - margin, px.y - margin, px.width + margin * 2f, px.height + margin * 2f);
            Graphics.DrawTexture(quad, backdrop != null ? backdrop : _blackTex, mat);
        }

        private Material EnsureGlassMaterial()
        {
            if (_glassMaterial != null)
            {
                return _glassMaterial;
            }

            if (_glassShaderChecked)
            {
                return null;
            }

            _glassShaderChecked = true;
            Shader shader = RuntimeMaterialUtility.LoadGlassPanelShader();
            if (shader == null || !shader.isSupported || shader.name == "Hidden/InternalErrorShader")
            {
                return null;
            }

            _glassMaterial = new Material(shader) { hideFlags = HideFlags.HideAndDontSave };
            return _glassMaterial;
        }

        // ───────────────────────────── Helpers ─────────────────────────────

        private Rect R(float x, float y, float w, float h)
        {
            return new Rect(x * _s, y * _s, w * _s, h * _s);
        }

        private Rect R(Rect v)
        {
            return R(v.x, v.y, v.width, v.height);
        }

        private float VHeight(GUIStyle style, string text, float virtualWidth)
        {
            return style.CalcHeight(new GUIContent(text), virtualWidth * _s) / _s;
        }

        private float VWidth(GUIStyle style, string text)
        {
            return style.CalcSize(new GUIContent(text)).x / _s;
        }

        private static void ShadowLabel(Rect rect, string text, GUIStyle style)
        {
            Color prev = style.normal.textColor;
            style.normal.textColor = new Color(0f, 0f, 0f, 0.45f);
            GUI.Label(new Rect(rect.x + 1f, rect.y + 1f, rect.width, rect.height), text, style);
            style.normal.textColor = prev;
            GUI.Label(rect, text, style);
        }

        private int F(float size)
        {
            return Mathf.Max(8, Mathf.RoundToInt(size * _s));
        }

        private void EnsureStyles()
        {
            if (_titleStyle != null && Mathf.Abs(_styleScale - _s) < 0.01f)
            {
                return;
            }

            _styleScale = _s;
            ReleaseTextures();

            int r = Mathf.Max(4, Mathf.RoundToInt(9f * _s));
            Texture2D btnNormal = Own(MakeRoundedTex(r, new Color(1f, 1f, 1f, 0.07f), new Color(1f, 1f, 1f, 0.18f), _s));
            Texture2D btnHover = Own(MakeRoundedTex(r, new Color(0.40f, 0.82f, 1f, 0.20f), new Color(0.55f, 0.90f, 1f, 0.65f), _s));
            Texture2D btnPressed = Own(MakeRoundedTex(r, new Color(0.40f, 0.82f, 1f, 0.34f), new Color(0.65f, 0.95f, 1f, 0.85f), _s));
            Texture2D btnOn = Own(MakeRoundedTex(r, new Color(0.22f, 0.66f, 0.92f, 0.55f), new Color(0.70f, 0.95f, 1f, 0.85f), _s));
            Texture2D btnOnHover = Own(MakeRoundedTex(r, new Color(0.28f, 0.72f, 0.98f, 0.68f), new Color(0.85f, 0.98f, 1f, 0.95f), _s));
            _fallbackPanelTex = Own(MakeRoundedTex(r * 2, new Color(0.04f, 0.07f, 0.12f, 0.82f), new Color(0.62f, 0.88f, 1f, 0.35f), _s));
            _blackTex = Own(MakeSolidTex(Color.black));

            Font labFont = Resources.Load<Font>("LightMaze/LightMazeLabSC");
            Font mainFont = labFont != null ? labFont : GUI.skin.font;
            Font symbolFont = (labFont != null && labFont.HasCharacter('★')) ? labFont : GUI.skin.font;

            _eyebrowStyle = Label(mainFont, 10.5f, new Color(0.45f, 0.86f, 1f, 0.9f), FontStyle.Bold);
            _titleStyle = Label(mainFont, 18f, new Color(0.94f, 0.985f, 1f), FontStyle.Bold);
            _titleStyle.wordWrap = true;
            _bodyStyle = Label(mainFont, 13.5f, new Color(0.88f, 0.94f, 0.99f), FontStyle.Normal);
            _bodyStyle.wordWrap = true;
            _mutedStyle = Label(mainFont, 12f, new Color(0.64f, 0.76f, 0.88f), FontStyle.Normal);
            _mutedStyle.wordWrap = true;
            _metricStyle = Label(mainFont, 13.5f, new Color(0.88f, 0.96f, 1f), FontStyle.Bold);
            _metricStyle.alignment = TextAnchor.MiddleRight;

            _badgeStyle = Label(mainFont, 12.5f, new Color(0.95f, 0.99f, 1f), FontStyle.Bold);
            _badgeStyle.alignment = TextAnchor.MiddleCenter;
            _successStyle = Label(symbolFont, 18f, new Color(0.55f, 1f, 0.76f), FontStyle.Bold);
            _successStyle.alignment = TextAnchor.MiddleCenter;
            _dangerBannerStyle = Label(symbolFont, 16f, new Color(1f, 0.62f, 0.62f), FontStyle.Bold);
            _dangerBannerStyle.alignment = TextAnchor.MiddleCenter;
            _starOnStyle = Label(symbolFont, 19f, new Color(1f, 0.85f, 0.30f), FontStyle.Normal);
            _starOffStyle = Label(symbolFont, 19f, new Color(1f, 1f, 1f, 0.18f), FontStyle.Normal);

            RectOffset slice = new RectOffset(r + 1, r + 1, r + 1, r + 1);
            _buttonStyle = Button(mainFont, 12.5f, FontStyle.Normal, slice,
                btnNormal, btnHover, btnPressed, new Color(0.86f, 0.93f, 0.99f));
            _activeButtonStyle = Button(mainFont, 12.5f, FontStyle.Bold, slice,
                btnOn, btnOnHover, btnPressed, Color.white);
            _chipStyle = Button(mainFont, 12f, FontStyle.Bold, slice,
                btnNormal, btnHover, btnPressed, new Color(0.80f, 0.90f, 0.98f));
            _chipStyle.padding = new RectOffset(0, 0, 0, 0);
            _activeChipStyle = Button(mainFont, 12f, FontStyle.Bold, slice,
                btnOn, btnOnHover, btnPressed, Color.white);
            _activeChipStyle.padding = new RectOffset(0, 0, 0, 0);
        }

        private GUIStyle Label(Font font, float size, Color color, FontStyle fontStyle)
        {
            return new GUIStyle(GUI.skin.label)
            {
                font = font,
                fontSize = F(size),
                fontStyle = fontStyle,
                wordWrap = false,
                clipping = TextClipping.Clip,
                padding = new RectOffset(0, 0, 0, 0),
                margin = new RectOffset(0, 0, 0, 0),
                normal = { textColor = color }
            };
        }

        private GUIStyle Button(Font font, float size, FontStyle fontStyle, RectOffset slice,
            Texture2D normal, Texture2D hover, Texture2D pressed, Color text)
        {
            return new GUIStyle(GUI.skin.button)
            {
                font = font,
                fontSize = F(size),
                fontStyle = fontStyle,
                alignment = TextAnchor.MiddleCenter,
                border = slice,
                padding = new RectOffset(F(6f), F(6f), F(2f), F(2f)),
                margin = new RectOffset(0, 0, 0, 0),
                clipping = TextClipping.Clip,
                normal = { background = normal, textColor = text },
                hover = { background = hover, textColor = Color.white },
                active = { background = pressed, textColor = Color.white },
                focused = { background = normal, textColor = text },
                onNormal = { background = normal, textColor = text },
                onHover = { background = hover, textColor = Color.white },
                onActive = { background = pressed, textColor = Color.white }
            };
        }

        private Texture2D Own(Texture2D tex)
        {
            _ownedTextures.Add(tex);
            return tex;
        }

        private void ReleaseTextures()
        {
            for (int i = 0; i < _ownedTextures.Count; i++)
            {
                RuntimeMaterialUtility.DestroyRuntimeObject(_ownedTextures[i]);
            }

            _ownedTextures.Clear();
            _fallbackPanelTex = null;
            _blackTex = null;
        }

        /// <summary>生成抗锯齿圆角矩形贴图（9 宫格拉伸用）：半透明填充 + 发丝描边 + 自上而下的轻微渐变。</summary>
        private static Texture2D MakeRoundedTex(int radius, Color fill, Color border, float borderPx)
        {
            int n = radius * 2 + 3;
            Texture2D tex = new Texture2D(n, n, TextureFormat.RGBA32, false)
            {
                hideFlags = HideFlags.HideAndDontSave,
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };

            float half = n * 0.5f;
            float bw = Mathf.Max(1f, borderPx);
            Color[] pixels = new Color[n * n];
            for (int y = 0; y < n; y++)
            {
                float t = n > 1 ? y / (float)(n - 1) : 1f; // 1 = top row
                for (int x = 0; x < n; x++)
                {
                    float px = x + 0.5f - half;
                    float py = y + 0.5f - half;
                    float qx = Mathf.Abs(px) - (half - radius);
                    float qy = Mathf.Abs(py) - (half - radius);
                    float outside = new Vector2(Mathf.Max(qx, 0f), Mathf.Max(qy, 0f)).magnitude;
                    float d = outside + Mathf.Min(Mathf.Max(qx, qy), 0f) - radius;

                    float inside = Mathf.Clamp01(0.5f - d);
                    float fa = fill.a * inside * Mathf.Lerp(0.8f, 1.2f, t);
                    float ring = Mathf.Clamp01(1f - Mathf.Abs(d + bw * 0.5f) / (bw * 0.5f + 0.5f));
                    float ba = border.a * ring * Mathf.Clamp01(1f - d) * Mathf.Lerp(0.6f, 1f, t);

                    float outA = ba + fa * (1f - ba);
                    Color c = outA > 1e-4f
                        ? (border * ba + fill * (fa * (1f - ba))) / outA
                        : fill;
                    c.a = Mathf.Clamp01(outA);
                    pixels[y * n + x] = c;
                }
            }

            tex.SetPixels(pixels);
            tex.Apply(false, false);
            return tex;
        }

        private static Texture2D MakeSolidTex(Color color)
        {
            Texture2D tex = new Texture2D(1, 1, TextureFormat.RGBA32, false)
            {
                hideFlags = HideFlags.HideAndDontSave
            };
            tex.SetPixel(0, 0, color);
            tex.Apply();
            return tex;
        }
    }
}
