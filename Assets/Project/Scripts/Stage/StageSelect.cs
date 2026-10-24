using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class StageSelect : MonoBehaviour
{
    public const string SelectedStageKey = "SelectedStageScene";

    [SerializeField] string gameSceneName = "Game";
    //koko iro
    [SerializeField] Color selectedFrameColor = new Color(1f, 0.82f, 0.2f, 1f);
    [SerializeField] float selectedFramePadding = 4f;
    [SerializeField] Material lockedStageMaterial;
    [SerializeField, Min(0f)] float stageLoadFadeDuration = 0.6f;

    bool isTransitioning;

    //StageButtonタグの付いたボタンだけに、選択中が分かるように薄い枠表示を追加する
    void Start()
    {
        Button firstStageButton = null;

        foreach (GameObject buttonObject in GameObject.FindGameObjectsWithTag("StageButton"))
        {
            Button button = buttonObject.GetComponent<Button>();
            if (button == null)
            {
                continue;
            }

            StageSelectButtonFrame frame = button.GetComponent<StageSelectButtonFrame>();
            if (frame == null)
            {
                frame = button.gameObject.AddComponent<StageSelectButtonFrame>();
            }

            frame.Initialize(selectedFrameColor, selectedFramePadding);

            StageSelectLabelScale labelScale = button.GetComponent<StageSelectLabelScale>();

            if (labelScale == null)
            {
                labelScale = button.gameObject.AddComponent<StageSelectLabelScale>();
            }

            StageLockedVisual lockedVisual = button.GetComponent<StageLockedVisual>();
            if (lockedVisual == null)
            {
                lockedVisual = button.gameObject.AddComponent<StageLockedVisual>();
            }

            lockedVisual.Initialize(ResolveStageId(buttonObject.name), lockedStageMaterial);
            firstStageButton ??= button;
        }

        if (EventSystem.current != null && EventSystem.current.currentSelectedGameObject == null && firstStageButton != null)
        {
            EventSystem.current.SetSelectedGameObject(firstStageButton.gameObject);
        }
    }

    public void SelectStage(string stageSceneName)
    {
        if (isTransitioning)
        {
            return;
        }

        if (string.IsNullOrEmpty(stageSceneName))
        {
            Debug.LogWarning("Stage scene name is empty.");
            return;
        }

        if (!StageProgressStorage.IsUnlocked(stageSceneName))
        {
            SoundManager.Instance?.PlaySe(SoundCueType.UiMiss);
            Debug.Log($"Stage is locked and cannot be selected: {stageSceneName}");
            return;
        }

        PlayerPrefs.SetString(SelectedStageKey, stageSceneName);
        PlayerPrefs.Save();
        SoundManager.Instance?.PlaySe(SoundCueType.UiDecision);
        StartCoroutine(LoadStageRoutine());
    }

    void Update()
    {
        if (isTransitioning) return;

        if (SettingsMenuView.Current == null &&
            UIControlManager.Instance != null &&
            UIControlManager.Instance.IsMenuTriggered())
        {
            SettingsMenuView.Open(null, null);
            return;
        }

        if (SettingsMenuView.Current != null) return;

        if (UIControlManager.Instance.IsConfirmTriggered())
        {
            var selected = EventSystem.current?.currentSelectedGameObject;
            var button = selected?.GetComponent<Button>();
            if (button != null)
            {
                button.onClick.Invoke();
            }
        }
    }

    IEnumerator LoadStageRoutine()
    {
        isTransitioning = true;

        yield return SceneLoadFade.FadeIn(stageLoadFadeDuration);

        SceneManager.LoadScene(gameSceneName);
    }

    static string ResolveStageId(string buttonName)
    {
        if (string.IsNullOrEmpty(buttonName))
        {
            return string.Empty;
        }

        for (int i = 0; i < buttonName.Length; i++)
        {
            if (char.IsDigit(buttonName[i]))
            {
                int digitStart = i;
                int digitEnd = i + 1;
                while (digitEnd < buttonName.Length && char.IsDigit(buttonName[digitEnd]))
                {
                    digitEnd++;
                }

                return "Stage_" + buttonName.Substring(digitStart, digitEnd - digitStart);
            }
        }

        return buttonName;
    }
}

public class StageLockedVisual : MonoBehaviour
{
    Image targetImage;
    string stageId;
    Material defaultMaterial;
    Material lockedMaterial;

    public void Initialize(string stageId, Material lockedMaterial)
    {
        this.stageId = stageId;
        this.lockedMaterial = lockedMaterial;

        targetImage = GetComponent<Image>();
        if (targetImage != null)
        {
            defaultMaterial = targetImage.material;
        }

        Refresh();
    }

