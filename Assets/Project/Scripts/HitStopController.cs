using UnityEngine;

// ヒットストップ要求をGameplaySlowMotionへ中継する。
public sealed class HitStopController : MonoBehaviour
{
    public static HitStopController Instance { get; private set; }

    GameplayTuning.EnemyHitStopTuning tuning;
    [SerializeField] float LowSpeed = 0.0f;
    [SerializeField] float MiddleSpeed = 200.0f;
    [SerializeField] float HighSpeed = 300.0f;
    [SerializeField] float LowStopScale = 0.5f;
    [SerializeField] float MiddleStopScale = 0.7f;
    [SerializeField] float HighStopScale = 1.0f;

    public enum StrengthType
    {
        Low,
        Middle,
        High,
    }

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Debug.LogWarning("Duplicate HitStopController was disabled.", this);
            enabled = false;
            return;
        }

        Instance = this;
        if (!GameplayTuningProvider.TryGet(out GameplayTuning gameplayTuning) ||
            gameplayTuning.Enemy?.HitStop == null)
        {
            Debug.LogError("HitStopController requires Enemy/HitStop settings in gameplay_tuning.asset and was disabled.", this);
            enabled = false;
            return;
        }

        tuning = gameplayTuning.Enemy.HitStop;
    }

    void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
        }
    }

    public void Play(float seconds, float timeScale = 0.0f)
    {
        if (!enabled || tuning == null || !tuning.Enabled)
        {
            return;
        }

        float duration = Mathf.Clamp(seconds, 0f, tuning.MaxDurationSeconds);
        if (duration <= 0f)
        {
            return;
        }

        GameplaySlowMotion.PlayHitStop(duration,timeScale);
    }
}
