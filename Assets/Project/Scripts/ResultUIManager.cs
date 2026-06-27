using UnityEngine;
using TMPro; // TextMeshProを使用している場合（不要な場合はUnityEngine.UIのTextに変更）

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
    }
}