    void OnEnable()
    {
        if (!string.IsNullOrEmpty(stageId))
        {
            Refresh();
        }
    }

    public void Refresh()
    {
        if (targetImage == null)
        {
            return;
        }

        targetImage.material = StageProgressStorage.IsUnlocked(stageId)
            ? defaultMaterial
            : lockedMaterial;
    }
}

public static class SceneLoadFade
{
    public static IEnumerator FadeIn(float duration)
    {
        float fadeDuration = Mathf.Max(0f, duration);
        FadeStart existingFade = Object.FindFirstObjectByType<FadeStart>(FindObjectsInactive.Include);
        if (existingFade != null)
        {
            existingFade.ShowFadeIn(fadeDuration);
            if (fadeDuration > 0f)
            {
                yield return new WaitForSecondsRealtime(fadeDuration);
            }

            yield break;
        }

        CanvasGroup fallbackFade = CreateFallbackFade();
        float elapsedTime = 0f;

        while (elapsedTime < fadeDuration)
        {
            elapsedTime += Time.unscaledDeltaTime;
            fallbackFade.alpha = Mathf.Clamp01(elapsedTime / fadeDuration);
            yield return null;
        }

        fallbackFade.alpha = 1f;
    }

    static CanvasGroup CreateFallbackFade()
    {
        GameObject canvasObject = new GameObject(
            "SceneLoadFadeCanvas",
            typeof(RectTransform),
            typeof(Canvas),
            typeof(CanvasScaler),
            typeof(GraphicRaycaster)
        );

        Canvas canvas = canvasObject.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = short.MaxValue;

        CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1280f, 720f);

        GameObject fadeObject = new GameObject(
            "Fade",
            typeof(RectTransform),
            typeof(CanvasRenderer),
            typeof(Image),
            typeof(CanvasGroup)
        );

        RectTransform fadeRect = fadeObject.GetComponent<RectTransform>();
        fadeRect.SetParent(canvasObject.transform, false);
        fadeRect.anchorMin = Vector2.zero;
        fadeRect.anchorMax = Vector2.one;
        fadeRect.offsetMin = Vector2.zero;
        fadeRect.offsetMax = Vector2.zero;

        Image fadeImage = fadeObject.GetComponent<Image>();
        fadeImage.color = Color.black;
        fadeImage.raycastTarget = true;

        CanvasGroup canvasGroup = fadeObject.GetComponent<CanvasGroup>();
        canvasGroup.alpha = 0f;
        canvasGroup.interactable = false;
        canvasGroup.blocksRaycasts = true;

        return canvasGroup;
    }
}

//ボタンが選択中またはマウスホバー中のときに表示する枠を管理する
public class StageSelectButtonFrame : MonoBehaviour, ISelectHandler, IDeselectHandler, IPointerEnterHandler, IPointerExitHandler
{
    RectTransform frameRoot;
    bool isSelected;
    bool isPointerInside;


    public void Initialize(Color frameColor, float padding)
    {
        //ボタンと同じ画像を使って、UIの角に沿った薄い枠を作る
        CreateOrUpdateFrame(frameColor, padding);
        UpdateFrameVisibility();
    }

    public void OnSelect(BaseEventData eventData)
    {
        isSelected = true;
        UpdateFrameVisibility();
    }

    public void OnDeselect(BaseEventData eventData)
    {
        isSelected = false;
        isPointerInside = false;
        UpdateFrameVisibility();
    }

    public void OnPointerEnter(PointerEventData eventData)
    {

        //マウスを乗せたボタンをEventSystem上でも選択状態にする
        isPointerInside = true;

        if (EventSystem.current != null)
        {
            EventSystem.current.SetSelectedGameObject(gameObject);
        }

        UpdateFrameVisibility();
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        isPointerInside = false;
        UpdateFrameVisibility();
    }

    void OnDisable()
    {
        isSelected = false;
        isPointerInside = false;
        UpdateFrameVisibility();
    }

