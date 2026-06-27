using UnityEngine;

/// <summary>
/// ゴール地点(3つ目の敵集団の奥など)に配置し、クリア判定を行うコントローラー
/// </summary>
public class GoalController : MonoBehaviour
{
    [SerializeField] private string _playerTag = "Player";

    // 二重でゴール処理が走らないようにするためのフラグ
    private bool _hasReachedGoal = false;

    private void OnTriggerEnter(Collider other)
    {
        if (_hasReachedGoal) return;

        // プレイヤーがゴール用のコライダーに接触したか判定
        if(other.CompareTag(_playerTag))
        {
            _hasReachedGoal = true;
            UnityEngine.Debug.Log("ゴール到達！リザルトへ遷移します。");

            // GameManager経由でリザルト画面へ
            if (GameManager.Instance != null)
            {
                GameManager.Instance.TransitionToResult();
            }
            else
            {
                UnityEngine.Debug.LogWarning("GameManagerが存在しません。");
            }
        }
    }
}
