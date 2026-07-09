using UnityEngine;
using TMPro; // TextMeshProを使用している場合（不要な場合はUnityEngine.UIのTextに変更）
using System.Collections;

/// <summary>
/// リザルトシーンでのUI表示を管理するマネージャー
/// </summary>
public class ResultUIManager : MonoBehaviour
{
    [Header("UI参照")]
    [SerializeField] private TextMeshProUGUI _scoreText; // 「敵撃破数：XX / YY」表示用
    [SerializeField] private TextMeshProUGUI _resultMessageText; // 「クリア」や「次ステージ解放なし」表示用

    [Header("クリア条件設定")]
    [SerializeField] private int _requiredClearCount = 5; // β版想定：次のステージに進むための必要撃破数

    [Header("スライドインさせるUI要素（上から順番に登録）")]
    [SerializeField] private RectTransform[] _slideElements; // スコア、Nextボタンなどを登録
    [SerializeField] private float _slideDuration = 0.5f;    // 1つのUIが移動完了するまでの時間
    [SerializeField] private float _delayBetweenItems = 0.3f; // 次のUIが動き始めるまでの待機時間
    [SerializeField] private float _startPosX = 1500f;       // スライド開始位置（画面右外）


    private void Start()
    {
        if (GameManager.Instance != null)
        {
            int defeated = GameManager.Instance.DefeatedEnemyCount;
            int total = GameManager.Instance.TotalEnemyCount;

            // 撃破数の表示
            if (_scoreText != null)
            {
                _scoreText.text = $"SCORE:{defeated} / {total}";
            }

            // β版以降のクリア（次ステージ解放）条件の判定
            if (_resultMessageText != null)
            {
                if (defeated >= _requiredClearCount)
                {
                    _resultMessageText.text = "CLEAR NEXT STAGE";
                }
                else
                {
                    _resultMessageText.text = "CLEAR";
                }
            }
        }

        // 全UI要素を画面外（右側）に配置しておく
        if (_slideElements != null)
        {
            foreach (RectTransform rect in _slideElements)
            {
                if (rect != null)
                {
                    Vector2 pos = rect.anchoredPosition;
                    pos.x = _startPosX;
                    rect.anchoredPosition = pos;
                }
            }

            // 順番にスライドインさせるコルーチンを開始
            StartCoroutine(SlideInElementsRoutine());
        }
    }

    /// <summary>
    /// 配列に登録されたUI要素を順番にスライドインさせる
    /// </summary>
    private IEnumerator SlideInElementsRoutine()
    {
        for (int i = 0; i < _slideElements.Length; i++)
        {
            if (_slideElements[i] != null)
            {
                // 1つの要素をスライドインさせる（入れ子で別のコルーチンを呼び出す）
                StartCoroutine(SlideSingleElementRoutine(_slideElements[i], _startPosX, 0f));
            }

            // 次のUIのスライドを開始するまで指定時間待機する（ここが順番に出るポイント！）
            yield return new WaitForSeconds(_delayBetweenItems);
        }
    }

    /// <summary>
    /// 単一のUI要素を指定位置までスライドさせる
    /// </summary>
    private IEnumerator SlideSingleElementRoutine(RectTransform rect, float startX, float targetX)
    {
        float elapsedTime = 0f;
        Vector2 startPos = new Vector2(startX, rect.anchoredPosition.y);
        Vector2 targetPos = new Vector2(targetX, rect.anchoredPosition.y);

        while (elapsedTime < _slideDuration)
        {
            float t = elapsedTime / _slideDuration;
            t = Mathf.SmoothStep(0f, 1f, t);

            rect.anchoredPosition = Vector2.Lerp(startPos, targetPos, t);
            elapsedTime += Time.deltaTime;
            yield return null;
        }

        // 最後にズレを防ぐため、確実に目標位置へ合わせる
        rect.anchoredPosition = targetPos;
    }

}
