#if UNITY_EDITOR
using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

public static class GraphicsValidation
{
    const string BackupPath = "Logs/graphics-preferences-backup.json";
    [Serializable] sealed class Backup
    {
        public bool HasStage, HasQuality, HasProgress;
        public string Stage, ProgressKey;
        public int Quality, Progress;
    }

    static string Argument(string name, string fallback)
    {
        var args = Environment.GetCommandLineArgs();
        int index = Array.IndexOf(args, name);
        return index >= 0 && index + 1 < args.Length ? args[index + 1] : fallback;
    }

    public static void Run()
    {
        if (File.Exists(BackupPath)) throw new InvalidOperationException("Restore graphics test preferences before running again.");
        ValidateTextureImports();
        string stage = Argument("-graphicsStage", "Stage_1");
        string key = "StageProgress.State." + StageProgressStorage.NormalizeStageId(stage);
        Directory.CreateDirectory("Logs/Graphics");
        File.WriteAllText(BackupPath, JsonUtility.ToJson(new Backup {
            HasStage = PlayerPrefs.HasKey(StageSelect.SelectedStageKey), Stage = PlayerPrefs.GetString(StageSelect.SelectedStageKey),
            HasQuality = PlayerPrefs.HasKey(GraphicsQualitySettings.PreferenceKey), Quality = PlayerPrefs.GetInt(GraphicsQualitySettings.PreferenceKey),
            HasProgress = PlayerPrefs.HasKey(key), Progress = PlayerPrefs.GetInt(key), ProgressKey = key
        }));
        StageProgressStorage.MarkUnlocked(stage);
        EditorSceneManager.OpenScene("Assets/Project/Scenes/StageSelectScene.unity");
        EditorApplication.EnterPlaymode();
    }

    static void ValidateTextureImports()
    {
        var normal = (TextureImporter)AssetImporter.GetAtPath("Assets/Project/Textures/rock_wall1_tx/rock_wall1_normal_tx.png");
        if (normal.textureType != TextureImporterType.NormalMap)
            throw new InvalidOperationException("Rock normal map is being sampled as color.");
        foreach (string path in Directory.GetFiles("Assets/Project/Textures/bike_tx", "*.png"))
        {
            if (!path.Contains("Metallic") && !path.Contains("Roughness")) continue;
            var importer = (TextureImporter)AssetImporter.GetAtPath(path.Replace('\\', '/'));
            if (importer.sRGBTexture) throw new InvalidOperationException("Material data map must be linear: " + path);
        }
        Debug.Log("GRAPHICS_IMPORTS PASS: rock normals and bike metallic/roughness sampling.");
    }

