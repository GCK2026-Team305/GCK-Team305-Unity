using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// コントローラー操作向けのテキストメニュー状態管理
/// （TextMeshProの文字色と、ボタン自体の大きさを滑らかに切り替える）
/// </summary>
[RequireComponent(typeof(Selectable))]
public class CommonTextButtonController : MonoBehaviour, ISelectHandler, IDeselectHandler, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler
{
    private Selectable _selectable;
    private bool _isSelected;
    private bool _isPressed;
    private bool _wasInteractable;

    [Header("テキスト設定")]
    [SerializeField] private TextMeshProUGUI _targetText;

    [Header("状態ごとの文字色")]
    [SerializeField] private Color _normalColor = Color.white;
    [SerializeField] private Color _selectedColor = new Color(1f, 0.9f, 0.2f, 1f);
    [SerializeField] private Color _pressedColor = new Color(0.8f, 0.8f, 0.8f, 1f);
    [SerializeField] private Color _disabledColor = new Color(0.4f, 0.4f, 0.4f, 1f);

    [Header("スケール（大きさ）アニメーション設定")]
    [SerializeField] private Transform _targetTransform;
    [SerializeField] private float _normalScaleMulti = 1.0f;   // 通常時の「倍率」
    [SerializeField] private float _selectedScaleMulti = 1.15f; // 選択時の「倍率」
    [SerializeField] private float _pressedScaleMulti = 0.95f;  // 押下時の「倍率」
    [SerializeField] private float _scaleSpeed = 15f;

    private Vector3 _initialScale; // ★追加：配置時に設定されている元の大きさ
    private float _currentAnimScale;
    private float _targetAnimScale;

    private void Awake()
    {
        _selectable = GetComponent<Selectable>();

        if (_targetText == null)
        {
            _targetText = GetComponentInChildren<TextMeshProUGUI>();
        }

        if (_targetTransform == null)
        {
            _targetTransform = transform;
        }

        // 配置時の元々のスケールを記憶しておく
        _initialScale = _targetTransform.localScale;

        _wasInteractable = _selectable.interactable;
        _currentAnimScale = _normalScaleMulti;
        _targetAnimScale = _normalScaleMulti;
    }

    private void Update()
    {
        if (_wasInteractable != _selectable.interactable)
        {
            _wasInteractable = _selectable.interactable;
            UpdateStateVisuals();
        }

        if (_targetTransform != null)
        {
            // 倍率を滑らかに変化させる
            _currentAnimScale = Mathf.Lerp(_currentAnimScale, _targetAnimScale, Time.unscaledDeltaTime * _scaleSpeed);

            // 元の大きさに倍率を掛けたものを適用する（これで配置時の大きさが基準になります）
            _targetTransform.localScale = _initialScale * _currentAnimScale;
        }
    }

    public void OnSelect(BaseEventData eventData)
    {
        _isSelected = true;
        UpdateStateVisuals();
    }

    public void OnDeselect(BaseEventData eventData)
    {
        _isSelected = false;
        UpdateStateVisuals();
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        _isSelected = true;
        if (EventSystem.current != null && _selectable.interactable)
        {
            EventSystem.current.SetSelectedGameObject(gameObject);
        }
        UpdateStateVisuals();
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        _isSelected = false;
        UpdateStateVisuals();
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        _isPressed = true;
        UpdateStateVisuals();
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        _isPressed = false;
        UpdateStateVisuals();
    }

    private void OnDisable()
    {
        _isSelected = false;
        _isPressed = false;
        // 非アクティブになった瞬間にスケールを元に戻す
        _currentAnimScale = _normalScaleMulti;
        _targetAnimScale = _normalScaleMulti;
        if (_targetTransform != null)
        {
            _targetTransform.localScale = _initialScale * _currentAnimScale;
        }
        UpdateStateVisuals();
    }

    private void UpdateStateVisuals()
    {
        if (_selectable == null) return;

        Color targetColor = _normalColor;

        if (!_selectable.interactable)
        {
            targetColor = _disabledColor;
            _targetAnimScale = _normalScaleMulti;
        }
        else if (_isPressed)
        {
            targetColor = _pressedColor;
            _targetAnimScale = _pressedScaleMulti;
        }
        else if (_isSelected)
        {
            targetColor = _selectedColor;
            _targetAnimScale = _selectedScaleMulti;
        }
        else
        {
            targetColor = _normalColor;
            _targetAnimScale = _normalScaleMulti;
        }

        if (_targetText != null)
        {
            _targetText.color = targetColor;
        }
    }
}
