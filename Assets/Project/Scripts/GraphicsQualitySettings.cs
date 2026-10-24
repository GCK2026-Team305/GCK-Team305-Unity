using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

public sealed class GraphicsQualitySettings : MonoBehaviour
{
    public const string PreferenceKey = "Graphics.Quality";
    public const int DefaultQuality = 2;
    public static GraphicsQualitySettings Instance { get; private set; }
    public int Quality { get; private set; } = DefaultQuality;

    struct CameraDefaults
    {
        public bool PostProcessing;
        public AntialiasingMode Antialiasing;
        public TemporalAA.Settings Taa;
    }

    sealed class VolumeDefaults
    {
        public VolumeProfile Previous;
        public VolumeProfile Runtime;
        public Bloom Bloom;
        public float BloomIntensity;
    }

    readonly Dictionary<UniversalAdditionalCameraData, CameraDefaults> _cameras = new();
    readonly List<UniversalAdditionalCameraData> _removedCameras = new();
    readonly Dictionary<Volume, VolumeDefaults> _volumes = new();
    readonly List<Volume> _removedVolumes = new();
    UniversalRenderPipelineAsset _source;
    UniversalRenderPipelineAsset _runtime;
    RenderPipelineAsset _previousOverride;
    float _originalLodBias;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() => Instance = null;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Initialize()
    {
        if (Instance == null) new GameObject("GraphicsQualitySettings").AddComponent<GraphicsQualitySettings>();
    }

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        DontDestroyOnLoad(gameObject);
        _previousOverride = QualitySettings.renderPipeline;
        _source = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
        _originalLodBias = QualitySettings.lodBias;
        if (_source == null)
        {
            Debug.LogError("Graphics quality requires a Universal Render Pipeline asset.", this);
            enabled = false;
            return;
        }
        _runtime = Instantiate(_source);
        _runtime.name = _source.name + " (User Settings)";
        _runtime.hideFlags = HideFlags.DontSave;
        QualitySettings.renderPipeline = _runtime;
        Apply(NormalizeQuality(PlayerPrefs.GetInt(PreferenceKey, DefaultQuality)));
        SceneManager.sceneLoaded += SceneLoaded;
        SceneManager.sceneUnloaded += SceneUnloaded;
        RenderPipelineManager.beginCameraRendering += BeginCameraRendering;
    }

    public static int NormalizeQuality(int quality) => quality >= 0 && quality <= 2 ? quality : DefaultQuality;

    public void SetQuality(int quality)
    {
        if (_runtime == null) return;
        Apply(NormalizeQuality(quality));
        PlayerPrefs.SetInt(PreferenceKey, Quality);
        PlayerPrefs.Save();
    }

    void Apply(int quality)
    {
        Quality = quality;
        _runtime.renderScale = quality == 0 ? Mathf.Min(_source.renderScale, 0.8f)
            : quality == 1 ? Mathf.Min(_source.renderScale, 1f) : _source.renderScale;
        _runtime.msaaSampleCount = 1;
        _runtime.shadowDistance = _source.shadowDistance * (quality == 0 ? 0.3f : quality == 1 ? 0.6f : 1f);
        _runtime.mainLightShadowmapResolution = Mathf.Max(256, _source.mainLightShadowmapResolution / (quality == 0 ? 4 : quality == 1 ? 2 : 1));
        _runtime.additionalLightsShadowmapResolution = Mathf.Max(256, _source.additionalLightsShadowmapResolution / (quality == 0 ? 4 : quality == 1 ? 2 : 1));
        _runtime.shadowCascadeCount = quality == 2 ? _source.shadowCascadeCount : Mathf.Min(2, _source.shadowCascadeCount);
        QualitySettings.lodBias = _originalLodBias * (quality == 0 ? 0.5f : quality == 1 ? 0.75f : 1f);
        RefreshCameras();
        RefreshVolumes();
    }

    void SceneLoaded(Scene scene, LoadSceneMode mode)
    {
        RefreshCameras();
        RefreshVolumes();
    }

    void SceneUnloaded(Scene scene)
    {
        _removedCameras.Clear();
        foreach (var pair in _cameras)
            if (pair.Key == null) _removedCameras.Add(pair.Key);
        foreach (var camera in _removedCameras) _cameras.Remove(camera);
        _removedCameras.Clear();
        _removedVolumes.Clear();
        foreach (var pair in _volumes)
            if (pair.Key == null) _removedVolumes.Add(pair.Key);
        foreach (var volume in _removedVolumes)
        {
            DestroyProfile(_volumes[volume].Runtime);
            _volumes.Remove(volume);
        }
        _removedVolumes.Clear();
    }

    void RefreshVolumes()
    {
        foreach (var volume in FindObjectsByType<Volume>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (!_volumes.TryGetValue(volume, out var original))
            {
                var previous = volume.HasInstantiatedProfile() ? volume.profile : null;
                var source = previous != null ? previous : volume.sharedProfile;
                if (source == null || !source.TryGet<Bloom>(out _)) continue;
                var runtime = ScriptableObject.CreateInstance<VolumeProfile>();
                runtime.name = source.name + " (User Settings)";
                runtime.hideFlags = HideFlags.DontSave;
                foreach (var component in source.components) runtime.components.Add(Instantiate(component));
                runtime.TryGet<Bloom>(out var bloom);
                original = new VolumeDefaults { Previous = previous, Runtime = runtime, Bloom = bloom, BloomIntensity = bloom.intensity.value };
                _volumes.Add(volume, original);
                volume.profile = runtime;
            }
            original.Bloom.intensity.value = Quality == 0 ? 0f : original.BloomIntensity;
            original.Bloom.highQualityFiltering.Override(Quality == 2);
        }
    }

    static void DestroyProfile(VolumeProfile profile)
    {
        if (profile == null) return;
        foreach (var component in profile.components) Destroy(component);
        Destroy(profile);
    }

    void RefreshCameras()
    {
        foreach (var camera in FindObjectsByType<UniversalAdditionalCameraData>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            ApplyCamera(camera);
    }

    void BeginCameraRendering(ScriptableRenderContext context, Camera camera)
    {
        if (camera.cameraType == CameraType.Game && camera.TryGetComponent(out UniversalAdditionalCameraData data))
            ApplyCamera(data);
    }

    void ApplyCamera(UniversalAdditionalCameraData camera)
    {
        if (!_cameras.TryGetValue(camera, out var original))
        {
            original = new CameraDefaults { PostProcessing = camera.renderPostProcessing, Antialiasing = camera.antialiasing, Taa = camera.taaSettings };
            _cameras.Add(camera, original);
        }
        camera.renderPostProcessing = original.PostProcessing;
        if (!original.PostProcessing) { camera.antialiasing = AntialiasingMode.None; return; }
        bool canUseTaa = camera.renderType == CameraRenderType.Base && camera.cameraStack.Count == 0
            && !camera.GetComponent<Camera>().allowDynamicResolution && camera.scriptableRenderer is UniversalRenderer;
        camera.antialiasing = Quality == 0 ? AntialiasingMode.FastApproximateAntialiasing
            : Quality == 2 && canUseTaa ? AntialiasingMode.TemporalAntiAliasing : AntialiasingMode.SubpixelMorphologicalAntiAliasing;
        if (camera.antialiasing == AntialiasingMode.TemporalAntiAliasing)
        {
            camera.taaSettings.quality = TemporalAAQuality.High;
            camera.taaSettings.baseBlendFactor = 0.8f;
            camera.taaSettings.mipBias = -0.25f;
        }
    }

    void OnDestroy()
    {
        if (Instance != this) return;
        SceneManager.sceneLoaded -= SceneLoaded;
        SceneManager.sceneUnloaded -= SceneUnloaded;
        RenderPipelineManager.beginCameraRendering -= BeginCameraRendering;
        foreach (var pair in _cameras)
        {
            if (pair.Key == null) continue;
            pair.Key.renderPostProcessing = pair.Value.PostProcessing;
            pair.Key.antialiasing = pair.Value.Antialiasing;
            pair.Key.taaSettings = pair.Value.Taa;
        }
        foreach (var pair in _volumes)
        {
            if (pair.Key != null && pair.Key.HasInstantiatedProfile() && pair.Key.profile == pair.Value.Runtime)
                pair.Key.profile = pair.Value.Previous;
            DestroyProfile(pair.Value.Runtime);
        }
        if (_runtime != null)
        {
            if (QualitySettings.renderPipeline == _runtime) QualitySettings.renderPipeline = _previousOverride;
            QualitySettings.lodBias = _originalLodBias;
            Destroy(_runtime);
        }
        Instance = null;
    }
}