    public static void Restore()
    {
        if (!File.Exists(BackupPath)) return;
        var backup = JsonUtility.FromJson<Backup>(File.ReadAllText(BackupPath));
        if (backup.HasStage) PlayerPrefs.SetString(StageSelect.SelectedStageKey, backup.Stage); else PlayerPrefs.DeleteKey(StageSelect.SelectedStageKey);
        if (backup.HasQuality) PlayerPrefs.SetInt(GraphicsQualitySettings.PreferenceKey, backup.Quality); else PlayerPrefs.DeleteKey(GraphicsQualitySettings.PreferenceKey);
        if (backup.HasProgress) PlayerPrefs.SetInt(backup.ProgressKey, backup.Progress); else PlayerPrefs.DeleteKey(backup.ProgressKey);
        PlayerPrefs.Save();
        File.Delete(BackupPath);
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Initialize()
    {
        if (Array.IndexOf(Environment.GetCommandLineArgs(), "-graphicsCapture") < 0) return;
        var root = new GameObject("GraphicsValidation");
        UnityEngine.Object.DontDestroyOnLoad(root);
        root.AddComponent<Runner>();
    }

    sealed class Runner : MonoBehaviour
    {
        Camera _camera;
        RenderTexture _target;
        bool _failed;

        void Awake() => Application.logMessageReceived += CheckLog;

        void CheckLog(string message, string stackTrace, LogType type)
        {
            if (_failed || (type != LogType.Error && type != LogType.Exception && type != LogType.Assert)) return;
            _failed = true;
            Restore();
            EditorApplication.Exit(1);
        }
        IEnumerator Start()
        {
            Application.SetStackTraceLogType(LogType.Log, StackTraceLogType.None);
            var checks = Checks();
            while (true)
            {
                object next;
                try
                {
                    if (!checks.MoveNext()) yield break;
                    next = checks.Current;
                }
                catch (Exception exception)
                {
                    Debug.LogException(exception);
                    Restore();
                    EditorApplication.Exit(1);
                    yield break;
                }
                yield return next;
            }
        }

        IEnumerator Checks()
        {
            yield return null;
            var quality = GraphicsQualitySettings.Instance;
            quality.SetQuality(2);
            string stage = Argument("-graphicsStage", "Stage_1");
            FindFirstObjectByType<StageSelect>().SelectStage(stage);
            float deadline = Time.realtimeSinceStartup + 90;
            while ((!GameStartManager.IsGameStarted || !SceneManager.GetSceneByName(stage).isLoaded) && Time.realtimeSinceStartup < deadline)
                yield return null;
            if (!GameStartManager.IsGameStarted || !SceneManager.GetSceneByName(stage).isLoaded)
                throw new InvalidOperationException("Stage selection did not reach gameplay.");
            Time.timeScale = 0;
            _camera = FindFirstObjectByType<GameStartManager>().gameCamera;
            _target = new RenderTexture(1280, 720, 24, RenderTextureFormat.ARGB32);
            _target.Create();
            _camera.enabled = false;
            Debug.Log($"GRAPHICS_SCENE {stage} camera={_camera.name} position={_camera.transform.position} sun={RenderSettings.sun?.name} ambient={RenderSettings.ambientIntensity} reflection={RenderSettings.reflectionIntensity} fog={RenderSettings.fog} lightmaps={LightmapSettings.lightmaps.Length} probes={LightmapSettings.lightProbes?.count}");
            foreach (var light in FindObjectsByType<Light>(FindObjectsSortMode.None))
                Debug.Log($"GRAPHICS_LIGHT {light.name} type={light.type} mode={light.lightmapBakeType} intensity={light.intensity} rotation={light.transform.eulerAngles} shadows={light.shadows} renderingLayers={light.renderingLayerMask}");
            foreach (var data in FindObjectsByType<UniversalAdditionalCameraData>(FindObjectsSortMode.None))
                Debug.Log($"GRAPHICS_CAMERA {data.name} type={data.renderType} aa={data.antialiasing} post={data.renderPostProcessing}");
            string label = Argument("-graphicsCapture", "preview");
            Audit(stage, label);
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "-explosionCapture") >= 0)
            {
                yield return CaptureExplosion(label, stage);
                Restore();
                Debug.Log("EXPLOSION_CAPTURE PASS");
                EditorApplication.Exit(0);
                yield break;
            }
            foreach (int preset in new[] { 2, 1, 0, 2 })
            {
                quality.SetQuality(preset);
                var pipeline = (UniversalRenderPipelineAsset)QualitySettings.renderPipeline;
                if (label == "baseline" && preset == 2) pipeline.renderScale = 1f;
                for (int i = 0; i < 24; i++)
                {
                    RenderPipeline.SubmitRenderRequest(_camera, new UniversalRenderPipeline.SingleCameraRequest { destination = _target });
                    yield return null;
                }
                Debug.Log($"GRAPHICS_PRESET {preset} scale={pipeline.renderScale} msaa={pipeline.msaaSampleCount} shadowDistance={pipeline.shadowDistance} cascades={pipeline.shadowCascadeCount} map={pipeline.mainLightShadowmapResolution} grading={pipeline.colorGradingMode}");
                if (label != "baseline")
                {
                    if (RenderSettings.sun == null || (RenderSettings.sun.renderingLayerMask & 1) == 0)
                        throw new InvalidOperationException("Stage sun does not illuminate the default rendering layer.");
                    var headlight = FindObjectsByType<Light>(FindObjectsSortMode.None)
                        .FirstOrDefault(light => light.name == EnvironmentSettingsManager.VehicleHeadlightName);
                    if (headlight == null || headlight.enabled != (stage != "Stage_1") || headlight.type != LightType.Spot)
                        throw new InvalidOperationException("Vehicle headlight does not follow the stage environment.");
                    if (RenderSettings.defaultReflectionMode != DefaultReflectionMode.Custom || RenderSettings.customReflectionTexture == null)
                        throw new InvalidOperationException("Fresh sky reflection was not applied.");
                    if (!RenderSettings.fog || RenderSettings.ambientIntensity <= 0 || RenderSettings.reflectionIntensity <= 0)
                        throw new InvalidOperationException("Stage environment settings were lost during loading.");
                    var data = _camera.GetUniversalAdditionalCameraData();
                    var expectedAa = preset == 0 ? AntialiasingMode.FastApproximateAntialiasing
                        : preset == 1 ? AntialiasingMode.SubpixelMorphologicalAntiAliasing : AntialiasingMode.TemporalAntiAliasing;
                    if (data.antialiasing != expectedAa || pipeline.msaaSampleCount != 1 || !data.renderPostProcessing)
                        throw new InvalidOperationException("Preset AA or retained tone mapping failed.");
                    foreach (var volume in FindObjectsByType<Volume>(FindObjectsSortMode.None))
                    {
                        if (volume.sharedProfile == null || !volume.sharedProfile.TryGet<Bloom>(out var source)) continue;
                        if (volume.profile == volume.sharedProfile || !volume.profile.TryGet<Bloom>(out var runtimeBloom)
                            || runtimeBloom.intensity.value != (preset == 0 ? 0 : source.intensity.value))
                            throw new InvalidOperationException("Bloom quality changed the shared profile or did not apply.");
                    }
                }
                Capture($"Logs/Graphics/{label}-{stage}-{preset}.png");
            }
            if (label != "baseline" && stage == "Stage_1")
            {
                Time.timeScale = 1;
                Time.captureDeltaTime = 1f / 30;
                var bike = FindFirstObjectByType<GameStartManager>().bikeController;
                Vector3 start = bike.transform.position;
                for (int frame = 0; frame < 180; frame++)
                {
                    yield return null;
                    RenderPipeline.SubmitRenderRequest(_camera, new UniversalRenderPipeline.SingleCameraRequest { destination = _target });
                    if (frame % 6 == 0) Capture($"Logs/Graphics/motion-{frame:000}.png");
                }
                Time.captureDeltaTime = 0;
                float distance = Vector3.Distance(start, bike.transform.position);
                if (distance < 10 || bike.CurrentSpeedMps < 1) throw new InvalidOperationException("Motion capture did not move the bike.");
                Debug.Log($"GRAPHICS_MOTION PASS distance={distance:F1}m speed={bike.CurrentSpeedMps:F1}m/s; 180 simulation frames, not a performance benchmark.");
            }
            _camera.targetTexture = null;
            _target.Release();
            Destroy(_target);
            _target = null;
            if (label != "baseline")
            {
                yield return SceneManager.LoadSceneAsync("TitleScene");
                yield return null;
                yield return null;
                if (RenderSettings.fog || GameObject.Find("Stage Sky Reflection") != null)
                    throw new InvalidOperationException("Stage environment leaked into the title.");
                foreach (var profile in Resources.FindObjectsOfTypeAll<VolumeProfile>())
                    if (profile.name == "GameProfile (User Settings)") throw new InvalidOperationException("Game volume runtime profile leaked after scene unload.");
                Debug.Log("GRAPHICS_CLEANUP PASS: title environment restored, stage reflection and runtime game profiles released.");
            }
            Restore();
            Debug.Log("GRAPHICS_CAPTURE PASS: stage selection, gameplay, preset switching and rendered frames.");
            EditorApplication.Exit(0);
        }

