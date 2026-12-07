using UnityEngine;
using UnityEngine.SceneManagement;

namespace LightMaze.Bootstrap
{
    public static class RuntimeDemoAutoInstaller
    {
        private static bool _installed;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetState()
        {
            _installed = false;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void EnsureDemoExists()
        {
            if (_installed)
            {
                return;
            }

            if (Object.FindAnyObjectByType<LightMazeBootstrap>() != null)
            {
                _installed = true;
                return;
            }

            Scene activeScene = SceneManager.GetActiveScene();
            if (activeScene.IsValid() && activeScene.rootCount > 0)
            {
                return;
            }

            _installed = true;
            GameObject bootstrapObject = new GameObject("[LightMaze] Bootstrap");
            bootstrapObject.AddComponent<LightMazeBootstrap>();
        }
    }
}

