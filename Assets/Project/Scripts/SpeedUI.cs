using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class SpeedUI : MonoBehaviour
{
    const float KilometersPerHourPerMeterPerSecond = 3.6f;
    const float DefaultDisplayMaxSpeedKmh = 300f;

    BikeController controller;
    PlayerShockwaveState shockwaveState;
    TextMeshProUGUI speedValueText;
    TextMeshProUGUI thresholdLabel;
    RectTransform barFillRect;
    RectTransform thresholdMarkerRect;
    RectTransform thresholdLabelRect;
    int displayedSpeedKmh = int.MinValue;
    bool displayedBreakthroughState;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void RegisterSceneLoaded()
    {
        SceneManager.sceneLoaded -= HandleSceneLoaded;
        SceneManager.sceneLoaded += HandleSceneLoaded;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void CreateAfterFirstSceneLoad()
    {
        CreateAfterSceneLoad();
    }

    static void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        // ミカより：Restart後のGameシーンでもHUDを作り直す
        CreateAfterSceneLoad();
    }

    static void CreateAfterSceneLoad()
    {
        if (FindFirstObjectByType<SpeedUI>() != null)
        {
            return;
        }

        BikeController bikeController = FindFirstObjectByType<BikeController>();
        PlayerShockwaveState playerShockwaveState = FindFirstObjectByType<PlayerShockwaveState>();
        if (bikeController == null && playerShockwaveState == null)
        {
            return;
        }

        Canvas canvas = FindHudCanvas();
        if (canvas == null)
        {
            canvas = CreateFallbackCanvas();
        }

        SpeedUI speedUI = CreateHud(canvas.transform);
        if (bikeController != null)
        {
            speedUI.SetController(bikeController);
        }

        if (playerShockwaveState != null)
        {
            speedUI.SetShockwaveState(playerShockwaveState);
        }
    }

    public void SetController(BikeController bikeController)
    {
        controller = bikeController;
        if (shockwaveState == null && controller != null)
        {
            shockwaveState = controller.GetComponent<PlayerShockwaveState>();
        }

        UpdateSpeedText(true);
    }

    public void SetShockwaveState(PlayerShockwaveState playerShockwaveState)
    {
        shockwaveState = playerShockwaveState;
        UpdateSpeedText(true);
    }

    void Awake()
    {
        BuildVisuals();
    }

    void Update()
    {
        ResolveReferences();

        if (controller == null && shockwaveState == null)
        {
            return;
        }

        UpdateSpeedText(false);
    }

    static SpeedUI CreateHud(Transform parent)
    {
        GameObject hudObject = new GameObject("SpeedUI", typeof(RectTransform), typeof(CanvasGroup));
        hudObject.transform.SetParent(parent, false);
        return hudObject.AddComponent<SpeedUI>();
    }

    static Canvas FindHudCanvas()
    {
        Canvas[] canvases = FindObjectsByType<Canvas>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
        Canvas fallbackCanvas = null;

        for (int i = 0; i < canvases.Length; i++)
        {
            Canvas canvas = canvases[i];
            if (canvas == null || !canvas.isRootCanvas)
            {
                continue;
            }

            if (canvas.renderMode == RenderMode.ScreenSpaceOverlay || canvas.renderMode == RenderMode.ScreenSpaceCamera)
            {
                return canvas;
            }

            if (fallbackCanvas == null)
            {
                fallbackCanvas = canvas;
            }
        }

        return fallbackCanvas;
    }

    static Canvas CreateFallbackCanvas()
    {
        GameObject canvasObject = new GameObject("SpeedUI Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
        Canvas canvas = canvasObject.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.pixelPerfect = true;

        CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1280f, 720f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;

        return canvas;
    }

    void BuildVisuals()
    {
        RectTransform root = GetComponent<RectTransform>();
        root.anchorMin = new Vector2(1f, 1f);
        root.anchorMax = new Vector2(1f, 1f);
        root.pivot = new Vector2(1f, 1f);
        root.anchoredPosition = new Vector2(-28f, -28f);
        root.sizeDelta = new Vector2(210f, 126f);

        CanvasGroup canvasGroup = GetComponent<CanvasGroup>();
        canvasGroup.interactable = false;
        canvasGroup.blocksRaycasts = false;

        Image background = CreateImage(transform, "Background", new Color(0f, 0f, 0f, 0.45f));
        RectTransform backgroundRect = background.GetComponent<RectTransform>();
        backgroundRect.anchorMin = Vector2.zero;
        backgroundRect.anchorMax = Vector2.one;
        backgroundRect.offsetMin = Vector2.zero;
        backgroundRect.offsetMax = Vector2.zero;

        speedValueText = CreateText(transform, "SpeedValue", "0", 56f, FontStyles.Bold);
        RectTransform valueRect = speedValueText.GetComponent<RectTransform>();
        valueRect.anchorMin = new Vector2(0f, 0.42f);
        valueRect.anchorMax = new Vector2(1f, 1f);
        valueRect.offsetMin = Vector2.zero;
        valueRect.offsetMax = Vector2.zero;

        TextMeshProUGUI unitText = CreateText(transform, "SpeedUnit", "km/h", 22f, FontStyles.Normal);
        RectTransform unitRect = unitText.GetComponent<RectTransform>();
        unitRect.anchorMin = new Vector2(0f, 0.26f);
        unitRect.anchorMax = new Vector2(1f, 0.46f);
        unitRect.offsetMin = Vector2.zero;
        unitRect.offsetMax = Vector2.zero;

        Image barBackground = CreateImage(transform, "SpeedBarBackground", new Color(1f, 1f, 1f, 0.2f));
        RectTransform barRect = barBackground.GetComponent<RectTransform>();
        barRect.anchorMin = new Vector2(0.12f, 0.12f);
        barRect.anchorMax = new Vector2(0.88f, 0.2f);
        barRect.offsetMin = Vector2.zero;
        barRect.offsetMax = Vector2.zero;

        Image barFill = CreateImage(barBackground.transform, "SpeedBarFill", new Color(0.1f, 0.58f, 0.9f, 0.95f));
        barFillRect = barFill.GetComponent<RectTransform>();
        barFillRect.anchorMin = Vector2.zero;
        barFillRect.anchorMax = new Vector2(0f, 1f);
        barFillRect.offsetMin = Vector2.zero;
        barFillRect.offsetMax = Vector2.zero;

        Image thresholdMarker = CreateImage(barBackground.transform, "BreakthroughMarker", new Color(1f, 0.32f, 0.22f, 1f));
        thresholdMarkerRect = thresholdMarker.GetComponent<RectTransform>();
        thresholdMarkerRect.anchorMin = new Vector2(0f, 0f);
        thresholdMarkerRect.anchorMax = new Vector2(0f, 1f);
        thresholdMarkerRect.pivot = new Vector2(0.5f, 0.5f);
        thresholdMarkerRect.sizeDelta = new Vector2(4f, 14f);
        thresholdMarkerRect.anchoredPosition = Vector2.zero;

        thresholdLabel = CreateText(transform, "BreakthroughLabel", "BREAK", 12f, FontStyles.Bold);
        thresholdLabelRect = thresholdLabel.GetComponent<RectTransform>();
        thresholdLabelRect.anchorMin = new Vector2(0.5f, 0.01f);
        thresholdLabelRect.anchorMax = new Vector2(0.5f, 0.11f);
        thresholdLabelRect.pivot = new Vector2(0.5f, 0.5f);
        thresholdLabelRect.sizeDelta = new Vector2(58f, 18f);
        thresholdLabelRect.anchoredPosition = Vector2.zero;
    }

    static Image CreateImage(Transform parent, string name, Color color)
    {
        GameObject imageObject = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        imageObject.transform.SetParent(parent, false);

        Image image = imageObject.GetComponent<Image>();
        image.color = color;
        image.raycastTarget = false;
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
        textMesh.color = Color.white;
        textMesh.enableAutoSizing = true;
        textMesh.fontSizeMin = 12f;
        textMesh.fontSizeMax = fontSize;
        textMesh.raycastTarget = false;
        return textMesh;
    }

    void UpdateSpeedText(bool force)
    {
        if (speedValueText == null)
        {
            return;
        }

        float speedKmhValue = GetCurrentSpeedKmh();
        int speedKmh = Mathf.Max(0, Mathf.RoundToInt(speedKmhValue));
        if (!force && speedKmh == displayedSpeedKmh)
        {
            UpdateGauge(speedKmhValue, false);
            return;
        }

        displayedSpeedKmh = speedKmh;
        speedValueText.text = speedKmh.ToString();
        UpdateGauge(speedKmhValue, force);
    }

    void ResolveReferences()
    {
        if (controller == null)
        {
            controller = FindFirstObjectByType<BikeController>();
        }

        if (shockwaveState == null && controller != null)
        {
            shockwaveState = controller.GetComponent<PlayerShockwaveState>();
        }

        if (shockwaveState == null)
        {
            shockwaveState = FindFirstObjectByType<PlayerShockwaveState>();
        }
    }

    float GetCurrentSpeedKmh()
    {
        if (shockwaveState != null)
        {
            return shockwaveState.CurrentSpeedKmh;
        }

        float speedMps = controller != null ? controller.CurrentSpeedMps : 0f;
        return speedMps * KilometersPerHourPerMeterPerSecond;
    }

    void UpdateGauge(float speedKmh, bool force)
    {
        if (barFillRect == null || thresholdMarkerRect == null || thresholdLabelRect == null)
        {
            return;
        }

        // ミカより：必要速度の目印と現在速度バーを同期
        float requiredSpeedKmh = shockwaveState != null ? shockwaveState.RequiredSpeedKmh : 100f;
        float maxSpeedKmh = shockwaveState != null ? shockwaveState.MaxShockwaveSpeedKmh : DefaultDisplayMaxSpeedKmh;
        maxSpeedKmh = Mathf.Max(1f, maxSpeedKmh);

        float fill = Mathf.Clamp01(speedKmh / maxSpeedKmh);
        float marker = Mathf.Clamp01(requiredSpeedKmh / maxSpeedKmh);
        bool canBreakThrough = speedKmh >= requiredSpeedKmh;

        barFillRect.anchorMax = new Vector2(fill, 1f);
        thresholdMarkerRect.anchorMin = new Vector2(marker, 0f);
        thresholdMarkerRect.anchorMax = new Vector2(marker, 1f);
        thresholdLabelRect.anchorMin = new Vector2(Mathf.Clamp(marker, 0.18f, 0.82f), 0.01f);
        thresholdLabelRect.anchorMax = new Vector2(Mathf.Clamp(marker, 0.18f, 0.82f), 0.11f);

        if (force || canBreakThrough != displayedBreakthroughState)
        {
            displayedBreakthroughState = canBreakThrough;
            Color activeColor = new Color(0.12f, 0.92f, 0.7f, 1f);
            Color inactiveColor = new Color(1f, 0.32f, 0.22f, 1f);
            Color stateColor = canBreakThrough ? activeColor : inactiveColor;

            Image fillImage = barFillRect.GetComponent<Image>();
            Image markerImage = thresholdMarkerRect.GetComponent<Image>();
            if (fillImage != null)
            {
                fillImage.color = stateColor;
            }

            if (markerImage != null)
            {
                markerImage.color = stateColor;
            }

            if (thresholdLabel != null)
            {
                thresholdLabel.color = stateColor;
            }
        }
    }
}
