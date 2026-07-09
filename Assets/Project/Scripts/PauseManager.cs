using System;
using System.Collections;
using EditorAttributes;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
using UnityEngine.InputSystem.UI;
#endif
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class PauseManager : MonoBehaviour
{
    const string GameBgmResourcePath = "PauseAudio/pause_bgm";
    const string PauseSeResourcePath = "PauseAudio/se_pause";

    public static bool IsPaused { get; private set; }

    static PauseManager instance;

    [SerializeField] KeyCode pauseKey = KeyCode.Escape;
    [SerializeField, SceneDropdown] string retrySceneName = "Game";
    [SerializeField, SceneDropdown] string titleSceneName = "TitleScene";
    [SerializeField, Min(0f)] float fadeDuration = 0.08f;
    [SerializeField, Range(0f, 1f)] float gameBgmVolume = 0.55f;
    [SerializeField, Range(0f, 1f)] float pauseBgmVolumeMultiplier = 0.7f;
    [SerializeField, Range(0f, 1f)] float pauseSeVolume = 0.8f;

    AudioClip gameBgmClip;
    AudioClip pauseSeClip;
    AudioSource gameBgmSource;
    AudioSource pauseSeSource;
    GameObject pauseCanvasObject;
    CanvasGroup pauseCanvasGroup;
    Button resumeButton;
    Coroutine fadeRoutine;
    bool hasStartedGameBgm;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics()
    {
        instance = null;
        IsPaused = false;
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
        if (instance != null || FindFirstObjectByType<BikeController>() == null)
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

        if (instance != null)
        {
            instance.StopGameBgm();
            instance.HideMenuImmediately();
        }
    }

    void Awake()
    {
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }

        instance = this;
        LoadAudioClips();
        CreateAudioSources();
        EnsureEventSystem();
        BuildMenu();
        HideMenuImmediately();
    }

    void OnDestroy()
    {
        if (instance != this)
        {
            return;
        }

        ResetPauseState();
        instance = null;
    }

    void Update()
    {
        if (!hasStartedGameBgm && GameStartManager.IsGameStarted)
        {
            StartGameBgm();
        }

        if (!Input.GetKeyDown(pauseKey))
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

        SceneManager.LoadScene(retrySceneName);
    }

    public void ReturnToTitle()
    {
        ResetPauseState();

        if (GameManager.Instance != null)
        {
            GameManager.Instance.ResetBattleCounts();
        }

        SceneManager.LoadScene(titleSceneName);
    }

    void LoadAudioClips()
    {
        gameBgmClip = Resources.Load<AudioClip>(GameBgmResourcePath);
        pauseSeClip = Resources.Load<AudioClip>(PauseSeResourcePath);

        if (gameBgmClip == null)
        {
            Debug.LogWarning($"Game BGM was not found at Resources/{GameBgmResourcePath}.");
        }

        if (pauseSeClip == null)
        {
            Debug.LogWarning($"Pause SE was not found at Resources/{PauseSeResourcePath}.");
        }
    }

    void CreateAudioSources()
    {
        gameBgmSource = gameObject.AddComponent<AudioSource>();
        gameBgmSource.playOnAwake = false;
        gameBgmSource.loop = true;
        gameBgmSource.spatialBlend = 0f;
        gameBgmSource.ignoreListenerPause = true;
        gameBgmSource.volume = gameBgmVolume;

        pauseSeSource = gameObject.AddComponent<AudioSource>();
        pauseSeSource.playOnAwake = false;
        pauseSeSource.spatialBlend = 0f;
        pauseSeSource.ignoreListenerPause = true;
        pauseSeSource.volume = pauseSeVolume;
    }

    void StartGameBgm()
    {
        if (gameBgmClip == null || gameBgmSource == null)
        {
            return;
        }

        gameBgmSource.clip = gameBgmClip;
        gameBgmSource.volume = IsPaused
            ? gameBgmVolume * pauseBgmVolumeMultiplier
            : gameBgmVolume;

        if (!gameBgmSource.isPlaying)
        {
            gameBgmSource.Play();
        }

        hasStartedGameBgm = true;
    }

    void StopGameBgm()
    {
        if (gameBgmSource != null)
        {
            gameBgmSource.Stop();
        }

        hasStartedGameBgm = false;
    }

    void SetGameBgmPaused(bool paused)
    {
        if (gameBgmSource == null)
        {
            return;
        }

        gameBgmSource.volume = paused
            ? gameBgmVolume * pauseBgmVolumeMultiplier
            : gameBgmVolume;
    }

    void PlayPauseSe()
    {
        if (pauseSeClip == null || pauseSeSource == null)
        {
            return;
        }

        pauseSeSource.volume = pauseSeVolume;
        pauseSeSource.PlayOneShot(pauseSeClip);
    }

    void BuildMenu()
    {
        pauseCanvasObject = new GameObject(
            "PauseCanvas",
            typeof(RectTransform),
            typeof(Canvas),
            typeof(CanvasScaler),
            typeof(GraphicRaycaster),
            typeof(CanvasGroup)
        );
        pauseCanvasObject.transform.SetParent(transform, false);

        Canvas canvas = pauseCanvasObject.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 1000;

        CanvasScaler scaler = pauseCanvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1280f, 720f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;

        pauseCanvasGroup = pauseCanvasObject.GetComponent<CanvasGroup>();

        Image overlay = CreateImage(pauseCanvasObject.transform, "Overlay", new Color(0.01f, 0.01f, 0.012f, 0.72f));
        RectTransform overlayRect = overlay.GetComponent<RectTransform>();
        overlayRect.anchorMin = Vector2.zero;
        overlayRect.anchorMax = Vector2.one;
        overlayRect.offsetMin = Vector2.zero;
        overlayRect.offsetMax = Vector2.zero;

        GameObject panelObject = new GameObject("Panel", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        panelObject.transform.SetParent(pauseCanvasObject.transform, false);

        RectTransform panelRect = panelObject.GetComponent<RectTransform>();
        panelRect.anchorMin = new Vector2(0.5f, 0.5f);
        panelRect.anchorMax = new Vector2(0.5f, 0.5f);
        panelRect.pivot = new Vector2(0.5f, 0.5f);
        panelRect.sizeDelta = new Vector2(380f, 300f);
        panelRect.anchoredPosition = Vector2.zero;

        Image panelImage = panelObject.GetComponent<Image>();
        panelImage.color = new Color(0.08f, 0.045f, 0.03f, 0.96f);

        TextMeshProUGUI title = CreateText(panelObject.transform, "Title", "PAUSED", 48f, FontStyles.Bold);
        RectTransform titleRect = title.GetComponent<RectTransform>();
        titleRect.anchorMin = new Vector2(0.5f, 1f);
        titleRect.anchorMax = new Vector2(0.5f, 1f);
        titleRect.pivot = new Vector2(0.5f, 1f);
        titleRect.sizeDelta = new Vector2(300f, 64f);
        titleRect.anchoredPosition = new Vector2(0f, -26f);

        resumeButton = CreateButton(panelObject.transform, "ResumeButton", "RESUME", new Vector2(0f, 48f));
        resumeButton.onClick.AddListener(Resume);

        Button retryButton = CreateButton(panelObject.transform, "RetryButton", "RETRY", new Vector2(0f, -28f));
        retryButton.onClick.AddListener(Retry);

        Button returnToTitleButton = CreateButton(panelObject.transform, "ReturnToTitleButton", "RETURN TO TITLE", new Vector2(0f, -104f));
        returnToTitleButton.onClick.AddListener(ReturnToTitle);
    }

    void ShowMenu()
    {
        pauseCanvasObject.SetActive(true);
        pauseCanvasGroup.interactable = true;
        pauseCanvasGroup.blocksRaycasts = true;
        StartFade(1f, null);

        if (EventSystem.current != null && resumeButton != null)
        {
            EventSystem.current.SetSelectedGameObject(resumeButton.gameObject);
        }
    }

    void HideMenu()
    {
        pauseCanvasGroup.interactable = false;
        pauseCanvasGroup.blocksRaycasts = false;
        StartFade(0f, () => pauseCanvasObject.SetActive(false));
    }

    void HideMenuImmediately()
    {
        if (fadeRoutine != null)
        {
            StopCoroutine(fadeRoutine);
            fadeRoutine = null;
        }

        if (pauseCanvasGroup != null)
        {
            pauseCanvasGroup.alpha = 0f;
            pauseCanvasGroup.interactable = false;
            pauseCanvasGroup.blocksRaycasts = false;
        }

        if (pauseCanvasObject != null)
        {
            pauseCanvasObject.SetActive(false);
        }
    }

    void StartFade(float targetAlpha, Action onComplete)
    {
        if (fadeRoutine != null)
        {
            StopCoroutine(fadeRoutine);
        }

        if (fadeDuration <= 0f)
        {
            pauseCanvasGroup.alpha = targetAlpha;
            onComplete?.Invoke();
            fadeRoutine = null;
            return;
        }

        fadeRoutine = StartCoroutine(FadeCanvas(targetAlpha, onComplete));
    }

    IEnumerator FadeCanvas(float targetAlpha, Action onComplete)
    {
        float startAlpha = pauseCanvasGroup.alpha;
        float elapsed = 0f;

        while (elapsed < fadeDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            pauseCanvasGroup.alpha = Mathf.Lerp(startAlpha, targetAlpha, elapsed / fadeDuration);
            yield return null;
        }

        pauseCanvasGroup.alpha = targetAlpha;
        fadeRoutine = null;
        onComplete?.Invoke();
    }

    static Image CreateImage(Transform parent, string name, Color color)
    {
        GameObject imageObject = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        imageObject.transform.SetParent(parent, false);

        Image image = imageObject.GetComponent<Image>();
        image.color = color;
        return image;
    }

    static TextMeshProUGUI CreateText(Transform parent, string name, string text, float fontSize, FontStyles fontStyle)
    {
        GameObject textObject = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
        textObject.transform.SetParent(parent, false);

        TextMeshProUGUI textMesh = textObject.GetComponent<TextMeshProUGUI>();
        textMesh.text = text;
        textMesh.fontSize = fontSize;
        textMesh.fontStyle = fontStyle;
        textMesh.alignment = TextAlignmentOptions.Center;
        textMesh.color = new Color(1f, 0.83f, 0.55f, 1f);
        textMesh.raycastTarget = false;
        return textMesh;
    }

    static Button CreateButton(Transform parent, string name, string label, Vector2 anchoredPosition)
    {
        GameObject buttonObject = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
        buttonObject.transform.SetParent(parent, false);

        RectTransform buttonRect = buttonObject.GetComponent<RectTransform>();
        buttonRect.anchorMin = new Vector2(0.5f, 0.5f);
        buttonRect.anchorMax = new Vector2(0.5f, 0.5f);
        buttonRect.pivot = new Vector2(0.5f, 0.5f);
        buttonRect.sizeDelta = new Vector2(290f, 54f);
        buttonRect.anchoredPosition = anchoredPosition;

        Image image = buttonObject.GetComponent<Image>();
        image.color = new Color(0.95f, 0.36f, 0.08f, 0.9f);

        Button button = buttonObject.GetComponent<Button>();
        button.targetGraphic = image;

        ColorBlock colors = button.colors;
        colors.normalColor = new Color(0.95f, 0.36f, 0.08f, 0.9f);
        colors.highlightedColor = new Color(1f, 0.55f, 0.16f, 1f);
        colors.pressedColor = new Color(0.72f, 0.22f, 0.04f, 1f);
        colors.selectedColor = colors.highlightedColor;
        button.colors = colors;

        TextMeshProUGUI buttonText = CreateText(buttonObject.transform, "Label", label, 22f, FontStyles.Bold);
        buttonText.color = Color.white;
        buttonText.enableAutoSizing = true;
        buttonText.fontSizeMin = 14f;
        buttonText.fontSizeMax = 22f;

        RectTransform textRect = buttonText.GetComponent<RectTransform>();
        textRect.anchorMin = Vector2.zero;
        textRect.anchorMax = Vector2.one;
        textRect.offsetMin = Vector2.zero;
        textRect.offsetMax = Vector2.zero;

        return button;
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
