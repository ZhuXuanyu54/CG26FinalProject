using System.Collections.Generic;
using System.IO;
using LightMaze.Bootstrap;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace LightMaze.Editor
{
    public static class LightMazeDemoSceneMenu
    {
        private const string SceneDirectory = "Assets/LightMaze/Scenes";
        private const string ScenePath = SceneDirectory + "/LightMazeDemo.unity";

        [MenuItem("Tools/Light Maze/Create Demo Scene And Add To Build")]
        public static void CreateDemoScene()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                return;
            }

            if (File.Exists(ScenePath) &&
                !EditorUtility.DisplayDialog(
                    "Replace Light Maze demo scene?",
                    $"{ScenePath} already exists. Replace it with a new demo scene?",
                    "Replace",
                    "Cancel"))
            {
                return;
            }

            Directory.CreateDirectory(SceneDirectory);
            AssetDatabase.Refresh();
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            GameObject bootstrapObject = new GameObject("[LightMaze] Bootstrap");
            bootstrapObject.AddComponent<LightMazeBootstrap>();

            if (!EditorSceneManager.SaveScene(scene, ScenePath))
            {
                Debug.LogError($"Failed to save Light Maze demo scene at {ScenePath}");
                return;
            }

            AddSceneToBuildSettings(ScenePath);
            AssetDatabase.Refresh();
            Selection.activeGameObject = bootstrapObject;
            Debug.Log($"Light Maze demo scene created at {ScenePath}");
        }

        public static void OpenDemoSceneAndEnterPlayMode()
        {
            Directory.CreateDirectory(SceneDirectory);
            if (File.Exists(ScenePath))
            {
                EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            }

            if (Object.FindAnyObjectByType<LightMazeBootstrap>() == null)
            {
                Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                GameObject bootstrapObject = new GameObject("[LightMaze] Bootstrap");
                bootstrapObject.AddComponent<LightMazeBootstrap>();
                EditorSceneManager.SaveScene(scene, ScenePath);
            }

            AddSceneToBuildSettings(ScenePath);

            EditorApplication.delayCall += () =>
            {
                System.Type gameViewType = System.Type.GetType("UnityEditor.GameView,UnityEditor");
                if (gameViewType != null)
                {
                    EditorWindow gameWindow = EditorWindow.GetWindow(gameViewType);
                    gameWindow.Focus();
                }

                EditorApplication.isPlaying = true;
            };
        }

        private static void AddSceneToBuildSettings(string scenePath)
        {
            List<EditorBuildSettingsScene> scenes =
                new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);

            for (int index = 0; index < scenes.Count; index++)
            {
                if (scenes[index].path == scenePath)
                {
                    scenes[index] = new EditorBuildSettingsScene(scenePath, true);
                    EditorBuildSettings.scenes = scenes.ToArray();
                    return;
                }
            }

            scenes.Add(new EditorBuildSettingsScene(scenePath, true));
            EditorBuildSettings.scenes = scenes.ToArray();
        }
    }
}

