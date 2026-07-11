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

        PlayerPrefs.SetString(SelectedStageKey, stageSceneName);
        PlayerPrefs.Save();
        SceneManager.LoadScene(gameSceneName);
    }
}
//ボタンが選択中またはマウスホバー中のときに表示する枠を管理する
public class StageSelectButtonFrame : MonoBehaviour, ISelectHandler, IDeselectHandler, IPointerEnterHandler, IPointerExitHandler
    //StageSelect呼ぶボタンだけを対象にする
    bool CallsSelectStage(Button button)
    {
        if (button == null)
        {
            return false;
        }

        for (int i = 0; i < button.onClick.GetPersistentEventCount(); i++)
        {
            if (button.onClick.GetPersistentTarget(i) == this &&
                button.onClick.GetPersistentMethodName(i) == nameof(SelectStage))
            {
                return true;
            }
        }

        return false;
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
                GameObject frameObject = new GameObject("SelectedFrame", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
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

        Image frameImage = frameRoot.GetComponent<Image>();
        if (frameImage == null)
        {
            frameImage = frameRoot.gameObject.AddComponent<Image>();
        }

        Image buttonImage = GetComponent<Image>();
        if (buttonImage != null)
        {
            frameImage.sprite = buttonImage.sprite;
            frameImage.type = buttonImage.type;
            frameImage.pixelsPerUnitMultiplier = buttonImage.pixelsPerUnitMultiplier;
            frameImage.material = buttonImage.material;
        }

        frameImage.color = frameColor;
        frameImage.raycastTarget = false;
        frameImage.fillCenter = false;
    }
    //選択中かホバー中のときだけ枠を表示する
    void UpdateFrameVisibility()
    {
        if (frameRoot != null)
        {
            frameRoot.gameObject.SetActive(isSelected || isPointerInside);
        }
    }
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
                GameObject frameObject = new GameObject("SelectedFrame", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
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

        Image frameImage = frameRoot.GetComponent<Image>();
        if (frameImage == null)
        {
            frameImage = frameRoot.gameObject.AddComponent<Image>();
        }

        Image buttonImage = GetComponent<Image>();
        if (buttonImage != null)
        {
            frameImage.sprite = buttonImage.sprite;
            frameImage.type = buttonImage.type;
            frameImage.pixelsPerUnitMultiplier = buttonImage.pixelsPerUnitMultiplier;
            frameImage.material = buttonImage.material;
        }

        frameImage.color = frameColor;
        frameImage.raycastTarget = false;
        frameImage.fillCenter = false;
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
