using EditorAttributes;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// ゲーム全体の状態(撃破数など)を管理し、シーンをまたいでデータを保持するマネージャー
/// </summary>
public class GameManager : MonoBehaviour
{
    const string GAME_SCENE_NAME = "Game";
    const string RESULT_SCENE_NAME = "ResultScene";

    enum GameOutcome
    {
        InProgress,
        Result,
        GameOver
    }

    public static GameManager Instance { get; private set; }

    [SerializeField, ReadOnly] private int _totalEnemyCount = 0;
    [SerializeField, ReadOnly] private int _defeateEnemyCount = 0;
    GameOutcome _gameOutcome = GameOutcome.InProgress;

    public int TotalEnemyCount => _totalEnemyCount;
    public int DefeatedEnemyCount => _defeateEnemyCount;
    public bool IsResultCommitted => _gameOutcome == GameOutcome.Result;

    public float ClearSpeed { get; private set; } // クリア時のスピードを保持するプロパティ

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

        _gameOutcome = GameOutcome.InProgress;
        SceneManager.sceneLoaded -= HandleSceneLoaded;
        SceneManager.sceneLoaded += HandleSceneLoaded;
        ResetBattleCounts();
    }

    void OnDestroy()
    {
        if (Instance != this)
        {
            return;
        }

        SceneManager.sceneLoaded -= HandleSceneLoaded;
        Instance = null;
    }

    void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (mode == LoadSceneMode.Single && scene.name == GAME_SCENE_NAME)
        {
            _gameOutcome = GameOutcome.InProgress;

            // 敵の撃破数・合計数をリセットする
            ResetBattleCounts();
        }
    }

    public bool TryBeginResult()
    {
        return TryBeginOutcome(GameOutcome.Result);
    }

    public bool TryBeginGameOver()
    {
        return TryBeginOutcome(GameOutcome.GameOver);
    }

    bool TryBeginOutcome(GameOutcome requestedOutcome)
    {
        if (_gameOutcome == requestedOutcome)
        {
            return true;
        }

        if (_gameOutcome != GameOutcome.InProgress)
        {
            return false;
        }

        _gameOutcome = requestedOutcome;
        return true;
    }

    public void ResetBattleCounts()
    {
        _defeateEnemyCount = 0;
        _totalEnemyCount = 0;
        ClearSpeed = 0f;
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
        if (!TryBeginResult())
        {
            return;
        }

        Scene resultScene = SceneManager.GetSceneByName(RESULT_SCENE_NAME);
        if (resultScene.IsValid() && resultScene.isLoaded)
        {
            return;
        }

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
        SceneManager.LoadScene(RESULT_SCENE_NAME, LoadSceneMode.Additive);
    }

    /// <summary>
    /// クリア時のスピードを保存する
    /// </summary>
    public void SetClearSpeed(float speed)
    {
        ClearSpeed = speed;
    }
}
