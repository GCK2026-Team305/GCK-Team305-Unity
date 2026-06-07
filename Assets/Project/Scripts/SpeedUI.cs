using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class SpeedUI : MonoBehaviour
{
    const float KilometersPerHourPerMeterPerSecond = 3.6f;

    BikeController controller;
    TextMeshProUGUI speedValueText;
    int displayedSpeedKmh = int.MinValue;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void CreateAfterSceneLoad()
    {
        if (FindFirstObjectByType<SpeedUI>() != null)
        {
            return;
        }

        BikeController bikeController = FindFirstObjectByType<BikeController>();
        if (bikeController == null)
        {
            return;
        }

        Canvas canvas = FindHudCanvas();
        if (canvas == null)
        {
            canvas = CreateFallbackCanvas();
        }

        SpeedUI speedUI = CreateHud(canvas.transform);
        speedUI.SetController(bikeController);
    }

    public void SetController(BikeController bikeController)
    {
        controller = bikeController;
        UpdateSpeedText(true);
    }

    void Awake()
    {
        BuildVisuals();
    }

    void Update()
    {
        if (controller == null)
        {
            controller = FindFirstObjectByType<BikeController>();
            if (controller == null)
            {
                return;
            }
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
        root.sizeDelta = new Vector2(170f, 92f);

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
        valueRect.anchorMin = new Vector2(0f, 0.28f);
        valueRect.anchorMax = new Vector2(1f, 1f);
        valueRect.offsetMin = Vector2.zero;
        valueRect.offsetMax = Vector2.zero;

        TextMeshProUGUI unitText = CreateText(transform, "SpeedUnit", "km/h", 22f, FontStyles.Normal);
        RectTransform unitRect = unitText.GetComponent<RectTransform>();
        unitRect.anchorMin = new Vector2(0f, 0f);
        unitRect.anchorMax = new Vector2(1f, 0.35f);
        unitRect.offsetMin = Vector2.zero;
        unitRect.offsetMax = Vector2.zero;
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

        float speedMps = controller != null ? controller.CurrentSpeedMps : 0f;
        int speedKmh = Mathf.Max(0, Mathf.RoundToInt(speedMps * KilometersPerHourPerMeterPerSecond));
        if (!force && speedKmh == displayedSpeedKmh)
        {
            return;
        }

        displayedSpeedKmh = speedKmh;
        speedValueText.text = speedKmh.ToString();
    }
}
