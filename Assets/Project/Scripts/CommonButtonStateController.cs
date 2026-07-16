using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// �R���g���[���[��������̃e�L�X�g���j���[��ԊǗ�
/// </summary>
[RequireComponent(typeof(Selectable))]
public class CommonButtonStateController : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler, ISubmitHandler
{
    private Selectable _selectable;
    private bool _isSelected;
    private bool _isPressed;
    private bool _isInteractable;

    [Header("�e�L�X�g�ݒ�")]
    [SerializeField] private TextMeshProUGUI _targetText;
    [SerializeField] private Graphic[] _targetGraphics;

    [Header("��Ԃ��Ƃ̕����F")]
    [SerializeField] private Color _normalColor = Color.white;
    [SerializeField] private Color _selectedColor = new Color(1f, 0.9f, 0.2f, 1f);
    [SerializeField] private Color _pressedColor = new Color(0.8f, 0.8f, 0.8f, 1f);
    [SerializeField] private Color _disabledColor = new Color(0.4f, 0.4f, 0.4f, 1f);

    [Header("�X�P�[���A�j���[�V�����ݒ�")]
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

            // EventSystem��P��̏��(source of truth)�Ƃ��ď�Ԃ𓯊�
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
            // Hover��Selection���v�����邽�߁AEventSystem�̃t�H�[�J�X��ڂ������ɂ���
            EventSystem.current.SetSelectedGameObject(gameObject);
        }
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        // �}�E�X������Ă�EventSystem��̃t�H�[�J�X�͎c�����߁A�����I��false�ɂ��Ȃ�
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

    // �Q�[���p�b�h��Submit(����)���͂ł��u����������Ԃ�\������
    public void OnSubmit(BaseEventData eventData)
    {
        StartCoroutine(SubmitPressRoutine());
    }

    private IEnumerator SubmitPressRoutine()
    {
        _isPressed = true;
        UpdateStateVisuals();
        yield return new WaitForSecondsRealtime(0.1f); // 0.1�b�������܂��Ė߂�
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
