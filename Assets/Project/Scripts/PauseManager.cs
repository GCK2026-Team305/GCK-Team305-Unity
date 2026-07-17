using System;
using System.Collections;
using EditorAttributes;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Serialization;
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
using UnityEngine.InputSystem.UI;
#endif
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class PauseManager : MonoBehaviour
{
    const string GAME_BGM_RESOURCE_PATH = "PauseAudio/pause_bgm";
    const string PAUSE_SE_RESOURCE_PATH = "PauseAudio/se_pause";

    public static bool IsPaused { get; private set; }

    static PauseManager _instance;
    static bool _hasLoggedMissingPauseMenuPrefab;

    [FormerlySerializedAs("pauseKey")]
    [SerializeField] KeyCode _pauseKey = KeyCode.Escape;
    [FormerlySerializedAs("retrySceneName")]
    [SerializeField, SceneDropdown] string _retrySceneName = "Game";
    [FormerlySerializedAs("titleSceneName")]
    [SerializeField, SceneDropdown] string _titleSceneName = "TitleScene";
    [FormerlySerializedAs("fadeDuration")]
    [SerializeField, Min(0f)] float _fadeDuration = 0.08f;
    [FormerlySerializedAs("gameBgmVolume")]
    [SerializeField, Range(0f, 1f)] float _gameBgmVolume = 0.55f;
    [FormerlySerializedAs("pauseBgmVolumeMultiplier")]
    [SerializeField, Range(0f, 1f)] float _pauseBgmVolumeMultiplier = 0.7f;
    [FormerlySerializedAs("pauseSeVolume")]
    [SerializeField, Range(0f, 1f)] float _pauseSeVolume = 0.8f;

    AudioClip _gameBgmClip;
    AudioClip _pauseSeClip;
    AudioSource _gameBgmSource;
    AudioSource _pauseSeSource;
    PauseMenuView _pauseMenuView;
    Coroutine _fadeRoutine;
    bool _hasStartedGameBgm;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics()
    {
        _instance = null;
        IsPaused = false;
        _hasLoggedMissingPauseMenuPrefab = false;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void InitializeAfterSceneLoad()
    {
        SceneManager.sceneLoaded -= HandleSceneLoaded;
        SceneManager.sceneLoaded += HandleSceneLoaded;
        ResetPauseState();
        EnsureManagerForCurrentScene();
    }

    static void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (mode == LoadSceneMode.Single)
        {
            ResetPauseState();
        }

        EnsureManagerForCurrentScene();
    }

    static void EnsureManagerForCurrentScene()
    {
        if (_instance != null || FindFirstObjectByType<BikeController>() == null)
        {
            return;
        }

        GameObject managerObject = new GameObject("PauseManager", typeof(PauseManager));
        SceneManager.MoveGameObjectToScene(managerObject, SceneManager.GetActiveScene());
    }

    public static void ResetPauseState()
    {
        IsPaused = false;
        GameplaySlowMotion.ResetTimeScale();
        AudioListener.pause = false;

        if (_instance != null)
        {
            _instance.StopGameBgm();
            _instance.HideMenuImmediately();
        }
    }

    void Awake()
    {
        if (_instance != null && _instance != this)
        {
            Destroy(gameObject);
            return;
        }

        _instance = this;
        LoadAudioClips();
        CreateAudioSources();
        EnsureEventSystem();
        CreateMenuFromPrefab();
        HideMenuImmediately();
    }

    void OnDestroy()
    {
        if (_instance != this)
        {
            return;
        }

        ResetPauseState();
        _instance = null;
    }

    void Update()
    {
        if (!_hasStartedGameBgm && GameStartManager.IsGameStarted)
        {
            StartGameBgm();
        }

        if (!Input.GetKeyDown(_pauseKey))
        {
            return;
        }

        if (IsPaused)
        {
            Resume();
            return;
        }

        if (GameStartManager.IsGameStarted)
        {
            Pause();
        }
    }

    public void Pause()
    {
        if (IsPaused || !GameStartManager.IsGameStarted)
        {
            return;
        }

        IsPaused = true;
        GameplaySlowMotion.ResetTimeScale();
        Time.timeScale = 0f;
        AudioListener.pause = true;

        ShowMenu();
        PlayPauseSe();
        StartGameBgm();
        SetGameBgmPaused(true);
    }

    public void Resume()
    {
        if (!IsPaused)
        {
            return;
        }

        IsPaused = false;
        GameplaySlowMotion.ResetTimeScale();
        AudioListener.pause = false;

        PlayPauseSe();
        SetGameBgmPaused(false);
        HideMenu();
    }

    public void Retry()
    {
        ResetPauseState();

        if (GameManager.Instance != null)
        {
            GameManager.Instance.ResetBattleCounts();
        }

        SceneManager.LoadScene(_retrySceneName);
    }

    public void ReturnToTitle()
    {
        ResetPauseState();

        if (GameManager.Instance != null)
        {
            GameManager.Instance.ResetBattleCounts();
        }

        SceneManager.LoadScene(_titleSceneName);
    }

    void LoadAudioClips()
    {
        _gameBgmClip = Resources.Load<AudioClip>(GAME_BGM_RESOURCE_PATH);
        _pauseSeClip = Resources.Load<AudioClip>(PAUSE_SE_RESOURCE_PATH);

        if (_gameBgmClip == null)
        {
            Debug.LogWarning($"Game BGM was not found at Resources/{GAME_BGM_RESOURCE_PATH}.");
        }

        if (_pauseSeClip == null)
        {
            Debug.LogWarning($"Pause SE was not found at Resources/{PAUSE_SE_RESOURCE_PATH}.");
        }
    }

    void CreateAudioSources()
    {
        _gameBgmSource = gameObject.AddComponent<AudioSource>();
        _gameBgmSource.playOnAwake = false;
        _gameBgmSource.loop = true;
        _gameBgmSource.spatialBlend = 0f;
        _gameBgmSource.ignoreListenerPause = true;
        _gameBgmSource.volume = _gameBgmVolume;

        _pauseSeSource = gameObject.AddComponent<AudioSource>();
        _pauseSeSource.playOnAwake = false;
        _pauseSeSource.spatialBlend = 0f;
        _pauseSeSource.ignoreListenerPause = true;
        _pauseSeSource.volume = _pauseSeVolume;
    }

    void StartGameBgm()
    {
        if (_gameBgmClip == null || _gameBgmSource == null)
        {
            return;
        }

        _gameBgmSource.clip = _gameBgmClip;
        _gameBgmSource.volume = IsPaused
            ? _gameBgmVolume * _pauseBgmVolumeMultiplier
            : _gameBgmVolume;

        if (!_gameBgmSource.isPlaying)
        {
            _gameBgmSource.Play();
        }

        _hasStartedGameBgm = true;
    }

    void StopGameBgm()
    {
        if (_gameBgmSource != null)
        {
            _gameBgmSource.Stop();
        }

        _hasStartedGameBgm = false;
    }

    void SetGameBgmPaused(bool isPaused)
    {
        if (_gameBgmSource == null)
        {
            return;
        }

        _gameBgmSource.volume = isPaused
            ? _gameBgmVolume * _pauseBgmVolumeMultiplier
            : _gameBgmVolume;
    }

    void PlayPauseSe()
    {
        if (_pauseSeClip == null || _pauseSeSource == null)
        {
            return;
        }

        _pauseSeSource.volume = _pauseSeVolume;
        _pauseSeSource.PlayOneShot(_pauseSeClip);
    }

    void CreateMenuFromPrefab()
    {
        PauseMenuView pauseMenuPrefab = Resources.Load<PauseMenuView>(PauseMenuView.RESOURCE_PATH);
        if (pauseMenuPrefab == null)
        {
            LogMissingPauseMenuPrefab(
                $"PauseManager: missing Resources/{PauseMenuView.RESOURCE_PATH}.prefab. " +
                "The game can still be resumed with the pause key."
            );
            return;
        }

        _pauseMenuView = Instantiate(pauseMenuPrefab, transform, false);
        _pauseMenuView.name = "PauseCanvas";
        if (!_pauseMenuView.IsConfigured)
        {
            LogMissingPauseMenuPrefab(
                "PauseManager: the pause menu prefab is missing required CanvasGroup or Button references. " +
                "The game can still be resumed with the pause key."
            );
            return;
        }

        _pauseMenuView.ResumeButton.onClick.AddListener(Resume);
        _pauseMenuView.RetryButton.onClick.AddListener(Retry);
        _pauseMenuView.ReturnToTitleButton.onClick.AddListener(ReturnToTitle);
    }

    static void LogMissingPauseMenuPrefab(string message)
    {
        if (_hasLoggedMissingPauseMenuPrefab)
        {
            return;
        }

        Debug.LogError(message);
        _hasLoggedMissingPauseMenuPrefab = true;
    }

    void ShowMenu()
    {
        if (_pauseMenuView == null || !_pauseMenuView.IsConfigured)
        {
            return;
        }

        _pauseMenuView.gameObject.SetActive(true);
        _pauseMenuView.CanvasGroup.interactable = true;
        _pauseMenuView.CanvasGroup.blocksRaycasts = true;
        StartFade(1f, null);

        ClearMenuSelection();
        if (EventSystem.current != null)
        {
            EventSystem.current.SetSelectedGameObject(_pauseMenuView.ResumeButton.gameObject);
        }
    }

    void HideMenu()
    {
        if (_pauseMenuView == null || _pauseMenuView.CanvasGroup == null)
        {
            return;
        }

        ClearMenuSelection();
        _pauseMenuView.CanvasGroup.interactable = false;
        _pauseMenuView.CanvasGroup.blocksRaycasts = false;
        StartFade(0f, () =>
        {
            if (_pauseMenuView != null)
            {
                _pauseMenuView.gameObject.SetActive(false);
            }
        });
    }

    void HideMenuImmediately()
    {
        if (_fadeRoutine != null)
        {
            StopCoroutine(_fadeRoutine);
            _fadeRoutine = null;
        }

        ClearMenuSelection();

        if (_pauseMenuView != null && _pauseMenuView.CanvasGroup != null)
        {
            _pauseMenuView.CanvasGroup.alpha = 0f;
            _pauseMenuView.CanvasGroup.interactable = false;
            _pauseMenuView.CanvasGroup.blocksRaycasts = false;
        }

        if (_pauseMenuView != null)
        {
            _pauseMenuView.gameObject.SetActive(false);
        }
    }

    void ClearMenuSelection()
    {
        if (EventSystem.current == null || _pauseMenuView == null)
        {
            return;
        }

        GameObject selectedObject = EventSystem.current.currentSelectedGameObject;
        if (selectedObject != null &&
            (selectedObject.transform == _pauseMenuView.transform ||
             selectedObject.transform.IsChildOf(_pauseMenuView.transform)))
        {
            EventSystem.current.SetSelectedGameObject(null);
        }
    }

    void StartFade(float targetAlpha, Action onComplete)
    {
        if (_pauseMenuView == null || _pauseMenuView.CanvasGroup == null)
        {
            onComplete?.Invoke();
            _fadeRoutine = null;
            return;
        }

        if (_fadeRoutine != null)
        {
            StopCoroutine(_fadeRoutine);
        }

        if (_fadeDuration <= 0f)
        {
            _pauseMenuView.CanvasGroup.alpha = targetAlpha;
            onComplete?.Invoke();
            _fadeRoutine = null;
            return;
        }

        _fadeRoutine = StartCoroutine(FadeCanvasRoutine(targetAlpha, onComplete));
    }

    IEnumerator FadeCanvasRoutine(float targetAlpha, Action onComplete)
    {
        CanvasGroup canvasGroup = _pauseMenuView != null ? _pauseMenuView.CanvasGroup : null;
        if (canvasGroup == null)
        {
            _fadeRoutine = null;
            yield break;
        }

        float startAlpha = canvasGroup.alpha;
        float elapsed = 0f;

        while (elapsed < _fadeDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            canvasGroup.alpha = Mathf.Lerp(startAlpha, targetAlpha, elapsed / _fadeDuration);
            yield return null;
        }

        canvasGroup.alpha = targetAlpha;
        _fadeRoutine = null;
        onComplete?.Invoke();
    }

    static void EnsureEventSystem()
    {
        if (FindFirstObjectByType<EventSystem>() != null)
        {
            return;
        }

        GameObject eventSystemObject = new GameObject("EventSystem", typeof(EventSystem));
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
        eventSystemObject.AddComponent<InputSystemUIInputModule>();
#else
        eventSystemObject.AddComponent<StandaloneInputModule>();
#endif
    }
}
