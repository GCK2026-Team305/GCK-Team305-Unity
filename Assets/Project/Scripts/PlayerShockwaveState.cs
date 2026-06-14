using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(Rigidbody))]
public class PlayerShockwaveState : MonoBehaviour
{
    const float KilometersPerHourPerMeterPerSecond = 3.6f;

    // ミカより：衝撃波と突破判定で共有する速度しきい値
    [SerializeField, Min(0f)] float requiredSpeedKmh = 100f;
    [SerializeField, Min(0f)] float maxShockwaveSpeedKmh = 300f;

    Rigidbody rb;

    public float CurrentSpeedMps => rb != null ? rb.linearVelocity.magnitude : 0f;
    public float CurrentSpeedKmh => CurrentSpeedMps * KilometersPerHourPerMeterPerSecond;
    public float RequiredSpeedKmh => requiredSpeedKmh;
    public float MaxShockwaveSpeedKmh => Mathf.Max(requiredSpeedKmh, maxShockwaveSpeedKmh);
    public bool CanBreakThroughEnemies => CurrentSpeedKmh >= requiredSpeedKmh;

    public float ShockwaveRatio
    {
        get
        {
            // ミカより：最大速度と必要速度が同じ時の保険
            if (MaxShockwaveSpeedKmh <= requiredSpeedKmh)
            {
                return CanBreakThroughEnemies ? 1f : 0f;
            }

            return Mathf.InverseLerp(requiredSpeedKmh, MaxShockwaveSpeedKmh, CurrentSpeedKmh);
        }
    }

    void Awake()
    {
        rb = GetComponent<Rigidbody>();
    }

    void OnValidate()
    {
        requiredSpeedKmh = Mathf.Max(0f, requiredSpeedKmh);
        maxShockwaveSpeedKmh = Mathf.Max(requiredSpeedKmh, maxShockwaveSpeedKmh);
    }
}
