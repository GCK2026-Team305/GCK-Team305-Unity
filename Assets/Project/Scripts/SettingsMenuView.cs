using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

[RequireComponent(typeof(SettingsMenuInput))]
public sealed class SettingsMenuView : MonoBehaviour
{
    public const string ResourcePath = "UI/settings_menu";
    public static SettingsMenuView Current { get; private set; }
    public static int LastClosedFrame { get; private set; } = -1;
    [SerializeField] Slider _quality;
    [SerializeField] Slider _bgm;
    [SerializeField] Slider _se;
    [SerializeField] Text[] _qualityLabels;
    [SerializeField] Text _bgmValue;
    [SerializeField] Text _seValue;
    [SerializeField] Button _reset;
    [SerializeField] Button _back;
    CanvasGroup _owner;
    GameObject _returnSelection;
    bool _ownerInteractable;
    bool _ownerBlocksRaycasts;
    float _ownerAlpha;
    Action _onClosed;
    int _openedFrame;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() { Current = null; LastClosedFrame = -1; }

    public static void Open(CanvasGroup owner, GameObject returnSelection, bool hideOwner = false, Action onClosed = null)
    {
        if (Current != null || LastClosedFrame == Time.frameCount) return;
        var prefab = Resources.Load<SettingsMenuView>(ResourcePath);
        if (prefab == null || SoundManager.Instance == null || GraphicsQualitySettings.Instance == null)
        {
            Debug.LogError("Settings menu requires its prefab, SoundManager and GraphicsQualitySettings.");
            return;
        }
        Current = Instantiate(prefab);
        Current._owner = owner;
        Current._returnSelection = returnSelection;
        Current._onClosed = onClosed;
        Current._openedFrame = Time.frameCount;
        if (owner != null)
        {
            Current._ownerInteractable = owner.interactable;
            Current._ownerBlocksRaycasts = owner.blocksRaycasts;
            Current._ownerAlpha = owner.alpha;
            owner.interactable = false;
            owner.blocksRaycasts = false;
            if (hideOwner) owner.alpha = 0f;
        }
        Current.gameObject.SetActive(true);
        Current.Refresh();
        EventSystem.current?.SetSelectedGameObject(Current._quality.gameObject);
        SoundManager.Instance.RegisterUiRoot(Current.gameObject);
    }

    void Awake()
    {
        var font = JapaneseHudFont.GetOrCreate();
        // foreach (var label in GetComponentsInChildren<Text>(true)) label.font = font;

        foreach (var selectable in GetComponentsInChildren<Selectable>(true))
        {
            if (selectable.GetComponent<SettingsFocusScale>() == null)
                selectable.gameObject.AddComponent<SettingsFocusScale>();
        }
    }

    void OnEnable()
    {
        _quality.onValueChanged.AddListener(ChangeQuality);
        _bgm.onValueChanged.AddListener(ChangeBgm);
        _se.onValueChanged.AddListener(ChangeSe);
        _reset.onClick.AddListener(ResetSettings);
        _back.onClick.AddListener(Close);
    }

    void OnDisable()
    {
        _quality.onValueChanged.RemoveListener(ChangeQuality);
        _bgm.onValueChanged.RemoveListener(ChangeBgm);
        _se.onValueChanged.RemoveListener(ChangeSe);
        _reset.onClick.RemoveListener(ResetSettings);
        _back.onClick.RemoveListener(Close);
        ReleaseOwner();
    }

    void Update()
    {
        if (Time.frameCount == _openedFrame) return;
        if (EventSystem.current != null && EventSystem.current.currentSelectedGameObject == null)
            EventSystem.current.SetSelectedGameObject(_quality.gameObject);
        if ((Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame) ||
            (UIControlManager.Instance == null && Gamepad.current != null && Gamepad.current.buttonSouth.wasPressedThisFrame) ||
            (UIControlManager.Instance != null && UIControlManager.Instance.IsCancelTriggered())) Close();
    }

    void ChangeQuality(float value) { GraphicsQualitySettings.Instance.SetQuality(Mathf.RoundToInt(value)); Refresh(); }

    void ChangeBgm(float value)
    {
        SoundManager.Instance.SetBgmVolume(SliderToVolume(value));
        Refresh();
    }

