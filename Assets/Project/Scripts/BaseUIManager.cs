using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

/// <summary>
/// �SUI�}�l�[�W���[�̐e�ƂȂ���N���X
/// ���ʂ̃{�^������i�t�H�[�J�X�A�A�Ŗh�~�j��S������
/// </summary>
public abstract class BaseUIManager : MonoBehaviour
{
    [Header("����: ���j���[�{�^���ꗗ�i�t�H�[�J�X�E�A�Ŗh�~�p�j")]
    [SerializeField] protected Button[] _menuButtons; // �q�N���X�����G���悤�� protected �ɂ���

    // �t�F�[�h�A�E�g���o�p�̕ϐ�
    [Header("����: �t�F�[�h�A�E�g�ݒ�")]
    [SerializeField] protected Image _fadeImage;
    [SerializeField] protected float _fadeDuration = 1f;

    /// <summary>
    /// �z���̑S�{�^���𑀍�s�ɂ���
    /// </summary>
    protected void DisableAllButtons()
    {
        if (_menuButtons == null) return;
        foreach (var btn in _menuButtons)
        {
            if (btn != null) btn.interactable = false;
        }
    }

    /// <summary>
    /// �z���̑S�{�^���𑀍�\�ɂ���
    /// </summary>
    protected void EnableAllButtons()
    {
        if (_menuButtons == null) return;
        foreach (var btn in _menuButtons)
        {
            if (btn != null && btn.gameObject.activeInHierarchy)
            {
                btn.interactable = true;
            }
        }
    }

    /// <summary>
    /// �ŏ��Ɍ��������L���ȃ{�^����I���Ԃɂ���
    /// </summary>
    protected void SetInitialFocus()
    {
        if (EventSystem.current == null || _menuButtons == null) return;

        foreach (var btn in _menuButtons)
        {
            if (btn != null && btn.gameObject.activeInHierarchy && btn.interactable)
            {
                EventSystem.current.SetSelectedGameObject(btn.gameObject);
                break;
            }
        }
    }

    /// <summary>
    /// ��ʂ�����t�F�[�h�A�E�g������ėp�R���[�`��
    /// </summary>
    protected IEnumerator FadeOutRoutine()
    {
        if (_fadeImage != null)
        {
            _fadeImage.gameObject.SetActive(true);
            float fadeTime = 0f;
            Color fadeColor = _fadeImage.color;
            while (fadeTime < _fadeDuration)
            {
                fadeTime += Time.deltaTime;
                fadeColor.a = Mathf.Clamp01(fadeTime / _fadeDuration);
                _fadeImage.color = fadeColor;
                yield return null;
            }
        }
    }

    /// <summary>
    /// UI�v�f��w��ʒu����ڕW�ʒu�֊��炩�ɃX���C�h������ėp�R���[�`��
    /// </summary>
    protected IEnumerator SlideElementRoutine(RectTransform rect, Vector2 startPos, Vector2 targetPos, float duration)
    {
        float elapsedTime = 0f;
        while (elapsedTime < duration)
        {
            float t = elapsedTime / duration;
            t = Mathf.SmoothStep(0f, 1f, t);
            rect.anchoredPosition = Vector2.Lerp(startPos, targetPos, t);
            elapsedTime += Time.deltaTime;
            yield return null;
        }
        rect.anchoredPosition = targetPos;
    }
}
