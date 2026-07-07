using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class EnemySensorUI : MonoBehaviour
{
    const float PreferredWidth = 240f;
    const float PreferredHeight = 140f;

    [SerializeField] EnemyProximitySensor sensor;
    [SerializeField] AudioClip dangerAudioClip;
    [SerializeField, Min(0.1f)] float dangerAudioCooldown = 1f;

    readonly Color noneColor = new Color(0.62f, 0.66f, 0.72f, 1f);
    readonly Color safeColor = new Color(0.18f, 0.9f, 0.42f, 1f);
    readonly Color cautionColor = new Color(1f, 0.82f, 0.18f, 1f);
    readonly Color dangerColor = new Color(1f, 0.22f, 0.16f, 1f);

    TextMeshProUGUI distanceText;
    TextMeshProUGUI statusText;
    TextMeshProUGUI titleText;
    RectTransform rootRect;
    LayoutElement layoutElement;
    Image backgroundImage;
    Image gaugeFillImage;
    RectTransform gaugeFillRect;
    Image[] edgeImages;
    AudioSource audioSource;
    EnemyProximityLevel displayedLevel = (EnemyProximityLevel)(-1);
    int displayedDistance = int.MinValue;
    bool displayedHasTarget;
    float lastDangerAudioTime = -999f;

    public static EnemySensorUI CreateHud(Transform parent)
    {
        GameObject hudObject = new GameObject(
            "EnemySensorUI",
            typeof(RectTransform),
            typeof(CanvasGroup),
            typeof(LayoutElement)
        );
        hudObject.transform.SetParent(parent, false);
        return hudObject.AddComponent<EnemySensorUI>();
    }

    public void SetSensor(EnemyProximitySensor proximitySensor)
    {
        sensor = proximitySensor;
        UpdateVisuals(true);
    }

    public void SetDangerAudioClip(AudioClip clip)
    {
        dangerAudioClip = clip;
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

        SetFontSize(titleText, 16f, layoutScale);
        SetFontSize(distanceText, 40f, layoutScale);
        SetFontSize(statusText, 14f, layoutScale);
    }

    void Awake()
    {
        BuildVisuals();
    }

    void Update()
    {
        ResolveSensor();
        UpdateVisuals(false);
    }

    void BuildVisuals()
    {
        rootRect = GetComponent<RectTransform>();
        rootRect.anchorMin = new Vector2(0.5f, 0.5f);
        rootRect.anchorMax = new Vector2(0.5f, 0.5f);
        rootRect.pivot = new Vector2(0.5f, 0.5f);

        layoutElement = GetComponent<LayoutElement>();

        CanvasGroup canvasGroup = GetComponent<CanvasGroup>();
        canvasGroup.interactable = false;
        canvasGroup.blocksRaycasts = false;

        backgroundImage = CreateImage(transform, "Background", new Color(0f, 0f, 0f, 0.52f));
        RectTransform backgroundRect = backgroundImage.GetComponent<RectTransform>();
        Stretch(backgroundRect);

        titleText = CreateText(transform, "Title", "ENEMY SENSOR", 16f, FontStyles.Bold);
        RectTransform titleRect = titleText.GetComponent<RectTransform>();
        titleRect.anchorMin = new Vector2(0.08f, 0.75f);
        titleRect.anchorMax = new Vector2(0.92f, 0.96f);
        titleRect.offsetMin = Vector2.zero;
        titleRect.offsetMax = Vector2.zero;
        titleText.alignment = TextAlignmentOptions.Left;

        distanceText = CreateText(transform, "Distance", "--- m", 40f, FontStyles.Bold);
        RectTransform distanceRect = distanceText.GetComponent<RectTransform>();
        distanceRect.anchorMin = new Vector2(0.08f, 0.34f);
        distanceRect.anchorMax = new Vector2(0.92f, 0.76f);
        distanceRect.offsetMin = Vector2.zero;
        distanceRect.offsetMax = Vector2.zero;

        Image gaugeBackground = CreateImage(transform, "ProximityGaugeBackground", new Color(1f, 1f, 1f, 0.18f));
        RectTransform gaugeRect = gaugeBackground.GetComponent<RectTransform>();
        gaugeRect.anchorMin = new Vector2(0.08f, 0.22f);
        gaugeRect.anchorMax = new Vector2(0.92f, 0.29f);
        gaugeRect.offsetMin = Vector2.zero;
        gaugeRect.offsetMax = Vector2.zero;

        Image gaugeFill = CreateImage(gaugeBackground.transform, "ProximityGaugeFill", safeColor);
        gaugeFillImage = gaugeFill;
        gaugeFillRect = gaugeFill.GetComponent<RectTransform>();
        gaugeFillRect.anchorMin = Vector2.zero;
        gaugeFillRect.anchorMax = new Vector2(0f, 1f);
        gaugeFillRect.offsetMin = Vector2.zero;
        gaugeFillRect.offsetMax = Vector2.zero;

        statusText = CreateText(transform, "Status", "NO TARGET", 14f, FontStyles.Bold);
        RectTransform statusRect = statusText.GetComponent<RectTransform>();
        statusRect.anchorMin = new Vector2(0.08f, 0.04f);
        statusRect.anchorMax = new Vector2(0.92f, 0.21f);
        statusRect.offsetMin = Vector2.zero;
        statusRect.offsetMax = Vector2.zero;
        statusText.alignment = TextAlignmentOptions.Left;

        CreateEdgeOverlay();
        ApplyLayout(PreferredWidth, PreferredHeight);
    }

    void CreateEdgeOverlay()
    {
        Canvas canvas = GetComponentInParent<Canvas>();
        if (canvas == null)
        {
            edgeImages = new Image[0];
            return;
        }

        Transform existing = canvas.transform.Find("EnemyDangerScreenEdge");
        GameObject overlayObject = existing != null
            ? existing.gameObject
            : new GameObject("EnemyDangerScreenEdge", typeof(RectTransform), typeof(CanvasGroup));

        overlayObject.transform.SetParent(canvas.transform, false);
        overlayObject.transform.SetAsFirstSibling();

        RectTransform overlayRect = overlayObject.GetComponent<RectTransform>();
        Stretch(overlayRect);

        CanvasGroup overlayGroup = overlayObject.GetComponent<CanvasGroup>();
        overlayGroup.interactable = false;
        overlayGroup.blocksRaycasts = false;

        if (existing != null)
        {
            edgeImages = overlayObject.GetComponentsInChildren<Image>(true);
            return;
        }

        edgeImages = new Image[4];
        edgeImages[0] = CreateEdge(overlayObject.transform, "Top", new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, 18f));
        edgeImages[1] = CreateEdge(overlayObject.transform, "Bottom", Vector2.zero, new Vector2(1f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 18f));
        edgeImages[2] = CreateEdge(overlayObject.transform, "Left", Vector2.zero, new Vector2(0f, 1f), new Vector2(0f, 0.5f), new Vector2(18f, 0f));
        edgeImages[3] = CreateEdge(overlayObject.transform, "Right", new Vector2(1f, 0f), Vector2.one, new Vector2(1f, 0.5f), new Vector2(18f, 0f));
    }

    Image CreateEdge(Transform parent, string name, Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 sizeDelta)
    {
        Image edge = CreateImage(parent, name, Color.clear);
        RectTransform rect = edge.GetComponent<RectTransform>();
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.pivot = pivot;
        rect.sizeDelta = sizeDelta;
        rect.anchoredPosition = Vector2.zero;
        return edge;
    }

    void ResolveSensor()
    {
        if (sensor == null)
        {
            sensor = GetComponentInParent<EnemyProximitySensor>();
        }

        if (sensor == null)
        {
            sensor = FindFirstObjectByType<EnemyProximitySensor>();
        }
    }

    void UpdateVisuals(bool force)
    {
        EnemyProximityLevel level = sensor != null ? sensor.CurrentLevel : EnemyProximityLevel.None;
        bool hasTarget = sensor != null && sensor.HasTarget;
        int roundedDistance = hasTarget ? Mathf.Max(0, Mathf.RoundToInt(sensor.CurrentDistanceMeters)) : -1;
        bool changed = force ||
            level != displayedLevel ||
            hasTarget != displayedHasTarget ||
            roundedDistance != displayedDistance;

        if (changed)
        {
            displayedLevel = level;
            displayedHasTarget = hasTarget;
            displayedDistance = roundedDistance;

            distanceText.text = hasTarget ? $"{roundedDistance} m" : "--- m";
            statusText.text = ResolveStatusText(level);
        }

        float fill = hasTarget ? sensor.ProximityRatio : 0f;
        gaugeFillRect.anchorMax = new Vector2(fill, 1f);

        Color levelColor = ResolveColor(level);
        float dangerPulse = level == EnemyProximityLevel.Danger
            ? Mathf.Lerp(0.55f, 1f, (Mathf.Sin(Time.unscaledTime * 8f) + 1f) * 0.5f)
            : 1f;

        Color pulsedColor = new Color(levelColor.r, levelColor.g, levelColor.b, levelColor.a * dangerPulse);
        gaugeFillImage.color = pulsedColor;
        statusText.color = levelColor;
        backgroundImage.color = level == EnemyProximityLevel.Danger
            ? new Color(0.18f, 0f, 0f, 0.62f)
            : new Color(0f, 0f, 0f, 0.52f);

        UpdateEdgeOverlay(level, dangerPulse);
        TryPlayDangerAudio(level);
    }

    void UpdateEdgeOverlay(EnemyProximityLevel level, float dangerPulse)
    {
        if (edgeImages == null)
        {
            return;
        }

        float alpha = level == EnemyProximityLevel.Danger ? Mathf.Lerp(0.12f, 0.34f, dangerPulse) : 0f;
        Color edgeColor = new Color(dangerColor.r, dangerColor.g, dangerColor.b, alpha);

        for (int i = 0; i < edgeImages.Length; i++)
        {
            if (edgeImages[i] != null)
            {
                edgeImages[i].color = edgeColor;
            }
        }
    }

    void TryPlayDangerAudio(EnemyProximityLevel level)
    {
        if (level != EnemyProximityLevel.Danger || dangerAudioClip == null)
        {
            return;
        }

        if (Time.unscaledTime - lastDangerAudioTime < dangerAudioCooldown)
        {
            return;
        }

        if (audioSource == null)
        {
            audioSource = gameObject.AddComponent<AudioSource>();
            audioSource.playOnAwake = false;
            audioSource.loop = false;
            audioSource.spatialBlend = 0f;
        }

        audioSource.PlayOneShot(dangerAudioClip);
        lastDangerAudioTime = Time.unscaledTime;
    }

    string ResolveStatusText(EnemyProximityLevel level)
    {
        switch (level)
        {
            case EnemyProximityLevel.Safe:
                return "SAFE";
            case EnemyProximityLevel.Caution:
                return "CAUTION";
            case EnemyProximityLevel.Danger:
                return "DANGER";
            default:
                return "NO TARGET";
        }
    }

    Color ResolveColor(EnemyProximityLevel level)
    {
        switch (level)
        {
            case EnemyProximityLevel.Safe:
                return safeColor;
            case EnemyProximityLevel.Caution:
                return cautionColor;
            case EnemyProximityLevel.Danger:
                return dangerColor;
            default:
                return noneColor;
        }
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
        textMesh.fontSizeMin = 10f;
        textMesh.fontSizeMax = fontSize;
        textMesh.raycastTarget = false;
        return textMesh;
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
