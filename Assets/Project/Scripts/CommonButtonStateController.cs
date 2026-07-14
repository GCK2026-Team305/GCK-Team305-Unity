using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// コントローラー操作向けのテキストメニュー状態管理
/// </summary>
[RequireComponent(typeof(Selectable))]
public class CommonButtonStateController : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler, ISubmitHandler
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

    [Header("スケールアニメーション設定")]
    [SerializeField] private Transform _targetTransform;
    [SerializeField] private float _normalScaleMulti = 1.0f;
    [SerializeField] private float _selectedScaleMulti = 1.15f;
    [SerializeField] private float _pressedScaleMulti = 0.95f;
    [SerializeField] private float _scaleSpeed = 15f;

    private Vector3 _initialScale;
    private float _currentAnimScale;
    private float _targetAnimScale;

    private void Awake()
    {
        _selectable = GetComponent<Selectable>();
        if (_targetText == null) _targetText = GetComponentInChildren<TextMeshProUGUI>();
        if (_targetTransform == null) _targetTransform = transform;

        _initialScale = _targetTransform.localScale;
        _wasInteractable = _selectable.interactable;
        _currentAnimScale = _normalScaleMulti;
        _targetAnimScale = _normalScaleMulti;
    }

    private void Update()
    {
        if (_selectable != null)
        {
            if (_wasInteractable != _selectable.interactable)
            {
                _wasInteractable = _selectable.interactable;
                UpdateStateVisuals();
            }

            // EventSystemを単一の情報源(source of truth)として状態を同期
            bool currentSelected = (EventSystem.current != null && EventSystem.current.currentSelectedGameObject == gameObject);
            if (_isSelected != currentSelected)
            {
                _isSelected = currentSelected;
                UpdateStateVisuals();
            }
        }

        if (_targetTransform != null)
        {
            _currentAnimScale = Mathf.Lerp(_currentAnimScale, _targetAnimScale, Time.unscaledDeltaTime * _scaleSpeed);
            _targetTransform.localScale = _initialScale * _currentAnimScale;
        }
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (EventSystem.current != null && _selectable != null && _selectable.interactable)
        {
            // HoverとSelectionを一致させるため、EventSystemのフォーカスを移すだけにする
            EventSystem.current.SetSelectedGameObject(gameObject);
        }
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        // マウスが離れてもEventSystem上のフォーカスは残すため、強制的にfalseにしない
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

    // ゲームパッドのSubmit(決定)入力でも一瞬だけ押下状態を表現する
    public void OnSubmit(BaseEventData eventData)
    {
        StartCoroutine(SubmitPressRoutine());
    }

    private IEnumerator SubmitPressRoutine()
    {
        _isPressed = true;
        UpdateStateVisuals();
        yield return new WaitForSecondsRealtime(0.1f); // 0.1秒だけ凹ませて戻す
        _isPressed = false;
        UpdateStateVisuals();
    }

    private void OnDisable()
    {
        _isSelected = false;
        _isPressed = false;
        _currentAnimScale = _normalScaleMulti;
        _targetAnimScale = _normalScaleMulti;
        if (_targetTransform != null) _targetTransform.localScale = _initialScale * _currentAnimScale;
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

        if (_targetText != null) _targetText.color = targetColor;
    }
}
