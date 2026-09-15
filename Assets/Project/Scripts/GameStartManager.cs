using System;
using System.Collections;
using UnityEngine;
using UnityEngine.Playables;

public class GameStartManager : MonoBehaviour
{
    public static bool IsGameStarted { get; private set; }
    public static bool IsStartSequenceActive { get; private set; }
    public static event Action StartSequenceStarted;
    public static event Action GameStarted;

    [Header("UI")]
    public GameObject startUI;

    [Header("Player")]
    public BikeController bikeController;


    [Header("Camera")]
    public Camera gameCamera;
    public Camera openingCamera;

    [Header("Timeline")]
    public PlayableDirector startTimeline;

    private bool isStarting = false;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics()
    {
        IsGameStarted = false;
        IsStartSequenceActive = false;
        StartSequenceStarted = null;
        GameStarted = null;
    }

    void Start()
    {
        EnemyKnockBackCounter.Instance?.ResetKnockBackCount();
        PauseManager.ResetPauseState();
        IsGameStarted = false;
        IsStartSequenceActive = false;

        // タイトル画面表示
        if (startUI != null)
            startUI.SetActive(true);

        // プレイヤー操作無効
        if (bikeController != null)
            bikeController.enabled = false;

        // カメラ切り替え
        if (gameCamera != null)
            gameCamera.enabled = false;

        if (openingCamera != null)
            openingCamera.enabled = true;
    }

    void Update()
    {
        if (IsGameStarted || isStarting)
            return;

        
        ExecuteStartSequence();

    }

    void ExecuteStartSequence()
    {
        isStarting = true;
        IsStartSequenceActive = true;
        StartSequenceStarted?.Invoke();

        // UI非表示
        if (startUI != null)
            startUI.SetActive(false);

        // Timeline再生
        if (startTimeline != null)
        {
            startTimeline.Play();

            // Timelineの長さが取得できない問題があるので
            // とりあえず5秒固定
            StartCoroutine(StartAfterTimeline());
        }
        else
        {
            StartGame();
        }
    }

    IEnumerator StartAfterTimeline()
    {
        yield return new WaitForSeconds(5f);

        StartGame();
    }

    void StartGame()
    {
        IsGameStarted = true;

        // 演出カメラOFF
        if (openingCamera != null)
            openingCamera.enabled = false;

        // ゲームカメラON
        if (gameCamera != null)
            gameCamera.enabled = true;

        // プレイヤー操作開始
        if (bikeController != null)
            bikeController.enabled = true;

        GameplayHudView gameplayHudView = FindFirstObjectByType<GameplayHudView>(
            FindObjectsInactive.Include
        );
        if (gameplayHudView != null)
            gameplayHudView.Show();

        GameStarted?.Invoke();

        Debug.Log("ゲーム開始");
    }
    void OnDestroy()
    {
        IsGameStarted = false;
        IsStartSequenceActive = false;
        isStarting = false;
    }
}