    void ChangeSe(float value)
    {
        SoundManager.Instance.SetSeVolume(SliderToVolume(value));

        if (SoundManager.Instance.SeVolume > 0f)
            SoundManager.Instance.PlaySe(SoundCueType.UiSelect);

        Refresh();
    }
    private static float SliderToVolume(float value)
    {
        float slider = Mathf.Clamp01(value / 20f);

        if (slider <= 0.8f)
            return slider * (0.3f / 0.8f);

        return 0.3f + (slider - 0.8f);
    }

    private static float VolumeToSlider(float volume)
    {
        float v = Mathf.Clamp(volume, 0f, 0.5f);

        if (v <= 0.3f)
            return v / 0.3f * 0.8f * 20f;

        return (0.8f + (v - 0.3f)) * 20f;
    }

    public void ResetSettings()
    {
        GraphicsQualitySettings.Instance.SetQuality(GraphicsQualitySettings.DefaultQuality);
        SoundManager.Instance.ResetVolumeSettings();
        Refresh();
    }

    void Refresh()
    {
        int quality = GraphicsQualitySettings.Instance.Quality;
        _quality.SetValueWithoutNotify(quality);
        _bgm.SetValueWithoutNotify(Mathf.RoundToInt(VolumeToSlider(SoundManager.Instance.BgmVolume)));
        _se.SetValueWithoutNotify(Mathf.RoundToInt(VolumeToSlider(SoundManager.Instance.SeVolume)));
        for (int i = 0; i < _qualityLabels.Length; i++)
            _qualityLabels[i].color = i == quality ? Color.white : new Color(0.66f, 0.54f, 0.43f);
        _bgmValue.text = SoundManager.Instance.BgmVolume == 0 ? "ミュート" : $"{Mathf.RoundToInt(_bgm.value / 20f * 100f)}%";
        _seValue.text = SoundManager.Instance.SeVolume == 0 ? "ミュート" : $"{Mathf.RoundToInt(_se.value / 20f * 100f)}%";
    }

    public void Close()
    {
        if (Current != this) return;
        ReleaseOwner();
        Destroy(gameObject);
    }

    void ReleaseOwner()
    {
        if (Current != this) return;
        Current = null;
        LastClosedFrame = Time.frameCount;
        if (_owner != null)
        {
            _owner.interactable = _ownerInteractable;
            _owner.blocksRaycasts = _ownerBlocksRaycasts;
            _owner.alpha = _ownerAlpha;
        }
        if (_returnSelection != null && _returnSelection.activeInHierarchy)
            EventSystem.current?.SetSelectedGameObject(_returnSelection);
        _onClosed?.Invoke();
        _onClosed = null;
    }
}


public class SettingsFocusScale : MonoBehaviour,
    ISelectHandler, IDeselectHandler,
    IPointerEnterHandler, IPointerExitHandler
{
    [Header("呼吸アニメーション")]
    [SerializeField, Min(1f)] float minScale = 1.1f;
    [SerializeField, Min(1f)] float maxScale = 1.15f;
    [SerializeField, Min(0.1f)] float breathingSpeed = 15f;

    RectTransform target;
    Vector3 originalScale;
    bool isSelected;
    bool isPointerInside;
    float breathingTime;

    void Awake()
    {
        var slider = GetComponent<Slider>();

        // スライダーはつまみだけ、それ以外は対象自身
        target = slider != null && slider.handleRect != null
            ? slider.handleRect
            : GetComponent<RectTransform>();

        if (target != null)
            originalScale = target.localScale;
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
        if (target == null) return;

        if (!isSelected && !isPointerInside)
        {
            RestoreScale();
            return;
        }

        breathingTime += Time.unscaledDeltaTime * breathingSpeed;

        float t = (Mathf.Sin(breathingTime) + 1f) * 0.5f;
        float scale = Mathf.Lerp(minScale, maxScale, t);

        target.localScale = originalScale * scale;
    }

    void OnDisable()
    {
        isSelected = false;
        isPointerInside = false;
        RestoreScale();
    }

    void RestoreScale()
    {
        if (target != null)
            target.localScale = originalScale;
    }
}
