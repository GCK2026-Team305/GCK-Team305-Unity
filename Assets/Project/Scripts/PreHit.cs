using UnityEngine;
using static HitStopController;

// 高速走行時に衝突を通り過ぎて見えないよう、距離で先行ヒットストップを要求する。
public sealed class PreHit : MonoBehaviour
{
    bool hasTriggered;
    BikeController bike;
    GameplayTuning.EnemyHitStopTuning tuning;
    HitStopController.StrengthType strength;
    void Awake()
    {
        if (!GameplayTuningProvider.TryGet(out GameplayTuning gameplayTuning) ||
            gameplayTuning.Enemy?.HitStop == null)
        {
            Debug.LogError("PreHit requires Enemy/HitStop settings in gameplay_tuning.asset and was disabled.", this);
            enabled = false;
            return;
        }

        tuning = gameplayTuning.Enemy.HitStop;
        if (!tuning.Enabled)
        {
            enabled = false;
            return;
        }

        bike = FindAnyObjectByType<BikeController>();
        if (bike == null)
        {
            Debug.LogError("PreHit could not find a BikeController and was disabled.", this);
            enabled = false;
        }
    }

    void Update()
    {
        if (hasTriggered)
        {
            return;
        }

        float maxSpeedMps = bike.CurrentSpeedMps * 3.6f;
        if (maxSpeedMps > tuning.LowSpeed)
            strength = HitStopController.StrengthType.Low;
        if (maxSpeedMps > tuning.MiddleSpeed)
            strength = HitStopController.StrengthType.Middle;
        if (maxSpeedMps > tuning.HighSpeed)
            strength = HitStopController.StrengthType.High;
        float timeScale = strength switch
        {
            StrengthType.Low => 1.0f - tuning.LowTimeScale,
            StrengthType.Middle => 1.0f - tuning.MiddleTimeScale,
            StrengthType.High => 1.0f - tuning.HighTimeScale,
            _ => 0.0f
        };
        // Debug.Log(timeScale);
        float triggerDistance = tuning.TriggerDistanceMeters;
        Vector3 offset = bike.transform.position - transform.position;
        if (offset.sqrMagnitude < triggerDistance * triggerDistance)
        {
            TryPreHit();
        }
    }

    void TryPreHit()
    {
        HitStopController controller = HitStopController.Instance;
        if (controller == null)
        {
            Debug.LogError("PreHit could not find HitStopController.Instance and was disabled.", this);
            enabled = false;
            return;
        }

        hasTriggered = true;

        // BikeController.MaxSpeedはkm/h、CurrentSpeedMpsはm/s。
        //float maxSpeedMps = bike.MaxSpeed / 3.6f;
        //float speedRate = maxSpeedMps > 0f
        //    ? Mathf.Clamp01(bike.CurrentSpeedMps / maxSpeedMps)
        //    : 0f;
        float maxSpeedMps = bike.CurrentSpeedMps * 3.6f;

        if (maxSpeedMps > tuning.LowSpeed)
            strength = HitStopController.StrengthType.Low;
        if (maxSpeedMps > tuning.MiddleSpeed)
            strength = HitStopController.StrengthType.Middle;
        if (maxSpeedMps > tuning.HighSpeed)
            strength = HitStopController.StrengthType.High;
        float timeScale = strength switch
        {
            StrengthType.Low => 1.0f - tuning.LowTimeScale,
            StrengthType.Middle => 1.0f - tuning.MiddleTimeScale,
            StrengthType.High => 1.0f - tuning.HighTimeScale,
            _ => 0.0f
        };


        controller.Play(tuning.MaxDurationSeconds, timeScale);
    }
}