    void CreateOrUpdateFrame(Color frameColor, float padding)
    {
        if (frameRoot == null)
        {
            Transform existingFrame = transform.Find("SelectedFrame");

            if (existingFrame != null)
            {
                frameRoot = existingFrame as RectTransform;
            }
            else
            {
                GameObject frameObject = new GameObject(
                    "SelectedFrame",
                    typeof(RectTransform)
                );

                frameRoot = frameObject.GetComponent<RectTransform>();
                frameRoot.SetParent(transform, false);
                frameRoot.SetAsLastSibling();
            }
        }

        frameRoot.anchorMin = Vector2.zero;
        frameRoot.anchorMax = Vector2.one;
        frameRoot.pivot = new Vector2(0.5f, 0.5f);
        frameRoot.offsetMin = new Vector2(-padding, -padding);
        frameRoot.offsetMax = new Vector2(padding, padding);
        frameRoot.localScale = Vector3.one;

        // 以前作った全面表示のImageがあれば無効化
        Image oldFrameImage = frameRoot.GetComponent<Image>();

        if (oldFrameImage != null)
        {
            oldFrameImage.enabled = false;
        }

        float thickness = 20f;

        CreateFrameLine(
            "Top",
            frameColor,
            new Vector2(0f, 1f),
            new Vector2(1f, 1f),
            new Vector2(0f, -thickness),
            Vector2.zero
        );

        CreateFrameLine(
            "Bottom",
            frameColor,
            Vector2.zero,
            new Vector2(1f, 0f),
            Vector2.zero,
            new Vector2(0f, thickness)
        );

        CreateFrameLine(
            "Left",
            frameColor,
            Vector2.zero,
            new Vector2(0f, 1f),
            Vector2.zero,
            new Vector2(thickness, 0f)
        );

        CreateFrameLine(
            "Right",
            frameColor,
            new Vector2(1f, 0f),
            Vector2.one,
            new Vector2(-thickness, 0f),
            Vector2.zero
        );
    }

    void CreateFrameLine(
        string lineName,
        Color lineColor,
        Vector2 anchorMin,
        Vector2 anchorMax,
        Vector2 offsetMin,
        Vector2 offsetMax)
    {
        Transform existingLine = frameRoot.Find(lineName);
        RectTransform lineRect;
        Image lineImage;

        if (existingLine == null)
        {
            GameObject lineObject = new GameObject(
                lineName,
                typeof(RectTransform),
                typeof(CanvasRenderer),
                typeof(Image)
            );

            lineRect = lineObject.GetComponent<RectTransform>();
            lineRect.SetParent(frameRoot, false);
            lineImage = lineObject.GetComponent<Image>();
        }
        else
        {
            lineRect = existingLine.GetComponent<RectTransform>();
            lineImage = existingLine.GetComponent<Image>();
        }

        lineRect.anchorMin = anchorMin;
        lineRect.anchorMax = anchorMax;
        lineRect.offsetMin = offsetMin;
        lineRect.offsetMax = offsetMax;
        lineRect.localScale = Vector3.one;

        lineImage.color = lineColor;
        lineImage.raycastTarget = false;
    }

    //選択中かホバー中のときだけ枠を表示する
    void UpdateFrameVisibility()
    {
        if (frameRoot != null)
        {
            frameRoot.gameObject.SetActive(isSelected || isPointerInside);
        }
    }
}



public class StageSelectLabelScale : MonoBehaviour,
    ISelectHandler, IDeselectHandler,
    IPointerEnterHandler, IPointerExitHandler
{
    [Header("呼吸アニメーション")]
    [SerializeField, Min(1f)] float minScale = 1.1f;
    [SerializeField, Min(1f)] float maxScale = 1.15f;
    [SerializeField, Min(0.1f)] float breathingSpeed = 15f;

    RectTransform labelRect;
    Vector3 originalScale;
    bool isSelected;
    bool isPointerInside;
    float breathingTime;

    void Awake()
    {
        Transform label = transform.Find("Label");

        if (label == null)
        {
            Debug.LogWarning($"{name}: Label が見つかりません。");
            enabled = false;
            return;
        }

        labelRect = label.GetComponent<RectTransform>();

        if (labelRect != null)
            originalScale = labelRect.localScale;
    }

    public void OnSelect(BaseEventData eventData)
    {
        isSelected = true;
        breathingTime = 0f;
    }

    public void OnDeselect(BaseEventData eventData)
    {
        isSelected = false;
        isPointerInside = false;
        RestoreScale();
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        isPointerInside = true;
        breathingTime = 0f;
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        isPointerInside = false;

        if (!isSelected)
            RestoreScale();
    }

    void Update()
    {
        if (labelRect == null) return;

        if (!isSelected && !isPointerInside)
        {
            RestoreScale();
            return;
        }

        breathingTime += Time.unscaledDeltaTime * breathingSpeed;

        float t = (Mathf.Sin(breathingTime) + 1f) * 0.5f;
        float scale = Mathf.Lerp(minScale, maxScale, t);

        labelRect.localScale = originalScale * scale;
    }

    void OnDisable()
    {
        isSelected = false;
        isPointerInside = false;
        RestoreScale();
    }

    void RestoreScale()
    {
        if (labelRect != null)
            labelRect.localScale = originalScale;
    }
}
