using UnityEngine;

// ヒットストップ要求をGameplaySlowMotionへ中継する。
public sealed class HitStopController : MonoBehaviour
{
    public static HitStopController Instance { get; private set; }

    GameplayTuning.EnemyHitStopTuning _tuning;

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

        _tuning = gameplayTuning.Enemy.HitStop;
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
        CameraShakeController cameraShake = CameraShakeController.Instance;
        if (cameraShake == null)
        {
            Debug.LogError("HitStopController could not find CameraShakeController.Instance and was disabled.", this);
            return;
        }
        if (!enabled || _tuning == null || !_tuning.Enabled)
        {
            return;
        }

        float duration = Mathf.Clamp(seconds, 0f, _tuning.MaxDurationSeconds);
        if (duration <= 0f)
        {
            return;
        }

        float strength = Mathf.Clamp01(duration / Mathf.Max(0.01f, _tuning.MaxDurationSeconds));
        SoundManager.Instance?.PlaySe(
            SoundCueType.PlayerAttack,
            Mathf.Lerp(0.65f, 1f, strength),
            Mathf.Lerp(0.9f, 1.15f, strength)
        );
        cameraShake.Play(duration, _tuning.CameraShakePow);

        GameplaySlowMotion.PlayHitStop(duration, timeScale);
    }
}
