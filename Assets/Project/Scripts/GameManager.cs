using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// ゲーム全体の状態(撃破数など)を管理し、シーンをまたいでデータを保持するマネージャー
/// </summary>
public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    [SerializeField] private int _totalEnemyCount = 0;
    private int _defeateEnemyCount = 0;

    public int TotalEnemyCount => _totalEnemyCount;
    public int DefeatedEnemyCount => _defeateEnemyCount;

    private void Awake()
    {
        // シングルトンの設定(シーン遷移でも破棄されないようにする)
        if (Instance == null) 
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }
        else
        {
            Destroy(gameObject);
        }
    }

    /// <summary>
    /// ステージ開始時などに、ステージ内の敵の総数を設定する
    /// </summary>
    public void SetTotalEnemyCount(int count)
    {
        _totalEnemyCount = count;
        _defeateEnemyCount = 0;
    }

    /// <summary>
    /// 敵を倒した時に呼ばれ、撃破数をカウントアップする
    /// </summary>
    public void AddDefeatedEnemy()
    {
        _defeateEnemyCount++;
    }

    /// <summary>
    /// リザルトシーンへ遷移する
    /// </summary>
    public void TransitionToResult()
    {
        // TODO : "ResultScene" は実際のリザルトシーン名に合わせて変更
        SceneManager.LoadScene("ResultScene");
    }
}
