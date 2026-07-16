using System;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

public class EnvironmentSettingsManager : MonoBehaviour
{
    private const string SelectedStageKey = "SelectedStageScene";

    [Serializable]
    private class StageEnvironment
    {
        [Header("Stage")]
        [SerializeField]
        private string _stageSceneName;

        [Header("Environment")]
        [SerializeField]
        private Material _skyboxMaterial;

        [SerializeField]
        private bool _useSunSource;

        [SerializeField]
        private string _sunObjectName = "Directional Light";

        [SerializeField]
        private Vector3 _sunRotation =
            new Vector3(50f, -30f, 0f);

        [SerializeField]
        private Color _realtimeShadowColor =
            new Color(0.5f, 0.5f, 0.5f, 1f);

        [Header("Environment Lighting")]
        [SerializeField]
        private AmbientMode _ambientSource = AmbientMode.Skybox;

        [SerializeField, Min(0f)]
        private float _ambientIntensity = 1f;

        [SerializeField]
        private Color _ambientSkyColor = Color.gray;

        [SerializeField]
        private Color _ambientEquatorColor = Color.gray;

        [SerializeField]
        private Color _ambientGroundColor = Color.gray;

        [Header("Environment Reflections")]
        [SerializeField]
        private DefaultReflectionMode _reflectionSource =
            DefaultReflectionMode.Skybox;

        [SerializeField]
        private Cubemap _customReflection;

        [SerializeField, Min(16)]
        private int _reflectionResolution = 128;

        [SerializeField, Range(0f, 1f)]
        private float _reflectionIntensity = 1f;

        [SerializeField, Range(1, 5)]
        private int _reflectionBounces = 1;

        [Header("Fog")]
        [SerializeField]
        private bool _fogEnabled;

        [SerializeField]
        private Color _fogColor = Color.gray;

        [SerializeField]
        private FogMode _fogMode = FogMode.ExponentialSquared;

        [SerializeField, Min(0f)]
        private float _fogDensity = 0.01f;

        [SerializeField]
        private float _fogStartDistance;

        [SerializeField]
        private float _fogEndDistance = 300f;

        public bool Matches(string sceneName)
        {
            return string.Equals(
                _stageSceneName,
                sceneName,
                StringComparison.OrdinalIgnoreCase
            );
        }

        public void Apply()
        {
            // Skybox
            RenderSettings.skybox = _skyboxMaterial;

            // Directional Lightを探す
            Light sunLight = FindSun();
            RenderSettings.sun = sunLight;

            // ステージごとの角度へ変更
            if (sunLight != null)
            {
                sunLight.transform.eulerAngles = _sunRotation;
            }

            // リアルタイムシャドウ
            RenderSettings.subtractiveShadowColor =
                _realtimeShadowColor;

            // Environment Lighting
            RenderSettings.ambientMode = _ambientSource;
            RenderSettings.ambientIntensity = _ambientIntensity;
            RenderSettings.ambientSkyColor = _ambientSkyColor;
            RenderSettings.ambientEquatorColor =
                _ambientEquatorColor;
            RenderSettings.ambientGroundColor =
                _ambientGroundColor;

            // Environment Reflections
            RenderSettings.defaultReflectionMode =
                _reflectionSource;
            RenderSettings.customReflection = _customReflection;
            RenderSettings.defaultReflectionResolution =
                _reflectionResolution;
            RenderSettings.reflectionIntensity =
                _reflectionIntensity;
            RenderSettings.reflectionBounces =
                _reflectionBounces;

            // Fog
            RenderSettings.fog = _fogEnabled;
            RenderSettings.fogColor = _fogColor;
            RenderSettings.fogMode = _fogMode;
            RenderSettings.fogDensity = _fogDensity;
            RenderSettings.fogStartDistance =
                _fogStartDistance;
            RenderSettings.fogEndDistance =
                _fogEndDistance;

            // Environmentを更新
            DynamicGI.UpdateEnvironment();
        }

        private Light FindSun()
        {
            if (!_useSunSource)
            {
                return null;
            }

            if (string.IsNullOrWhiteSpace(_sunObjectName))
            {
                Debug.LogWarning(
                    "Sun Object Nameが設定されていません。"
                );

                return null;
            }

            GameObject sunObject =
                GameObject.Find(_sunObjectName);

            if (sunObject == null)
            {
                Debug.LogWarning(
                    $"Directional Lightが見つかりません: " +
                    $"{_sunObjectName}"
                );

                return null;
            }

            Light sunLight =
                sunObject.GetComponent<Light>();

            if (sunLight == null)
            {
                Debug.LogWarning(
                    $"{_sunObjectName}にLightがありません。"
                );

                return null;
            }

            return sunLight;
        }
    }

    [Header("Stage Environment Settings")]
    [SerializeField]
    private StageEnvironment[] _stageEnvironments;

    private static EnvironmentSettingsManager _instance;

    private void Awake()
    {
        // マネージャーが複数存在しないようにする
        if (_instance != null && _instance != this)
        {
            Destroy(gameObject);
            return;
        }

        _instance = this;

        // シーンを移動しても残す
        DontDestroyOnLoad(gameObject);

        // シーン読み込みイベントを登録
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private void Start()
    {
        string currentSceneName =
            SceneManager.GetActiveScene().name;

        // 現在のシーン名で検索
        if (!ApplyEnvironment(currentSceneName))
        {
            // 見つからなければ保存されたステージ名を使用
            ApplySavedStageEnvironment();
        }
    }

    private void OnDestroy()
    {
        if (_instance == this)
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            _instance = null;
        }
    }

    private void OnSceneLoaded(
        Scene scene,
        LoadSceneMode loadMode)
    {
        // 読み込んだシーン名でEnvironmentを検索
        if (!ApplyEnvironment(scene.name))
        {
            // Gameシーンなどの場合は保存名を使用
            ApplySavedStageEnvironment();
        }
    }

    private void ApplySavedStageEnvironment()
    {
        string selectedStageName =
            PlayerPrefs.GetString(
                SelectedStageKey,
                string.Empty
            );

        if (string.IsNullOrEmpty(selectedStageName))
        {
            Debug.LogWarning(
                "選択されたステージ名が保存されていません。"
            );

            return;
        }

        ApplyEnvironment(selectedStageName);
    }

    private bool ApplyEnvironment(
        string stageSceneName)
    {
        if (_stageEnvironments == null)
        {
            Debug.LogWarning(
                "Stage Environmentsが設定されていません。"
            );

            return false;
        }

        foreach (StageEnvironment stageEnvironment
                 in _stageEnvironments)
        {
            if (stageEnvironment == null)
            {
                continue;
            }

            if (!stageEnvironment.Matches(stageSceneName))
            {
                continue;
            }

            stageEnvironment.Apply();

            Debug.Log(
                $"Environment applied: {stageSceneName}"
            );

            return true;
        }

        return false;
    }
}