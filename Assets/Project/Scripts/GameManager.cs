using EditorAttributes;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// ゲーム全体の状態(撃破数など)を管理し、シーンをまたいでデータを保持するマネージャー
/// </summary>
public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    [SerializeField, ReadOnly] private int _totalEnemyCount = 0;
    [SerializeField, ReadOnly] private int _defeateEnemyCount = 0;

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
            return;
        }

        ResetBattleCounts();
    }

    public void ResetBattleCounts()
    {
        _defeateEnemyCount = 0;
        _totalEnemyCount = 0;
    }

    /// <summary>
    /// 敵を倒した時に呼ばれ、撃破数をカウントアップする
    /// </summary>
    public void AddDefeatedEnemy()
    {
        _defeateEnemyCount++;
    }

    public void AddTotalEnemy(int num)
    {
        if (Instance == null)
        {
            return;
        }

        _totalEnemyCount += num;
    }

    /// <summary>
    /// リザルトシーンへ遷移する
    /// </summary>
    public void TransitionToResult()
    {
        SoundManager.Instance?.PlaySe(SoundCueType.UiDecision);
        GameplayHudView gameplayHudView = FindFirstObjectByType<GameplayHudView>(
            FindObjectsInactive.Include
        );
        if (gameplayHudView != null)
        {
            gameplayHudView.Hide();
        }

        PauseManager.ResetPauseState();
        // 第二引数に LoadSceneMode.Additive を指定することで、
        // 現在のゲームシーンを残したまま、ResultSceneを上に重ねて表示できる。
        SceneManager.LoadScene("ResultScene", LoadSceneMode.Additive);
    }
}
