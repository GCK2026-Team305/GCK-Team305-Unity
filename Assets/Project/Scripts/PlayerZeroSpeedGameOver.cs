using EditorAttributes;
using UnityEngine;

[DisallowMultipleComponent]
public class PlayerZeroSpeedGameOver : MonoBehaviour
{
    [SerializeField] PlayerShockwaveState shockwaveState;
    [SerializeField, SceneDropdown] string gameOverSceneName = "GameOver";
    PlayerDeathPresentationController _deathPresentationController;
    GameplayTuning.PlayerZeroSpeedTuning tuning;
    bool isArmed;
    float zeroSpeedTimer;

    void Awake()
    {
        if (!GameplayTuningProvider.TryGet(out GameplayTuning gameplayTuning))
        {
            enabled = false;
            return;
        }

        tuning = gameplayTuning.Player.ZeroSpeed;
        if (shockwaveState == null)
        {
            shockwaveState = GetComponent<PlayerShockwaveState>();
        }

        _deathPresentationController = GetComponent<PlayerDeathPresentationController>();
    }

    void Update()
    {
        if (GameManager.Instance != null && GameManager.Instance.IsResultCommitted)
        {
            zeroSpeedTimer = 0f;
            enabled = false;
            return;
        }

        if (shockwaveState == null)
        {
            return;
        }

        if (PauseManager.IsPaused)
        {
            return;
        }

        float speedKmh = shockwaveState.CurrentSpeedKmh;
        if (!isArmed)
        {
            // ミカより：発進中の低速はGameOverにしない
            isArmed = speedKmh > Mathf.Max(tuning.ArmedSpeedKmh, tuning.GameOverSpeedKmh);
            return;
        }

        if (speedKmh <= tuning.GameOverSpeedKmh)
        {
            // ミカより：ここ以下を実質停止として扱う
            zeroSpeedTimer += Time.deltaTime;
            if (zeroSpeedTimer >= tuning.Duration)
            {
                TryStartGameOver();
            }

            return;
        }

        zeroSpeedTimer = 0f;
    }

    void TryStartGameOver()
    {
        if (_deathPresentationController != null &&
            _deathPresentationController.TryPlay(DeathCauseType.ZeroSpeed, gameOverSceneName, transform.position))
        {
            return;
        }

        GameOverSceneLoader.TryLoad(gameOverSceneName);
    }
}
