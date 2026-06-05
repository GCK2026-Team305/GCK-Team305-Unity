using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class BikeTestBootstrap
{
    private const string ScenePath = "Assets/Project/Scenes/Game.unity";

    public static void Run()
    {
        EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

        BikeController controller = Object.FindFirstObjectByType<BikeController>();
        if (controller == null)
        {
            Debug.LogError("[BikeTest] BikeController not found.");
            EditorApplication.Exit(1);
            return;
        }

        controller.useDebugInput = true;
        controller.debugInput = new Vector2(1f, 1f);

        GameObject probeObject = new GameObject("BikeTestProbe");
        BikeTestProbe probe = probeObject.AddComponent<BikeTestProbe>();
        probe.controller = controller;
        probe.duration = 5f;
        probe.sampleInterval = 0.5f;

        EditorApplication.isPlaying = true;
    }
}
