using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class StageSelect : MonoBehaviour
{
    private FadeStart _fadeInGame = null;
    public const string SelectedStageKey = "SelectedStageScene";

    [SerializeField] string gameSceneName = "Game";
    //koko iro
    [SerializeField] Color selectedFrameColor = new Color(1f, 0.82f, 0.2f, 1f);
    [SerializeField] float selectedFramePadding = 4f;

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
            firstStageButton ??= button;
        }

        if (EventSystem.current != null && EventSystem.current.currentSelectedGameObject == null && firstStageButton != null)
        {
            EventSystem.current.SetSelectedGameObject(firstStageButton.gameObject);
        }
    }
    public void SelectStage(string stageSceneName)
    {
        if (string.IsNullOrEmpty(stageSceneName))
        {
            Debug.LogWarning("Stage scene name is empty.");
            return;
        }

        if (!StageProgressStorage.IsUnlocked(stageSceneName))
        {
            Debug.Log($"Stage is locked and cannot be selected: {stageSceneName}");
            return;
        }

        PlayerPrefs.SetString(SelectedStageKey, stageSceneName);
        PlayerPrefs.Save();
        SceneManager.LoadScene(gameSceneName);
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

        float thickness = 2f;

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
