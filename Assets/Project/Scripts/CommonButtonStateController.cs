using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// ・ｽR・ｽ・ｽ・ｽg・ｽ・ｽ・ｽ[・ｽ・ｽ・ｽ[・ｽ・ｽ・ｽ・ｽ・ｽ・ｽ・ｽ・ｽﾌテ・ｽL・ｽX・ｽg・ｽ・ｽ・ｽj・ｽ・ｽ・ｽ[・ｽ・ｽﾔ管暦ｿｽ
/// </summary>
[RequireComponent(typeof(Selectable))]
public class CommonButtonStateController : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler, ISubmitHandler
{
    private Selectable _selectable;
    private bool _isSelected;
    private bool _isPressed;
    private bool _isInteractable;

    [Header("・ｽe・ｽL・ｽX・ｽg・ｽﾝ抵ｿｽ")]
    [SerializeField] private TextMeshProUGUI _targetText;
    [SerializeField] private Graphic[] _targetGraphics;

    [Header("・ｽ・ｽﾔゑｿｽ・ｽﾆの包ｿｽ・ｽ・ｽ・ｽF")]
    [SerializeField] private Color _normalColor = Color.white;
    [SerializeField] private Color _selectedColor = new Color(1f, 0.9f, 0.2f, 1f);
    [SerializeField] private Color _pressedColor = new Color(0.8f, 0.8f, 0.8f, 1f);
    [SerializeField] private Color _disabledColor = new Color(0.4f, 0.4f, 0.4f, 1f);

    [Header("・ｽX・ｽP・ｽ[・ｽ・ｽ・ｽA・ｽj・ｽ・ｽ・ｽ[・ｽV・ｽ・ｽ・ｽ・ｽ・ｽﾝ抵ｿｽ")]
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
        _isInteractable = _selectable.interactable;
        _currentAnimScale = _normalScaleMulti;
        _targetAnimScale = _normalScaleMulti;
        UpdateStateVisuals();
    }

    private void Update()
    {
        if (_selectable != null)
        {
            if (_isInteractable != _selectable.interactable)
            {
                _isInteractable = _selectable.interactable;
                UpdateStateVisuals();
            }

            // EventSystem・ｽ・ｽP・ｽ・ｽﾌ擾ｿｽ・ｽ(source of truth)・ｽﾆゑｿｽ・ｽﾄ擾ｿｽﾔを同奇ｿｽ
            bool isCurrentlySelected = (EventSystem.current != null && EventSystem.current.currentSelectedGameObject == gameObject);
            if (_isSelected != isCurrentlySelected)
            {
                _isSelected = isCurrentlySelected;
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
            // Hover・ｽ・ｽSelection・ｽ・ｽ・ｽv・ｽ・ｽ・ｽ・ｽ・ｽ驍ｽ・ｽﾟ、EventSystem・ｽﾌフ・ｽH・ｽ[・ｽJ・ｽX・ｽ・ｽﾚゑｿｽ・ｽ・ｽ・ｽ・ｽ・ｽﾉゑｿｽ・ｽ・ｽ
            EventSystem.current.SetSelectedGameObject(gameObject);
        }
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        // ・ｽ}・ｽE・ｽX・ｽ・ｽ・ｽ・ｽ・ｽ・ｽﾄゑｿｽEventSystem・ｽ・ｽﾌフ・ｽH・ｽ[・ｽJ・ｽX・ｽﾍ残・ｽ・ｽ・ｽ・ｽ・ｽﾟ、・ｽ・ｽ・ｽ・ｽ・ｽI・ｽ・ｽfalse・ｽﾉゑｿｽ・ｽﾈゑｿｽ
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

    // ・ｽQ・ｽ[・ｽ・ｽ・ｽp・ｽb・ｽh・ｽ・ｽSubmit(・ｽ・ｽ・ｽ・ｽ)・ｽ・ｽ・ｽﾍでゑｿｽ・ｽu・ｽ・ｽ・ｽ・ｽ・ｽ・ｽ・ｽ・ｽ・ｽ・ｽﾔゑｿｽ\・ｽ・ｽ・ｽ・ｽ・ｽ・ｽ
    public void OnSubmit(BaseEventData eventData)
    {
        StartCoroutine(SubmitPressRoutine());
    }

    private IEnumerator SubmitPressRoutine()
    {
        _isPressed = true;
        UpdateStateVisuals();
        yield return new WaitForSecondsRealtime(0.1f); // 0.1・ｽb・ｽ・ｽ・ｽ・ｽ・ｽ・ｽ・ｽﾜゑｿｽ・ｽﾄ戻ゑｿｽ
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

        bool hasAppliedToGraphic = false;
        if (_targetGraphics != null)
        {
            for (int i = 0; i < _targetGraphics.Length; i++)
            {
                Graphic targetGraphic = _targetGraphics[i];
                if (targetGraphic == null)
                {
                    continue;
                }

                targetGraphic.color = targetColor;
                hasAppliedToGraphic = true;
            }
        }

        if (!hasAppliedToGraphic && _targetText != null)
        {
            _targetText.color = targetColor;
        }
    }
}
