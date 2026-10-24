#if UNITY_EDITOR
using System;
using System.Collections;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public static class SettingsValidation
{
    [MenuItem("Tools/Team305/Validate Settings")]
    public static void Run()
    {
        const float defaultVolume = 0.8f;
        foreach (float value in new[] { 0f, 0.35f, 1f })
        {
            if (SoundManager.NormalizeVolume(value, defaultVolume) != value)
                throw new InvalidOperationException($"Valid volume {value} was changed.");
        }

        foreach (float value in new[] { -1f, 2f, float.NaN, float.PositiveInfinity, float.NegativeInfinity })
        {
            if (SoundManager.NormalizeVolume(value, defaultVolume) != defaultVolume)
                throw new InvalidOperationException($"Invalid volume {value} did not use the default.");
        }

        Debug.Log("SETTINGS_VALIDATION PASS: volume boundaries and corrupt values.");
        Check(GraphicsQualitySettings.NormalizeQuality(-1) == 2 && GraphicsQualitySettings.NormalizeQuality(99) == 2,
            "Corrupt quality must use HIGH.");
        var prefab = Resources.Load<SettingsMenuView>(SettingsMenuView.ResourcePath);
        Check(prefab != null, "Settings prefab missing.");
        var sliders = prefab.GetComponentsInChildren<Slider>(true);
        Check(sliders.Length == 3, "Three settings sliders required.");
        foreach (var slider in sliders)
            Check(slider.wholeNumbers && slider.navigation.mode == Navigation.Mode.Explicit,
                "Settings sliders require discrete steps and explicit navigation.");
        var font = JapaneseHudFont.GetOrCreate();
        Check(font != null, "Japanese settings font unavailable.");
        foreach (var label in prefab.GetComponentsInChildren<Text>(true))
            foreach (char character in label.text + "ミュート")
                Check(char.IsWhiteSpace(character) || font.HasCharacter(character),
                    "Japanese settings font is missing glyph: " + character);
    }

    const string BackupPath = "Logs/settings-preferences-backup.json";
    [Serializable] public class Preferences
    {
        public bool HasBgm, HasSe, HasQuality;
        public float Bgm, Se;
        public int Quality;
    }

    public static void RunRuntime()
    {
        Application.SetStackTraceLogType(LogType.Log, StackTraceLogType.None);
        Run();
        if (File.Exists(BackupPath)) throw new InvalidOperationException("Restore the previous settings test backup before running again.");
        var backup = new Preferences { HasBgm = PlayerPrefs.HasKey("Audio.BgmVolume"), HasSe = PlayerPrefs.HasKey("Audio.SeVolume"),
            HasQuality = PlayerPrefs.HasKey(GraphicsQualitySettings.PreferenceKey), Bgm = PlayerPrefs.GetFloat("Audio.BgmVolume"),
            Se = PlayerPrefs.GetFloat("Audio.SeVolume"), Quality = PlayerPrefs.GetInt(GraphicsQualitySettings.PreferenceKey) };
        File.WriteAllText(BackupPath, JsonUtility.ToJson(backup));
        PlayerPrefs.DeleteKey("Audio.BgmVolume");
        PlayerPrefs.DeleteKey("Audio.SeVolume");
        PlayerPrefs.DeleteKey(GraphicsQualitySettings.PreferenceKey);
        PlayerPrefs.Save();
        EnterPlay();
    }

    public static void RunRestart()
    {
        if (!File.Exists(BackupPath)) throw new InvalidOperationException("Settings test preference backup missing.");
        EnterPlay();
    }

    static void EnterPlay()
    {
        EditorSceneManager.OpenScene("Assets/Project/Scenes/TitleScene.unity", OpenSceneMode.Single);
        EditorApplication.EnterPlaymode();
    }

    public static void RestorePreferences()
    {
        if (!File.Exists(BackupPath)) return;
        var backup = JsonUtility.FromJson<Preferences>(File.ReadAllText(BackupPath));
        if (backup.HasBgm) PlayerPrefs.SetFloat("Audio.BgmVolume", backup.Bgm); else PlayerPrefs.DeleteKey("Audio.BgmVolume");
        if (backup.HasSe) PlayerPrefs.SetFloat("Audio.SeVolume", backup.Se); else PlayerPrefs.DeleteKey("Audio.SeVolume");
        if (backup.HasQuality) PlayerPrefs.SetInt(GraphicsQualitySettings.PreferenceKey, backup.Quality);
        else PlayerPrefs.DeleteKey(GraphicsQualitySettings.PreferenceKey);
        PlayerPrefs.Save();
        File.Delete(BackupPath);
        Debug.Log("SETTINGS_PREFERENCES_RESTORED");
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void StartSmoke()
    {
        if (Array.IndexOf(Environment.GetCommandLineArgs(), "-settingsRuntimeSmoke") < 0) return;
        var root = new GameObject("SettingsRuntimeSmoke");
        UnityEngine.Object.DontDestroyOnLoad(root);
        root.AddComponent<Runner>();
    }

    static void Check(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }

    sealed class Runner : MonoBehaviour
    {
        Gamepad _pad;
        Keyboard _keyboard;
        InputSettings _originalInputSettings;

        IEnumerator Start()
        {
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
                    RestorePreferences();
                    EditorApplication.Exit(1);
                    yield break;
                }
                yield return next;
            }
        }

        IEnumerator Checks()
        {
            yield return null;
            yield return null;
            var sound = SoundManager.Instance;
            var graphics = GraphicsQualitySettings.Instance;
            Check(sound != null && graphics != null, "Settings services missing.");
            GameplayTuningProvider.TryGet(out var tuning);
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "-settingsRestart") >= 0)
            {
                Check(graphics.Quality == 1 && Mathf.Approximately(sound.BgmVolume, 0.35f) && Mathf.Approximately(sound.SeVolume, 0.65f),
                    "Settings were not restored across a process restart.");
                CheckMixer(tuning, sound);
                RestorePreferences();
                Debug.Log("SETTINGS_RESTART PASS: persisted quality, BGM, SE and mixer restored in a new Unity process.");
                EditorApplication.Exit(0);
                yield break;
            }
            Check(graphics.Quality == 2 && sound.BgmVolume == tuning.Sound.DefaultBgmVolume && sound.SeVolume == tuning.Sound.DefaultSeVolume,
                "First launch defaults differ from tuning.");
            CheckMixer(tuning, sound);
            _originalInputSettings = InputSystem.settings;
            InputSystem.settings = Instantiate(_originalInputSettings);
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            _pad = InputSystem.AddDevice<Gamepad>("SettingsSmokePad");
            _keyboard = InputSystem.AddDevice<Keyboard>("SettingsSmokeKeyboard");
            var entry = FindFirstObjectByType<TitleSettingsButton>();
            Check(entry != null, "Title OPTION entry missing.");
            var titleOwner = (CanvasGroup)new SerializedObject(entry).FindProperty("_titleGroup").objectReferenceValue;
            Check(titleOwner != null, "Title OPTION owner reference missing.");
            foreach (var input in FindObjectsByType<UIInputManager>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                Check(!input.enabled, "Title global confirm shortcut still enabled.");
            InputSystem.QueueStateEvent(_pad, new GamepadState().WithButton(GamepadButton.DpadDown));
            yield return null;
            yield return null;
            InputSystem.QueueStateEvent(_pad, new GamepadState());
            yield return null;
            Check(EventSystem.current.currentSelectedGameObject == entry.gameObject,
                "Gamepad did not focus title OPTION; selected=" + EventSystem.current.currentSelectedGameObject?.name);
            InputSystem.QueueStateEvent(_pad, new GamepadState().WithButton(GamepadButton.East));
            yield return null;
            yield return null;
            InputSystem.QueueStateEvent(_pad, new GamepadState());
            yield return null;
            var menu = SettingsMenuView.Current;
            Check(menu != null && SceneManager.GetActiveScene().name == "TitleScene", "Gamepad OPTION submit started the game or failed to open settings.");
            Check(titleOwner.alpha == 0 && !titleOwner.interactable && !titleOwner.blocksRaycasts, "Title controls remain visible or active behind settings.");
            InputSystem.QueueStateEvent(_keyboard, new KeyboardState(Key.LeftArrow));
            yield return null;
            yield return null;
            InputSystem.QueueStateEvent(_keyboard, new KeyboardState());
            yield return null;
            Check(graphics.Quality == 1, "Keyboard did not change quality by one step.");
            var runtime = QualitySettings.renderPipeline as UniversalRenderPipelineAsset;
            Check(runtime != null && Mathf.Approximately(runtime.renderScale, 1f), "MEDIUM render scale not applied.");
            graphics.SetQuality(0);
            Check(Mathf.Approximately(runtime.renderScale, 0.8f) && runtime.msaaSampleCount == 1
                && Mathf.Approximately(runtime.shadowDistance, 30f) && runtime.mainLightShadowmapResolution == 1024, "LOW pipeline not applied.");
            foreach (var camera in FindObjectsByType<UniversalAdditionalCameraData>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (camera.renderPostProcessing) Check(camera.antialiasing == AntialiasingMode.FastApproximateAntialiasing, "LOW FXAA not applied.");
            graphics.SetQuality(2);
            Check(Mathf.Approximately(runtime.renderScale, 1f) && runtime.msaaSampleCount == 1
                && runtime.shadowDistance == 100f && runtime.mainLightShadowmapResolution == 4096
                && runtime.colorGradingMode == ColorGradingMode.HighDynamicRange, "HIGH pipeline not restored.");
            var bgm = menu.transform.Find("Panel/BgmSlider").GetComponent<Slider>();
            var se = menu.transform.Find("Panel/SeSlider").GetComponent<Slider>();
            float previousSe = sound.SeVolume;
            EventSystem.current.SetSelectedGameObject(bgm.gameObject);
            ExecuteEvents.Execute(bgm.gameObject, new AxisEventData(EventSystem.current) { moveDir = MoveDirection.Left }, ExecuteEvents.moveHandler);
            Check(Mathf.Approximately(sound.BgmVolume, tuning.Sound.DefaultBgmVolume - 0.05f) && sound.SeVolume == previousSe,
                "BGM step or category isolation failed.");
            bgm.value = 0;
            se.value = 0;
            foreach (var source in sound.GetComponentsInChildren<AudioSource>()) Check(source.mute, "Zero volume did not mute every source.");
            bgm.value = 20;
            se.value = 20;
            foreach (var source in sound.GetComponentsInChildren<AudioSource>()) Check(!source.mute, "Volume did not unmute sources.");
            CheckMixer(tuning, sound);
            var reset = menu.transform.Find("Panel/Reset").GetComponent<Button>();
            ExecuteEvents.Execute(reset.gameObject, new PointerEventData(EventSystem.current) { button = PointerEventData.InputButton.Left }, ExecuteEvents.pointerClickHandler);
            Check(sound.BgmVolume == tuning.Sound.DefaultBgmVolume && sound.SeVolume == tuning.Sound.DefaultSeVolume && graphics.Quality == 2,
                "Mouse RESET did not restore defaults.");
            InputSystem.QueueStateEvent(_pad, new GamepadState().WithButton(GamepadButton.South));
            yield return null;
            yield return null;
            InputSystem.QueueStateEvent(_pad, new GamepadState());
            yield return null;
            Check(SettingsMenuView.Current == null && EventSystem.current.currentSelectedGameObject == entry.gameObject,
                "Gamepad Back did not return focus to title OPTION.");
            Check(titleOwner.alpha == 1 && titleOwner.interactable && titleOwner.blocksRaycasts, "Title controls were not restored after closing settings.");
            var oldPipeline = QualitySettings.renderPipeline;
            Destroy(sound.gameObject);
            Destroy(graphics.gameObject);
            yield return null;
            Check(QualitySettings.renderPipeline != oldPipeline, "Runtime URP override leaked after service destruction.");
            PlayerPrefs.SetFloat("Audio.BgmVolume", -9f);
            PlayerPrefs.SetFloat("Audio.SeVolume", 7f);
            PlayerPrefs.SetInt(GraphicsQualitySettings.PreferenceKey, 99);
            sound = new GameObject("SoundManager").AddComponent<SoundManager>();
            graphics = new GameObject("GraphicsQualitySettings").AddComponent<GraphicsQualitySettings>();
            yield return null;
            yield return null;
            Check(sound.BgmVolume == tuning.Sound.DefaultBgmVolume && sound.SeVolume == tuning.Sound.DefaultSeVolume && graphics.Quality == 2,
                "Corrupt saved settings did not fall back to defaults.");
            sound.SetBgmVolume(0.35f);
            sound.SetSeVolume(0.65f);
            graphics.SetQuality(1);
            yield return SceneManager.LoadSceneAsync("Game");
            float deadline = Time.realtimeSinceStartup + 25f;
            while (!GameStartManager.IsGameStarted && Time.realtimeSinceStartup < deadline) yield return null;
            Check(GameStartManager.IsGameStarted, "Game never started for pause settings check.");
            var pause = FindFirstObjectByType<PauseManager>();
            Check(pause != null, "Pause manager missing.");
            pause.Pause();
            yield return new WaitForSecondsRealtime(0.15f);
            var initialPauseView = FindFirstObjectByType<PauseMenuView>();
            EventSystem.current.SetSelectedGameObject(initialPauseView.OptionButton.gameObject);
            InputSystem.QueueStateEvent(_pad, new GamepadState().WithButton(GamepadButton.East));
            yield return null;
            yield return null;
            InputSystem.QueueStateEvent(_pad, new GamepadState());
            yield return null;
            Check(SettingsMenuView.Current != null && PauseManager.IsPaused && Time.timeScale == 0f,
                "Pause settings did not retain pause.");
            Check(sound.BgmVolume == 0.35f && sound.SeVolume == 0.65f && graphics.Quality == 1,
                "Settings changed during scene transition.");
            CheckMixer(tuning, sound);
            EventSystem.current.SetSelectedGameObject(SettingsMenuView.Current.transform.Find("Panel/Back").gameObject);
            InputSystem.QueueStateEvent(_pad, new GamepadState().WithButton(GamepadButton.East));
            yield return null;
            yield return null;
            InputSystem.QueueStateEvent(_pad, new GamepadState());
            yield return null;
            Check(SettingsMenuView.Current == null && PauseManager.IsPaused, "B submit on BACK failed inside pause.");
            pause.OpenSettings();
            yield return null;
            InputSystem.QueueStateEvent(_pad, new GamepadState().WithButton(GamepadButton.South));
            yield return null;
            yield return null;
            InputSystem.QueueStateEvent(_pad, new GamepadState());
            yield return null;
            var pauseView = FindFirstObjectByType<PauseMenuView>();
            Check(PauseManager.IsPaused && Time.timeScale == 0f && EventSystem.current.currentSelectedGameObject == pauseView.OptionButton.gameObject,
                "Back from settings resumed gameplay or lost OPTION focus.");
            pause.Resume();
            Check(!PauseManager.IsPaused && Time.timeScale > 0f, "Resume failed after closing settings.");
            Debug.Log("SETTINGS_RUNTIME PASS: virtual gamepad, keyboard, mouse events, defaults, quality application, mixer isolation, mute, corruption, cleanup, title and pause navigation, scene transition.");
            EditorApplication.Exit(0);
        }

        static void CheckMixer(GameplayTuning tuning, SoundManager sound)
        {
            var mixer = tuning.Sound.AudioMixer;
            Check(mixer.GetFloat("BgmVolume", out float bgm) && mixer.GetFloat("SeVolume", out float se), "Mixer parameters missing.");
            mixer.GetFloat("SeVolume", out se);
            Check(Mathf.Abs(bgm - (20f * Mathf.Log10(sound.BgmVolume) + tuning.Sound.BgmMakeupGainDecibels)) < 0.01f,
                "BGM mixer value differs from saved/UI value.");
            Check(Mathf.Abs(se - (20f * Mathf.Log10(sound.SeVolume) + tuning.Sound.SeMakeupGainDecibels)) < 0.01f,
                "SE mixer value differs from saved/UI value.");
        }

        void OnDestroy()
        {
            if (_pad != null) InputSystem.RemoveDevice(_pad);
            if (_keyboard != null) InputSystem.RemoveDevice(_keyboard);
            if (_originalInputSettings != null)
            {
                var temporary = InputSystem.settings;
                InputSystem.settings = _originalInputSettings;
                Destroy(temporary);
            }
        }
    }
}
#endif
