using System;
using System.Collections;
using EditorAttributes;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Serialization;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem.UI;
#endif
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class PauseManager : MonoBehaviour
{
    public static bool IsPaused { get; private set; }

    static PauseManager _instance;
    static bool _hasLoggedMissingPauseMenuPrefab;

    [FormerlySerializedAs("retrySceneName")]
    [SerializeField, SceneDropdown] string _retrySceneName = "Game";
    [FormerlySerializedAs("titleSceneName")]
    [SerializeField, SceneDropdown] string _titleSceneName = "TitleScene";
    [FormerlySerializedAs("fadeDuration")]
    [SerializeField, Min(0f)] float _fadeDuration = 0.08f;
    PauseMenuView _pauseMenuView;
    Coroutine _fadeRoutine;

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
        if (IsPaused && SettingsMenuView.Current != null) SettingsMenuView.Current.Close();
        IsPaused = false;
        GameplaySlowMotion.ResetTimeScale();
        SoundManager.Instance?.SetPaused(false);

        if (_instance != null)
        {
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
        // EnsureEventSystem();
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
        if (SettingsMenuView.Current != null || SettingsMenuView.LastClosedFrame == Time.frameCount) return;
        if (!(UIControlManager.Instance != null && UIControlManager.Instance.IsMenuTriggered())) return;

        if (SceneManager.GetActiveScene().name == "StageSelectScene")
            return;

        if (IsPaused)
        {
            Resume();
            return;
        }
        if (GameStartManager.IsGameStarted)
        {
            Pause();
        }
        if (UIControlManager.Instance.IsConfirmTriggered())
        {
            var sel = EventSystem.current?.currentSelectedGameObject;
            var btn = sel?.GetComponent<Button>();
            if (btn != null) btn.onClick.Invoke();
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
        SoundManager.Instance?.SetPaused(true);

        ShowMenu();
        SoundManager.Instance?.PlaySe(SoundCueType.Pause);
    }

    public void Resume()
    {
        if (SettingsMenuView.Current != null) SettingsMenuView.Current.Close();
        if (!IsPaused)
        {
            return;
        }

        IsPaused = false;
        GameplaySlowMotion.ResetTimeScale();
        SoundManager.Instance?.SetPaused(false);

        SoundManager.Instance?.PlaySe(SoundCueType.Pause);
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
        _pauseMenuView.gameObject.AddComponent<SettingsMenuInput>();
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
        _pauseMenuView.OptionButton.onClick.AddListener(OpenSettings);
        _pauseMenuView.ReturnToTitleButton.onClick.AddListener(ReturnToTitle);
        SoundManager.Instance?.RegisterUiRoot(_pauseMenuView.gameObject);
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

    public void OpenSettings()
    {
        if (!IsPaused || _pauseMenuView == null) return;
        if (_fadeRoutine != null)
        {
            StopCoroutine(_fadeRoutine);
            _fadeRoutine = null;
        }
        _pauseMenuView.CanvasGroup.alpha = 1f;
        SettingsMenuView.Open(_pauseMenuView.CanvasGroup, _pauseMenuView.OptionButton.gameObject, true);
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
        if (IsPaused && SettingsMenuView.Current != null) SettingsMenuView.Current.Close();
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
#if ENABLE_INPUT_SYSTEM
        eventSystemObject.AddComponent<InputSystemUIInputModule>();
#else
        eventSystemObject.AddComponent<StandaloneInputModule>();
#endif
    }
}
