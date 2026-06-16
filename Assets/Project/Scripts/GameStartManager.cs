using UnityEngine;

public class GameStartManager : MonoBehaviour
{
    // どこからでも現在の状態を確認できるstatic変数
    public static bool IsGameStarted { get; private set; } = false;

    [Header("UI設定")]
    [Tooltip("「Enterでスタート」と書かれたUIオブジェクトをアタッチします")]
    public GameObject startUI;

    [Header("プレイヤー設定")]
    [Tooltip("プレイヤーの BikeController コンポーネントをアタッチします")]
    public BikeController bikeController;

    [Header("スタート時の速度設定")]
    [Tooltip("Enterを押した瞬間に与える前進速度の強さです（数字が大きいほど速くなります）")]

    public float startSpeed = 20f;
    private Rigidbody playerRb;

    void Start()
    {
        // シーンが読み込まれたら必ずfalseに戻す
        IsGameStarted = false;

        // ゲーム開始前はUIを表示する
        if (startUI != null) startUI.SetActive(true);

        // バイクからRigidbodyコンポーネントを取得し、最初はバイクの動きを止めておく
        if (bikeController != null)
        {
            playerRb = bikeController.GetComponent<Rigidbody>();
            bikeController.enabled = false;
        }
    }

    void Update()
    {
        // すでにスタート済みなら、このUpdate処理は無視する
        if (IsGameStarted) return;

        // Enterキー（Return）が押されたらスタート処理を実行
        if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter))
        {
            ExecuteStartSequence();
        }
    }

    void ExecuteStartSequence()
    {
        IsGameStarted = true;

        // 1. スタート画面のUIを非表示にする
        if (startUI != null) startUI.SetActive(false);

        // 2. バイクの本来の移動プログラム（自動前進など）をオンにする
        if (bikeController != null) bikeController.enabled = true;
    }
}