        IEnumerator CaptureExplosion(string label, string stage)
        {
            Directory.CreateDirectory("Logs/Explosion");
            for (int i = 0; i < 24; i++)
            {
                RenderPipeline.SubmitRenderRequest(_camera, new UniversalRenderPipeline.SingleCameraRequest { destination = _target });
                yield return null;
            }
            Capture($"Logs/Explosion/{label}-{stage}-before.png");
            var bike = FindFirstObjectByType<GameStartManager>().bikeController;
            UnityEngine.Random.InitState(305);
            Time.timeScale = 1;
            Time.captureDeltaTime = 1f / 30;
            _camera.enabled = true;
            if (Camera.main != _camera) throw new InvalidOperationException("Death capture must use the active MainCamera.");
            if (!bike.GetComponent<PlayerDeathPresentationController>().TryPlay(default, "GameOver", bike.transform.position))
                throw new InvalidOperationException("Death presentation did not start.");
            _camera.enabled = false;
            for (int frame = 0; frame < 116; frame++)
            {
                yield return null;
                RenderPipeline.SubmitRenderRequest(_camera, new UniversalRenderPipeline.SingleCameraRequest { destination = _target });
                if (frame % 3 == 0) Capture($"Logs/Explosion/{label}-{stage}-{frame:000}.png");
                if (frame == 6 || frame == 30 || frame == 90)
                {
                    foreach (var ps in FindObjectsByType<ParticleSystem>(FindObjectsSortMode.None).Where(p => p.transform.root.name.Contains("Explosion")))
                    {
                        var bounds = ps.GetComponent<Renderer>().bounds;
                        Debug.Log($"EXPLOSION_FRAME {frame} {ps.name} particles={ps.particleCount} bounds={bounds}");
                        if (!label.Contains("before") && (ps.particleCount > 80 || bounds.extents.magnitude > 45 || bounds.center.y > 20))
                            throw new InvalidOperationException("Explosion exceeded its particle or world-space bounds: " + ps.name);
                    }
                }
            }
            _camera.targetTexture = null;
            _target.Release();
            Destroy(_target);
            _target = null;
            float deadline = Time.realtimeSinceStartup + 45;
            while (SceneManager.GetActiveScene().name != "GameOver" && Time.realtimeSinceStartup < deadline)
                yield return null;
            if (SceneManager.GetActiveScene().name != "GameOver")
                throw new InvalidOperationException("Death presentation did not reach GameOverScene.");
            yield return null;
            if (FindObjectsByType<Transform>(FindObjectsSortMode.None).Any(t => t.name.Contains("Explosion")))
                throw new InvalidOperationException("Explosion objects survived scene unload.");
            Time.captureDeltaTime = 0;
            Debug.Log("EXPLOSION_LIFECYCLE PASS: actual death sequence reached game over and effect objects were released.");
        }

