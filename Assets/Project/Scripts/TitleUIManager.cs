using System.Collections;
using UnityEngine;

/// <summary>
/// �^�C�g����ʂ�UI�A�j���[�V�����i���S�̃X���C�h�C���A�{�^���̓_�Łj��Ǘ�����N���X
/// </summary>
public class TitleUIManager : MonoBehaviour
{
    [Header("�^�C�g�����S�̐ݒ�")]
    [SerializeField] private RectTransform _titleLogoRect; // �^�C�g�����S��RectTransform
    [SerializeField] private float _slideDuration = 1.0f;  // �X���C�h�ɂ����鎞�ԁi�b�j
    [SerializeField] private float _startPosX = 1000f;    // �X���C�h�J�n�ʒu�i��ʉE�O�j
    [SerializeField] private float _targetPosX = 0f;      // �X���C�h�I���ʒu�i��ʒ����j

    [Header("�_�ł�����{�^���̐ݒ�")]
    [SerializeField] private CanvasGroup[] _buttonCanvasGroups; // �����̃{�^���i�[�p
    [SerializeField] private float _blinkSpeed = 2.0f;          // �_�ł̑���

    // �^�C�g���̈ړ��������������ǂ����𔻒肷��t���O
    private bool _hasTitleSlideFinished = false;

    private void Start()
    {
        // �ŏ��̓{�^��������Ȃ���ԁialpha = 0�j�ɂ��Ă���
        if (_buttonCanvasGroups != null)
        {
            foreach (CanvasGroup canvasGroup in _buttonCanvasGroups)
            {
                if (canvasGroup != null) canvasGroup.alpha = 0f;
            }
        }

        // ���S�̏����ʒu�i��ʊO�j��ݒ肵�A�ړ��R���[�`����J�n
        if (_titleLogoRect != null)
        {
            Vector2 pos = _titleLogoRect.anchoredPosition;
            pos.x = _startPosX;
            _titleLogoRect.anchoredPosition = pos;

            StartCoroutine(SlideInTitleRoutine());
        }
    }


    private void Update()
    {
        // �^�C�g���̈ړ����I����Ă��Ȃ��ꍇ�͓_�ŏ���������A�����ŏI������
        if (!_hasTitleSlideFinished) return;

        // �z�񂪋�łȂ��ꍇ�̂ݏ�������s
        if (_buttonCanvasGroups != null && _buttonCanvasGroups.Length > 0)
        {
            // alpha�̌v�Z�͑S�{�^�����ʂȂ̂�1�񂾂��s���܂�
            float alpha = Mathf.PingPong(Time.time * _blinkSpeed, 1.0f);
            alpha = Mathf.Lerp(0.1f, 1.0f, alpha);

            // ���[�v�����ŁA�z��ɓo�^���ꂽ���ׂĂ�CanvasGroup��alpha��K�p���܂�
            foreach (CanvasGroup canvasGroup in _buttonCanvasGroups)
            {
                if (canvasGroup != null)
                {
                    canvasGroup.alpha = alpha;
                }
            }
        }
    }

    /// <summary>
    /// �^�C�g�����S��E���獶�փX���C�h�C��������R���[�`��
    /// </summary>
    private IEnumerator SlideInTitleRoutine()
    {
        float elapsedTime = 0f;
        Vector2 startPos = new Vector2(_startPosX, _titleLogoRect.anchoredPosition.y);
        Vector2 targetPos = new Vector2(_targetPosX, _titleLogoRect.anchoredPosition.y);

        while (elapsedTime < _slideDuration)
        {
            // �o�ߎ��Ԃɍ��킹�� 0.0 ? 1.0 �̊����it�j��v�Z
            float t = elapsedTime / _slideDuration;

            // SmoothStep��g�����ƂŁA�ړ��́u�J�n�v�Ɓu�I���v�����炩�i�C�[�Y�C���E�C�[�Y�A�E�g�j�ɂȂ�܂�
            t = Mathf.SmoothStep(0f, 1f, t);

            // Lerp ��g���āA���ݎ��Ԃɉ������ʒu��Z�o���ēK�p
            _titleLogoRect.anchoredPosition = Vector2.Lerp(startPos, targetPos, t);

            elapsedTime += Time.deltaTime;

            // 1�t���[���ҋ@
            yield return null;
        }

        // �Ō�ɃY����h�����߁A�m���ɖڕW�ʒu�֍��킹��
        _titleLogoRect.anchoredPosition = targetPos;
        SoundManager.Instance?.PlaySe(SoundCueType.TitleLogo);

        // �ړ�������������t���O��true�ɂ��A�{�^���̓_�ł��ւ���
        _hasTitleSlideFinished = true;
    }
}
