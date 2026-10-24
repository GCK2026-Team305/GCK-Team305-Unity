using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;

public static class GraphicsSceneBuilder
{
    [MenuItem("Tools/Team305/Configure Bike Headlight")]
    public static void ConfigureHeadlight()
    {
        var scene = EditorSceneManager.OpenScene("Assets/Project/Scenes/Game.unity");
        var bike = Object.FindFirstObjectByType<BikeController>();
        if (bike == null) throw new System.InvalidOperationException("Game scene has no bike.");
        var existing = bike.transform.Find(EnvironmentSettingsManager.VehicleHeadlightName);
        var light = existing != null ? existing.GetComponent<Light>() :
            new GameObject(EnvironmentSettingsManager.VehicleHeadlightName, typeof(Light)).GetComponent<Light>();
        light.transform.SetParent(bike.transform, false);
        light.transform.localPosition = new Vector3(0, 0.82f, 1.15f);
        light.transform.localRotation = Quaternion.Euler(5, 0, 0);
        light.type = LightType.Spot;
        light.color = new Color(1f, 0.91f, 0.77f);
        light.intensity = 12f;
        light.range = 45f;
        light.spotAngle = 58f;
        light.innerSpotAngle = 30f;
        light.shadows = LightShadows.Soft;
        light.shadowNearPlane = 0.1f;
        light.renderingLayerMask = 1;
        light.GetUniversalAdditionalLightData().renderingLayers = 1;
        light.enabled = false;
        EditorSceneManager.MarkSceneDirty(scene);
        if (!EditorSceneManager.SaveScene(scene)) throw new System.InvalidOperationException("Headlight scene could not be saved.");
        Debug.Log("GRAPHICS_HEADLIGHT_BUILD PASS");
    }
}
