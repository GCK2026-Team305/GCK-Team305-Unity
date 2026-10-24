using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>
/// タイトル画面のUIアニメーション（ロゴのスライドイン、ボタンの点滅）を管理するクラス
/// </summary>
public class TitleUIManager : MonoBehaviour
{
    [Header("タイトルロゴの設定")]
    [SerializeField] private RectTransform _titleLogoRect; // タイトルロゴのRectTransform
    [SerializeField] private float _slideDuration = 1.0f;  // スライドにかかる時間（秒）
    [SerializeField] private float _startPosX = 1000f;    // スライド開始位置（画面右外）
    [SerializeField] private float _targetPosX = 0f;      // スライド終了位置（画面中央）

    [Header("点滅させるボタンの設定")]
    [SerializeField] private CanvasGroup[] _buttonCanvasGroups; // 複数のボタンの親用
    [SerializeField] private float _blinkSpeed = 2.0f;          // 点滅の速度

    // タイトルの移動処理が終了したかどうかを判定するフラグ
    private bool _hasTitleSlideFinished = false;

    private void Start()
    {
        // 最初はボタンを表示しない状態（alpha = 0）に設定しておく
        if (_buttonCanvasGroups != null)
        {
            foreach (CanvasGroup canvasGroup in _buttonCanvasGroups)
            {
                if (canvasGroup != null) canvasGroup.alpha = 0f;
            }
        }

        // ロゴの初期位置（画面外）を設定し、移動コルーチンを開始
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
        // タイトルの移動が完了していない場合は点滅処理をせず、ここで処理を終了
        if (!_hasTitleSlideFinished) return;

        if (SettingsMenuView.Current == null &&
        UIControlManager.Instance != null &&
        UIControlManager.Instance.IsMenuTriggered())
        {
            SettingsMenuView.Open(null, null);
        }

        if (SettingsMenuView.Current != null) return;

        if (_buttonCanvasGroups == null ||
            _buttonCanvasGroups.Length == 0) return;

        // 現在フォーカスされているボタンを取得
        GameObject selected =
            EventSystem.current != null
                ? EventSystem.current.currentSelectedGameObject
                : null;

        CanvasGroup selectedGroup = null;

        if (selected != null)
        {
            selectedGroup = selected.GetComponent<CanvasGroup>();

            if (selectedGroup == null)
                selectedGroup = selected.GetComponentInParent<CanvasGroup>();
        }

        // 選択中のボタンだけを点滅させる
        float alpha = Mathf.Lerp(
            0.1f,
            1f,
            Mathf.PingPong(Time.unscaledTime * _blinkSpeed, 1f)
        );

        foreach (CanvasGroup group in _buttonCanvasGroups)
        {
            if (group == null) continue;

            group.alpha = group == selectedGroup ? alpha : 1f;
        }
    }

    /// <summary>
    /// タイトルロゴを右から左へスライドインさせるコルーチン
    /// </summary>
    private IEnumerator SlideInTitleRoutine()
    {
        SoundManager.Instance?.PlaySe(SoundCueType.TitleLogo);

        float elapsedTime = 0f;
        Vector2 startPos = new Vector2(_startPosX, _titleLogoRect.anchoredPosition.y);
        Vector2 targetPos = new Vector2(_targetPosX, _titleLogoRect.anchoredPosition.y);

        while (elapsedTime < _slideDuration)
        {
            //  経過時間に合わせて 0.0 ～ 1.0 の割合（t）を計算
            float t = elapsedTime / _slideDuration;

            // SmoothStepを使うことで、移動の「開始」と「終了」が滑らか（イーズイン・イーズアウト）になります
            t = Mathf.SmoothStep(0f, 1f, t);

            //  Lerp を使って、現在時間に応じた位置を算出して適用
            _titleLogoRect.anchoredPosition = Vector2.Lerp(startPos, targetPos, t);

            elapsedTime += Time.deltaTime;

            // 1フレーム待機
            yield return null;
        }

        // 最後にズレを防ぐため、確実に目標位置に合わせる
        _titleLogoRect.anchoredPosition = targetPos;

        // 移動処理が完了したフラグをtrueにし、ボタンの点滅を許可する
        _hasTitleSlideFinished = true;
    }
}
