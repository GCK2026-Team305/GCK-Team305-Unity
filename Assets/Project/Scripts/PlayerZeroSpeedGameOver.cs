using EditorAttributes;
using UnityEngine;
using UnityEngine.Serialization;

[DisallowMultipleComponent]
public class PlayerZeroSpeedGameOver : MonoBehaviour
{
    [SerializeField] PlayerShockwaveState shockwaveState;
    [SerializeField, SceneDropdown] string gameOverSceneName = "GameOver";
    [SerializeField, Min(0f)] float armedSpeedKmh = 1f;
    [FormerlySerializedAs("zeroSpeedKmh")]
    [SerializeField, Min(0f)] float gameOverSpeedKmh = 10f;
    [SerializeField, Min(0f)] float zeroSpeedDuration = 0.25f;

    PlayerDeathPresentationController _deathPresentationController;
    bool isArmed;
    float zeroSpeedTimer;

    void Awake()
    {
        if (shockwaveState == null)
        {
            shockwaveState = GetComponent<PlayerShockwaveState>();
        }

        _deathPresentationController = GetComponent<PlayerDeathPresentationController>();
    }

    void Update()
    {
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
            isArmed = speedKmh > Mathf.Max(armedSpeedKmh, gameOverSpeedKmh);
            return;
        }

        if (speedKmh <= gameOverSpeedKmh)
        {
            // ミカより：ここ以下を実質停止として扱う
            zeroSpeedTimer += Time.deltaTime;
            if (zeroSpeedTimer >= zeroSpeedDuration)
            {
                TryStartGameOver();
            }

            return;
        }

        zeroSpeedTimer = 0f;
    }

    void OnValidate()
    {
        armedSpeedKmh = Mathf.Max(0f, armedSpeedKmh);
        gameOverSpeedKmh = Mathf.Max(0f, gameOverSpeedKmh);
        zeroSpeedDuration = Mathf.Max(0f, zeroSpeedDuration);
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
