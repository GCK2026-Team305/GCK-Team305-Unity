using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class SpeedUI : MonoBehaviour
{
    const float KilometersPerHourPerMeterPerSecond = 3.6f;
    const float DefaultDisplayMaxSpeedKmh = 300f;
    const float PreferredWidth = 240f;
    const float PreferredHeight = 126f;

    BikeController controller;
    PlayerShockwaveState shockwaveState;
    TextMeshProUGUI speedValueText;
    TextMeshProUGUI thresholdLabel;
    TextMeshProUGUI unitText;
    RectTransform rootRect;
    LayoutElement layoutElement;
    RectTransform barFillRect;
    RectTransform thresholdMarkerRect;
    RectTransform thresholdLabelRect;
    int displayedSpeedKmh = int.MinValue;
    bool displayedBreakthroughState;

    public static SpeedUI CreateHud(Transform parent)
    {
        GameObject hudObject = new GameObject(
            "SpeedUI",
            typeof(RectTransform),
            typeof(CanvasGroup),
            typeof(LayoutElement)
        );
        hudObject.transform.SetParent(parent, false);
        return hudObject.AddComponent<SpeedUI>();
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

    public void ApplyLayout(float width, float height)
    {
        float layoutScale = ResolveLayoutScale(width, height);

        if (rootRect != null)
        {
            rootRect.sizeDelta = new Vector2(width, height);
        }

        if (layoutElement != null)
        {
            layoutElement.minWidth = width;
            layoutElement.preferredWidth = width;
            layoutElement.minHeight = height;
            layoutElement.preferredHeight = height;
        }

        if (thresholdMarkerRect != null)
        {
            thresholdMarkerRect.sizeDelta = new Vector2(4f * layoutScale, 14f * layoutScale);
        }

        if (thresholdLabelRect != null)
        {
            thresholdLabelRect.sizeDelta = new Vector2(58f * layoutScale, 18f * layoutScale);
        }

        SetFontSize(speedValueText, 56f, layoutScale);
        SetFontSize(unitText, 22f, layoutScale);
        SetFontSize(thresholdLabel, 12f, layoutScale);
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

    void BuildVisuals()
    {
        rootRect = GetComponent<RectTransform>();
        rootRect.anchorMin = new Vector2(0.5f, 0.5f);
        rootRect.anchorMax = new Vector2(0.5f, 0.5f);
        rootRect.pivot = new Vector2(0.5f, 0.5f);

        layoutElement = GetComponent<LayoutElement>();
        if (layoutElement == null)
        {
            layoutElement = gameObject.AddComponent<LayoutElement>();
        }

        CanvasGroup canvasGroup = GetComponent<CanvasGroup>();
        if (canvasGroup == null)
        {
            canvasGroup = gameObject.AddComponent<CanvasGroup>();
        }

        canvasGroup.interactable = false;
        canvasGroup.blocksRaycasts = false;

        Image background = CreateImage(transform, "Background", new Color(0f, 0f, 0f, 0.48f));
        RectTransform backgroundRect = background.GetComponent<RectTransform>();
        Stretch(backgroundRect);

        speedValueText = CreateText(transform, "SpeedValue", "0", 56f, FontStyles.Bold);
        RectTransform valueRect = speedValueText.GetComponent<RectTransform>();
        valueRect.anchorMin = new Vector2(0f, 0.42f);
        valueRect.anchorMax = new Vector2(1f, 1f);
        valueRect.offsetMin = Vector2.zero;
        valueRect.offsetMax = Vector2.zero;

        unitText = CreateText(transform, "SpeedUnit", "km/h", 22f, FontStyles.Normal);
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

        ApplyLayout(PreferredWidth, PreferredHeight);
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

        float requiredSpeedKmh = shockwaveState != null ? shockwaveState.RequiredSpeedKmh : 100f;
        float maxSpeedKmh = shockwaveState != null ? shockwaveState.MaxShockwaveSpeedKmh : DefaultDisplayMaxSpeedKmh;
        maxSpeedKmh = Mathf.Max(1f, maxSpeedKmh);

        float fill = Mathf.Clamp01(speedKmh / maxSpeedKmh);
        float marker = Mathf.Clamp01(requiredSpeedKmh / maxSpeedKmh);
        bool canBreakThrough = speedKmh >= requiredSpeedKmh;

        barFillRect.anchorMax = new Vector2(fill, 1f);
        thresholdMarkerRect.anchorMin = new Vector2(marker, 0f);
        thresholdMarkerRect.anchorMax = new Vector2(marker, 1f);

        float labelPosition = Mathf.Clamp(marker, 0.18f, 0.82f);
        thresholdLabelRect.anchorMin = new Vector2(labelPosition, 0.01f);
        thresholdLabelRect.anchorMax = new Vector2(labelPosition, 0.11f);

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

    static void Stretch(RectTransform rectTransform)
    {
        rectTransform.anchorMin = Vector2.zero;
        rectTransform.anchorMax = Vector2.one;
        rectTransform.offsetMin = Vector2.zero;
        rectTransform.offsetMax = Vector2.zero;
    }

    float ResolveLayoutScale(float width, float height)
    {
        float widthScale = width / PreferredWidth;
        float heightScale = height / PreferredHeight;
        return Mathf.Max(0.75f, Mathf.Min(widthScale, heightScale));
    }

    static void SetFontSize(TextMeshProUGUI textMesh, float baseSize, float scale)
    {
        if (textMesh == null)
        {
            return;
        }

        float fontSize = baseSize * scale;
        textMesh.fontSize = fontSize;
        textMesh.fontSizeMax = fontSize;
        textMesh.fontSizeMin = Mathf.Max(8f, fontSize * 0.45f);
    }
}
