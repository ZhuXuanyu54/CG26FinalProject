using LightMaze.Gameplay;
using LightMaze.Presentation;
using UnityEngine;

namespace LightMaze.Bootstrap
{
    [DisallowMultipleComponent]
    public sealed class LightMazeBootstrap : MonoBehaviour
    {
        private const string GeneratedRootName = "[LightMaze] Generated Demo";

        private DemoLevelDefinition[] _levels;
        private Transform _generatedRoot;
        private DemoLevelRuntime _runtime;
        private int _currentLevelIndex;
        private int _pendingLevelIndex = -1;

        public int CurrentLevelIndex => _currentLevelIndex;
        public int LevelCount => _levels != null ? _levels.Length : 0;

        private void Awake()
        {
            EnsureLevels();
            BuildLevel(0);
        }

        private void Update()
        {
            HandleLevelHotkeys();

            if (_pendingLevelIndex < 0)
            {
                return;
            }

            int requestedIndex = _pendingLevelIndex;
            _pendingLevelIndex = -1;
            BuildLevel(requestedIndex);
        }

        [ContextMenu("Rebuild Demo Level")]
        public void BuildDemo()
        {
            EnsureLevels();
            if (Application.isPlaying && _runtime != null)
            {
                RequestLevel(_currentLevelIndex);
            }
            else
            {
                BuildLevel(_currentLevelIndex);
            }
        }

        public void RequestLevel(int levelIndex)
        {
            EnsureLevels();
            if (levelIndex < 0 || levelIndex >= _levels.Length)
            {
                return;
            }

            if (!Application.isPlaying)
            {
                BuildLevel(levelIndex);
                return;
            }

            _pendingLevelIndex = levelIndex;
        }

        public void RequestPreviousLevel()
        {
            if (_currentLevelIndex > 0)
            {
                RequestLevel(_currentLevelIndex - 1);
            }
        }

        public void RequestNextLevel()
        {
            bool isSandbox = _runtime != null && _runtime.Definition != null && _runtime.Definition.IsSandbox;
            if (!isSandbox && _runtime != null && _runtime.Goal != null && !_runtime.Goal.IsSolved)
            {
                return;
            }

            EnsureLevels();
            RequestLevel((_currentLevelIndex + 1) % _levels.Length);
        }

        public void ResetCurrentLevel()
        {
            if (_runtime != null && _runtime.Definition != null && _runtime.Definition.IsSandbox)
            {
                RequestLevel(_currentLevelIndex);
                return;
            }

            if (_runtime != null && _runtime.Interaction != null)
            {
                _runtime.Interaction.ResetMirrors();
            }
        }

        private void OnDestroy()
        {
            if (_runtime != null)
            {
                _runtime.DisposeMaterials();
                _runtime = null;
            }
        }

        private void EnsureLevels()
        {
            if (_levels == null || _levels.Length == 0)
            {
                _levels = DemoLevelDefinition.CreateCampaign();
            }
        }

        private void BuildLevel(int levelIndex)
        {
            EnsureLevels();
            _currentLevelIndex = Mathf.Clamp(levelIndex, 0, _levels.Length - 1);

            Transform existing = transform.Find(GeneratedRootName);
            if (existing != null)
            {
                existing.gameObject.SetActive(false);
                if (_runtime != null)
                {
                    _runtime.DisposeMaterials();
                    _runtime = null;
                }

                if (Application.isPlaying)
                {
                    Destroy(existing.gameObject);
                }
                else
                {
                    DestroyImmediate(existing.gameObject);
                }
            }

            GameObject generated = new GameObject(GeneratedRootName);
            _generatedRoot = generated.transform;
            _generatedRoot.SetParent(transform, false);
            _runtime = DemoLevelFactory.Build(
                _generatedRoot,
                _levels[_currentLevelIndex],
                _currentLevelIndex,
                _levels.Length,
                ResetCurrentLevel,
                RequestPreviousLevel,
                RequestNextLevel,
                RequestLevel,
                HandleSandboxAction);
        }

        private void HandleSandboxAction(string action)
        {
            if (_runtime == null)
            {
                return;
            }

            switch (action)
            {
                case "add_mirror":
                    DemoLevelFactory.SpawnSandboxMirror(_runtime, MirrorVariant.Standard);
                    break;
                case "add_splitter":
                    DemoLevelFactory.SpawnSandboxMirror(_runtime, MirrorVariant.BeamSplitter);
                    break;
                case "add_prism":
                    DemoLevelFactory.SpawnSandboxPrism(_runtime);
                    break;
                case "cycle_color":
                    foreach (BeamEmitter emitter in OpticalSceneRegistry.Emitters)
                    {
                        if (emitter != null && emitter.isActiveAndEnabled)
                        {
                            emitter.CycleColorMask();
                            break;
                        }
                    }
                    break;
                case "delete_selected":
                    IInteractableOptical selected = _runtime.Interaction != null ? _runtime.Interaction.SelectedOptical : null;
                    if (selected != null && !(selected is BeamEmitter) && !(selected is PortalEndpointInteractable))
                    {
                        _runtime.Interaction.SelectOptical(null);
                        Destroy(selected.Transform.gameObject);
                    }
                    break;
                case "reset_sandbox":
                    RequestLevel(_currentLevelIndex);
                    break;
            }
        }

        private void HandleLevelHotkeys()
        {
            if (Input.GetKeyDown(KeyCode.P))
            {
                RequestPreviousLevel();
            }

            if (Input.GetKeyDown(KeyCode.N))
            {
                RequestNextLevel();
            }

            if (Input.GetKeyDown(KeyCode.B) && _runtime != null && _runtime.Bloom != null)
            {
                _runtime.Bloom.BloomEnabled = !_runtime.Bloom.BloomEnabled;
            }

            if (Input.GetKeyDown(KeyCode.M) && _runtime != null && _runtime.Audio != null)
            {
                _runtime.Audio.Muted = !_runtime.Audio.Muted;
            }

            for (int i = 0; i < 8; i++)
            {
                if (Input.GetKeyDown(KeyCode.Alpha1 + i))
                {
                    RequestLevel(i);
                }
            }
        }
    }
}
