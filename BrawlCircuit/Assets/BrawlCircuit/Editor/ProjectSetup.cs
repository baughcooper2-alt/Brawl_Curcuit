// One-time project setup, run from the menu or from the command line:
//   Unity.exe -batchmode -projectPath BrawlCircuit -executeMethod BrawlCircuit.EditorTools.ProjectSetup.Run -quit
// Makes the boot scene (GameLoop builds everything at runtime, so the scene is empty) and puts it in the build.
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace BrawlCircuit.EditorTools
{
    public static class ProjectSetup
    {
        const string MainScene = "Assets/BrawlCircuit/Scenes/Main.unity";

        [MenuItem("Brawl Circuit/Set Up Project")]
        public static void Run()
        {
            if (!System.IO.File.Exists(MainScene))
            {
                System.IO.Directory.CreateDirectory("Assets/BrawlCircuit/Scenes");
                var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                EditorSceneManager.SaveScene(scene, MainScene);
            }
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(MainScene, true) };
            PlayerSettings.productName = "Brawl Circuit";
            AssetDatabase.SaveAssets();
            Debug.Log("[BrawlCircuit] Project set up: " + MainScene + " is the boot scene.");
        }
    }
}
