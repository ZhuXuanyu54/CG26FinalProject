using System;
using System.Collections.Generic;
using LightMaze.Gameplay;
using LightMaze.Optics;
using UnityEngine;

namespace LightMaze.Presentation
{
    public sealed class DemoHud : MonoBehaviour
    {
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

        private Texture2D _panelTex;
        private Texture2D _accentTex;
        private Texture2D _dangerTex;
        private Texture2D _btnBgTex;
        private Texture2D _btnActiveTex;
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
            RuntimeMaterialUtility.DestroyRuntimeObject(_panelTex);
            RuntimeMaterialUtility.DestroyRuntimeObject(_accentTex);
            RuntimeMaterialUtility.DestroyRuntimeObject(_dangerTex);
            RuntimeMaterialUtility.DestroyRuntimeObject(_btnBgTex);
            RuntimeMaterialUtility.DestroyRuntimeObject(_btnActiveTex);
        }

        private void OnGUI()
        {
            EnsureStyles();

            DrawTopHeaderBar();
            DrawWorldSpaceBadges();
            DrawBottomControlBar();

            if (_isSandbox)
            {
                DrawSandboxToolbar();
            }

            if (_propagation != null && _propagation.AnyHazardTriggered)
            {
                GUI.Label(
                    new Rect(Screen.width * 0.5f - 260f, 66f, 520f, 38f),
                    "⚠ 激光击中感光警报核心！请调整光路避开红色危险核心",
                    _dangerBannerStyle);
            }
            else if (_goal != null && _goal.IsSolved && !_isSandbox)
            {
                string starStr = new string('★', _goal.CurrentStars) + new string('☆', 3 - _goal.CurrentStars);
                string solvedMsg = _levelIndex + 1 < _levelCount
                    ? $"机关开启！{starStr}  可按 N 进入下一关"
                    : $"全关卡通过！{starStr}";
                GUI.Label(
                    new Rect(Screen.width * 0.5f - 260f, 66f, 520f, 38f),
                    solvedMsg,
                    _successStyle);
            }
        }

