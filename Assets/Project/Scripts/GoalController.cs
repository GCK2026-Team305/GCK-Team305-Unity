using UnityEngine;

/// <summary>
/// ゴール地点(3つ目の敵集団の奥など)に配置し、クリア判定を行うコントローラー
/// </summary>
public class GoalController : MonoBehaviour
{
    [SerializeField] private string _playerTag = "Player";

    // リザルト用カメラ
    [Header("演出用カメラ")]
    [SerializeField] private GameObject _resultCameraObj;
    [SerializeField] private GameObject _mainCameraObj;    // プレイ中のメインカメラを登録する枠

    // ゲームプレイ中のUI全体を登録する枠
    [Header("ゲームUI（複数登録可）")]
    [SerializeField] private GameObject[] _gameplayUIObjects;

    // 二重でゴール処理が走らないようにするためのフラグ
    bool _hasReachedGoal = false;

    public bool HasReachedGoal=>_hasReachedGoal;

    private void OnTriggerEnter(Collider other)
    {
        if (_hasReachedGoal) return;

        // プレイヤーがゴール用のコライダーに接触したか判定
        if(other.CompareTag(_playerTag))
        {
            BikeController bike = other.GetComponent<BikeController>();
            if (bike != null && GameManager.Instance != null)
            {
                // 秒速(m/s)を時速(km/h)に変換してGameManagerに保存
                float speedKmh = bike.CurrentSpeedMps * 3.6f;
                GameManager.Instance.SetClearSpeed(speedKmh);
                UnityEngine.Debug.Log($"ゴール時のスピード: {speedKmh:F1} km/h");
            }

            GameManager gameManager = GameManager.Instance;
            if (gameManager != null && !gameManager.TryBeginResult())
            {
                return;
            }

            _hasReachedGoal = true;
            UnityEngine.Debug.Log("ゴール到達！リザルトへ遷移します。");

            // 触れたオブジェクト(other)からBikeControllerを取得し、ゴール関数を呼ぶ
            other.GetComponent<BikeController>()?.OnGoalReached();

            if (_mainCameraObj != null)
            {
                _mainCameraObj.SetActive(false);
            }

            // ゲーム中のUIを非表示にする
            if (_gameplayUIObjects != null && _gameplayUIObjects.Length > 0)
            {
                foreach (GameObject uiObj in _gameplayUIObjects)
                {
                    if (uiObj != null)
                    {
                        uiObj.SetActive(false);
                    }
                }
            }

            // リザルト用のカメラをオンにする
            // オンにした瞬間、Cinemachineが自動で視点を滑らかに切り替えてくれる
            if (_resultCameraObj != null)
            {
                _resultCameraObj.SetActive(true);
            }

            // GameManager経由でリザルト画面へ
            if (gameManager != null)
            {
                gameManager.TransitionToResult();
            }
            else
            {
                UnityEngine.Debug.LogWarning("GameManagerが存在しません。");
            }
        }
    }
}