        void Capture(string path)
        {
            var previous = RenderTexture.active;
            var texture = new Texture2D(_target.width, _target.height, TextureFormat.RGB24, false);
            try
            {
                RenderTexture.active = _target;
                texture.ReadPixels(new Rect(0, 0, _target.width, _target.height), 0, 0);
                texture.Apply();
                File.WriteAllBytes(path, texture.EncodeToPNG());
            }
            finally
            {
                RenderTexture.active = previous;
                Destroy(texture);
            }
        }

        static void Audit(string stage, string label)
        {
            var report = new StringBuilder();
            var renderers = FindObjectsByType<Renderer>(FindObjectsSortMode.None);
            foreach (var group in renderers.SelectMany(r => r.sharedMaterials.Where(m => m != null).Select(m => (r, m))).GroupBy(pair => pair.m))
            {
                var m = group.Key;
                var r = group.First().r;
                report.AppendLine($"MATERIAL {AssetDatabase.GetAssetPath(m)} name={m.name} shader={m.shader.name} count={group.Count()} example={r.name} enabled={r.enabled} parent={r.transform.parent?.name} probe={r.lightProbeUsage} shadows={r.shadowCastingMode}/{r.receiveShadows} bounds={r.bounds}");
                foreach (string p in new[] { "_BaseColor", "_BASE_COLOR", "_Color" }) if (m.HasProperty(p)) report.AppendLine($"  {p}={m.GetColor(p)}");
                foreach (string p in new[] { "_Metallic", "_Smoothness", "_BumpScale", "_SPECULAR_ROUGHNESS" }) if (m.HasProperty(p)) report.AppendLine($"  {p}={m.GetFloat(p)}");
                foreach (string p in m.GetTexturePropertyNames())
                    if (m.GetTexture(p) != null) report.AppendLine($"  {p}={AssetDatabase.GetAssetPath(m.GetTexture(p))} scale={m.GetTextureScale(p)}");
            }
            var positions = new[] { new Vector3(0, 1, 0), new Vector3(0, 1, 100), new Vector3(0, 1, 300) };
            foreach (var pos in positions)
            {
                LightProbes.GetInterpolatedProbe(pos, null, out var sh);
                var colors = new Color[6];
                sh.Evaluate(new[] { Vector3.up, Vector3.down, Vector3.left, Vector3.right, Vector3.forward, Vector3.back }, colors);
                report.AppendLine($"PROBE {pos}: {string.Join(", ", colors.Select(c => c.ToString()))}");
            }
            report.AppendLine($"AMBIENT {RenderSettings.ambientMode} sky={RenderSettings.ambientSkyColor} equator={RenderSettings.ambientEquatorColor} ground={RenderSettings.ambientGroundColor}");
            File.WriteAllText($"Logs/Graphics/{label}-{stage}-materials.txt", report.ToString());
        }

        void OnDestroy()
        {
            Application.logMessageReceived -= CheckLog;
            if (_camera != null) _camera.targetTexture = null;
            if (_target != null) { _target.Release(); Destroy(_target); }
            Time.timeScale = 1;
            Time.captureDeltaTime = 0;
        }
    }
}
#endif