        private void DrawTopHeaderBar()
        {
            float barWidth = Screen.width - 24f;
            Rect topBar = new Rect(12f, 10f, barWidth, 52f);
            DrawGlassPanel(topBar, _panelTex, _accentTex);

            GUI.Label(
                new Rect(24f, 14f, 310f, 24f),
                $"第 {_levelIndex + 1}/{_levelCount} 关 · {_levelName}",
                _titleStyle);
            GUI.Label(
                new Rect(24f, 36f, Mathf.Max(220f, barWidth - 620f), 20f),
                $"{_objective}  ({_hint})",
                _mutedStyle);

            // Stars & total power telemetry
            if (!_isSandbox && _goal != null)
            {
                float starX = Mathf.Max(340f, barWidth - 545f);
                for (int s = 1; s <= 3; s++)
                {
                    GUI.Label(
                        new Rect(starX + (s - 1) * 20f, 14f, 20f, 24f),
                        "★",
                        _goal.CurrentStars >= s ? _starOnStyle : _starOffStyle);
                }

                GUI.Label(
                    new Rect(starX + 66f, 17f, 140f, 20f),
                    $"总光强 {_goal.TotalReceivedIntensity:0.00}",
                    _bodyStyle);
            }

            // Level quick-jump buttons 1..N
            float jumpStartX = barWidth - 320f;
            if (jumpStartX > 360f)
            {
                for (int i = 0; i < _levelCount; i++)
                {
                    Rect btnRect = new Rect(jumpStartX + i * 26f, 12f, 23f, 20f);
                    GUIStyle st = i == _levelIndex ? _activeButtonStyle : _buttonStyle;
                    if (GUI.Button(btnRect, (i + 1).ToString(), st))
                    {
                        _levelSelectRequested?.Invoke(i);
                    }
                }
            }

            // View & FX toggles
            float fxX = barWidth - 320f;
            if (_orbitCamera != null && GUI.Button(new Rect(fxX, 35f, 76f, 20f),
                _orbitCamera.IsTopDownMode ? "3D视角(V)" : "俯视图(V)", _buttonStyle))
            {
                _orbitCamera.ToggleTopDownMode();
            }

            if (_bloom != null && GUI.Button(new Rect(fxX + 80f, 35f, 68f, 20f),
                _bloom.BloomEnabled ? "泛光:开" : "泛光:关", _bloom.BloomEnabled ? _activeButtonStyle : _buttonStyle))
            {
                _bloom.BloomEnabled = !_bloom.BloomEnabled;
            }

            if (_gizmo != null && GUI.Button(new Rect(fxX + 152f, 35f, 68f, 20f),
                _gizmo.ShowHint ? "提示:开" : "提示(H)", _gizmo.ShowHint ? _activeButtonStyle : _buttonStyle))
            {
                _gizmo.ShowHint = !_gizmo.ShowHint;
            }

            if (_audio != null && GUI.Button(new Rect(fxX + 224f, 35f, 68f, 20f),
                _audio.Muted ? "静音(M)" : "音效:开", !_audio.Muted ? _activeButtonStyle : _buttonStyle))
            {
                _audio.Muted = !_audio.Muted;
            }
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

                    Vector3 worldPos = rec.transform.position + new Vector3(0f, 0.72f, 0f);
                    Vector3 screen = cam.WorldToScreenPoint(worldPos);
                    if (screen.z <= 0f) continue;

                    float guiX = screen.x - 62f;
                    float guiY = Screen.height - screen.y - 18f;
                    Rect badgeRect = new Rect(guiX, guiY, 124f, 34f);
                    DrawGlassPanel(badgeRect, _panelTex, rec.IsLit ? _accentTex : null);

                    string colorTag = rec.RequiredColorMask == OpticalColorMask.None
                        ? ""
                        : $"[{OpticalColorUtility.FormatChineseName(rec.RequiredColorMask)}] ";
                    string txt = $"{colorTag}{rec.ReceivedIntensity:0.00}/{rec.ActivationThreshold:0.00}";
                    GUI.Label(badgeRect, txt, _badgeStyle);
                }
            }

            IReadOnlyList<HazardCore> hazards = OpticalSceneRegistry.Hazards;
            for (int i = 0; i < hazards.Count; i++)
            {
                HazardCore hazard = hazards[i];
                if (hazard == null || !hazard.isActiveAndEnabled) continue;

                Vector3 screen = cam.WorldToScreenPoint(hazard.transform.position + new Vector3(0f, 0.78f, 0f));
                if (screen.z <= 0f) continue;

                Rect badgeRect = new Rect(screen.x - 46f, Screen.height - screen.y - 14f, 92f, 22f);
                DrawGlassPanel(badgeRect, _panelTex, hazard.IsTriggered ? _dangerTex : null);
                GUI.Label(badgeRect, hazard.IsTriggered ? "⚠ 警报触发" : "⚠ 禁区核心", _badgeStyle);
            }
        }

        private void DrawBottomControlBar()
        {
            float width = Mathf.Min(Screen.width - 24f, 920f);
            float x = (Screen.width - width) * 0.5f;
            float y = Screen.height - 68f;
            Rect bar = new Rect(x, y, width, 56f);
            DrawGlassPanel(bar, _panelTex, _accentTex);

            IInteractableOptical selected = _interaction != null ? _interaction.SelectedOptical : null;
            string infoLine1 = selected != null
                ? $"{selected.DisplayTitle}  |  角度 {selected.TangentAngleDegrees:0.0}°"
                : "左键点击镜子/棱镜拖动，拖拽外圈蓝环旋转（右键旋转视角 · Shift 精调 · Ctrl 5°吸附）";
            string infoLine2 = selected != null
                ? selected.DisplayMetrics
                : (_propagation != null
                    ? $"实时光线统计：反射 {_propagation.TotalReflections} 次 · 分束 {_propagation.TotalSplits} 次 · 折射 {_propagation.TotalRefractions} 次 · 全反射 {_propagation.TotalInternalReflections} 次"
                    : string.Empty);

            GUI.Label(new Rect(x + 14f, y + 6f, width - 470f, 22f), infoLine1, _bodyStyle);
            GUI.Label(new Rect(x + 14f, y + 29f, width - 470f, 20f), infoLine2, _mutedStyle);

            float btnX = x + width - 452f;
            bool prevEnabled = GUI.enabled;
            bool canRotate = selected != null && selected.CanRotate;

            GUI.enabled = canRotate;
            if (GUI.Button(new Rect(btnX, y + 14f, 38f, 28f), "-1°", _buttonStyle)) _interaction.StepSelectedAngle(-1f);
            if (GUI.Button(new Rect(btnX + 41f, y + 14f, 44f, 28f), "-0.1°", _buttonStyle)) _interaction.StepSelectedAngle(-0.1f);
            if (GUI.Button(new Rect(btnX + 88f, y + 14f, 44f, 28f), "+0.1°", _buttonStyle)) _interaction.StepSelectedAngle(0.1f);
            if (GUI.Button(new Rect(btnX + 135f, y + 14f, 38f, 28f), "+1°", _buttonStyle)) _interaction.StepSelectedAngle(1f);

            GUI.enabled = _levelIndex > 0 && _previousRequested != null;
            if (GUI.Button(new Rect(btnX + 184f, y + 14f, 76f, 28f), "上一关(P)", _buttonStyle))
            {
                _previousRequested?.Invoke();
            }

            GUI.enabled = _resetRequested != null;
            if (GUI.Button(new Rect(btnX + 264f, y + 14f, 76f, 28f), "重置(R)", _buttonStyle))
            {
                _resetRequested?.Invoke();
            }

            GUI.enabled = _nextRequested != null && (_isSandbox || (_goal != null && _goal.IsSolved));
            string nextLabel = _levelIndex + 1 < _levelCount ? "下一关(N)" : "重玩(N)";
            if (GUI.Button(new Rect(btnX + 344f, y + 14f, 94f, 28f), nextLabel, _activeButtonStyle))
            {
                _nextRequested?.Invoke();
            }

            GUI.enabled = prevEnabled;
        }

        private void DrawSandboxToolbar()
        {
            Rect box = new Rect(Screen.width - 178f, 74f, 166f, 214f);
            DrawGlassPanel(box, _panelTex, _accentTex);
            GUI.Label(new Rect(box.x + 12f, box.y + 8f, 142f, 22f), "光学沙盒实验台", _titleStyle);

            if (GUI.Button(new Rect(box.x + 12f, box.y + 36f, 142f, 26f), "+ 添加高反镜", _buttonStyle))
                _sandboxActionRequested?.Invoke("add_mirror");
            if (GUI.Button(new Rect(box.x + 12f, box.y + 66f, 142f, 26f), "+ 添加分光镜", _buttonStyle))
                _sandboxActionRequested?.Invoke("add_splitter");
            if (GUI.Button(new Rect(box.x + 12f, box.y + 96f, 142f, 26f), "+ 添加三棱镜", _buttonStyle))
                _sandboxActionRequested?.Invoke("add_prism");
            if (GUI.Button(new Rect(box.x + 12f, box.y + 126f, 142f, 26f), "切换光源颜色", _buttonStyle))
                _sandboxActionRequested?.Invoke("cycle_color");
            if (GUI.Button(new Rect(box.x + 12f, box.y + 156f, 142f, 26f), "删除选中元件", _buttonStyle))
                _sandboxActionRequested?.Invoke("delete_selected");
            if (GUI.Button(new Rect(box.x + 12f, box.y + 184f, 142f, 24f), "重置实验台", _buttonStyle))
                _sandboxActionRequested?.Invoke("reset_sandbox");
        }

        private static void DrawGlassPanel(Rect rect, Texture2D fill, Texture2D border)
        {
            if (fill != null)
            {
                GUI.DrawTexture(rect, fill);
            }

            if (border != null)
            {
                GUI.DrawTexture(new Rect(rect.x, rect.y, rect.width, 1.5f), border);
                GUI.DrawTexture(new Rect(rect.x, rect.yMax - 1.5f, rect.width, 1.5f), border);
            }
        }

        private void EnsureStyles()
        {
            if (_titleStyle != null)
            {
                return;
            }

            _panelTex = MakeSolidTex(new Color(0.03f, 0.055f, 0.095f, 0.84f));
            _accentTex = MakeSolidTex(new Color(0.22f, 0.82f, 0.98f, 0.55f));
            _dangerTex = MakeSolidTex(new Color(1f, 0.22f, 0.24f, 0.85f));
            _btnBgTex = MakeSolidTex(new Color(0.10f, 0.16f, 0.25f, 0.92f));
            _btnActiveTex = MakeSolidTex(new Color(0.12f, 0.44f, 0.62f, 0.95f));
            Texture2D btnBg = _btnBgTex;
            Texture2D btnActiveBg = _btnActiveTex;

            Font labFont = Resources.Load<Font>("LightMaze/LightMazeLabSC");
            Font mainFont = labFont != null ? labFont : GUI.skin.font;
            Font symbolFont = (labFont != null && labFont.HasCharacter('★')) ? labFont : GUI.skin.font;

            _titleStyle = new GUIStyle(GUI.skin.label)
            {
                font = mainFont,
                fontSize = 15,
                fontStyle = FontStyle.Bold,
                normal = { textColor = new Color(0.74f, 0.94f, 1f) }
            };
            _bodyStyle = new GUIStyle(GUI.skin.label)
            {
                font = mainFont,
                fontSize = 13,
                wordWrap = false,
                normal = { textColor = new Color(0.92f, 0.95f, 0.98f) }
            };
            _mutedStyle = new GUIStyle(GUI.skin.label)
            {
                font = mainFont,
                fontSize = 12,
                wordWrap = false,
                normal = { textColor = new Color(0.68f, 0.78f, 0.88f) }
            };
            _badgeStyle = new GUIStyle(GUI.skin.label)
            {
                font = mainFont,
                fontSize = 12,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter,
                normal = { textColor = new Color(0.94f, 0.98f, 1f) }
            };
            _successStyle = new GUIStyle(GUI.skin.label)
            {
                font = symbolFont,
                fontSize = 21,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter,
                normal = { textColor = new Color(0.32f, 1f, 0.62f) }
            };
            _dangerBannerStyle = new GUIStyle(GUI.skin.label)
            {
                font = symbolFont,
                fontSize = 19,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter,
                normal = { textColor = new Color(1f, 0.34f, 0.34f) }
            };
            _starOnStyle = new GUIStyle(GUI.skin.label)
            {
                font = symbolFont,
                fontSize = 18,
                normal = { textColor = new Color(1f, 0.84f, 0.22f) }
            };
            _starOffStyle = new GUIStyle(GUI.skin.label)
            {
                font = symbolFont,
                fontSize = 18,
                normal = { textColor = new Color(0.28f, 0.36f, 0.44f) }
            };
            _buttonStyle = new GUIStyle(GUI.skin.button)
            {
                font = mainFont,
                fontSize = 12,
                normal = { background = btnBg, textColor = new Color(0.88f, 0.94f, 0.98f) },
                hover = { background = btnActiveBg, textColor = Color.white }
            };
            _activeButtonStyle = new GUIStyle(GUI.skin.button)
            {
                font = mainFont,
                fontSize = 12,
                fontStyle = FontStyle.Bold,
                normal = { background = btnActiveBg, textColor = Color.white },
                hover = { background = btnActiveBg, textColor = Color.white }
            };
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
