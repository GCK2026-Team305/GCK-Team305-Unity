using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(Rigidbody))]
public class PlayerShockwaveState : MonoBehaviour
{
    const float KilometersPerHourPerMeterPerSecond = 3.6f;

    Rigidbody rb;
    GameplayTuning.PlayerShockwaveTuning tuning;

    public float CurrentSpeedMps => rb != null ? rb.linearVelocity.magnitude : 0f;
    public float CurrentSpeedKmh => CurrentSpeedMps * KilometersPerHourPerMeterPerSecond;
    public float RequiredSpeedKmh => tuning != null ? tuning.RequiredSpeedKmh : 0f;
    public float MaxShockwaveSpeedKmh => tuning != null ? tuning.MaxShockwaveSpeedKmh : 0f;
    public bool CanBreakThroughEnemies => tuning != null && CurrentSpeedKmh >= tuning.RequiredSpeedKmh;

    public float ShockwaveRatio
    {
        get
        {
            if (tuning == null)
            {
                return 0f;
            }

            // ミカより：最大速度と必要速度が同じ時の保険
            if (MaxShockwaveSpeedKmh <= tuning.RequiredSpeedKmh)
            {
                return CanBreakThroughEnemies ? 1f : 0f;
            }

            return Mathf.InverseLerp(tuning.RequiredSpeedKmh, MaxShockwaveSpeedKmh, CurrentSpeedKmh);
        }
    }

    void Awake()
    {
        if (!GameplayTuningProvider.TryGet(out GameplayTuning gameplayTuning))
        {
            enabled = false;
            return;
        }

        tuning = gameplayTuning.Player.Shockwave;
        rb = GetComponent<Rigidbody>();
    }
}
