using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(BikeController))]
public sealed class BikeSoundController : MonoBehaviour
{
    BikeController _bikeController;
    GameplaySoundTuning _soundTuning;
    SoundLoopHandle _engineHandle = SoundLoopHandle.Invalid;

    void Awake()
    {
        _bikeController = GetComponent<BikeController>();
        if (GameplayTuningProvider.TryGet(out GameplayTuning gameplayTuning))
        {
            _soundTuning = gameplayTuning.Sound;
        }
    }

    void OnEnable()
    {
        GameStartManager.GameStarted -= HandleGameStarted;
        GameStartManager.GameStarted += HandleGameStarted;

        if (GameStartManager.IsGameStarted)
        {
            StartEngine();
        }
    }

    void OnDisable()
    {
        GameStartManager.GameStarted -= HandleGameStarted;
        StopEngine();
    }

    void OnDestroy()
    {
        StopEngine();
    }

    void Update()
    {
        if (_bikeController == null ||
            _soundTuning == null ||
            !_bikeController.enabled ||
            _bikeController.IsGoalReached ||
            !GameStartManager.IsGameStarted)
        {
            StopEngine();
            return;
        }

        if (!_engineHandle.IsValid)
        {
            StartEngine();
        }

        float maximumSpeedMps = Mathf.Max(0.01f, _bikeController.MaxSpeed / 3.6f);
        float normalizedSpeed = Mathf.Clamp01(_bikeController.CurrentSpeedMps / maximumSpeedMps);
        float pitch = Mathf.Lerp(
            _soundTuning.EngineMinimumPitch,
            _soundTuning.EngineMaximumPitch,
            normalizedSpeed
        );
        float volume = Mathf.Lerp(
            _soundTuning.EngineMinimumVolume,
            _soundTuning.EngineMaximumVolume,
            normalizedSpeed
        );
        SoundManager.Instance?.UpdateLoop(
            _engineHandle,
            transform.position,
            volume,
            pitch
        );
    }

    void HandleGameStarted()
    {
        StartEngine();
    }

    void StartEngine()
    {
        if (_engineHandle.IsValid || SoundManager.Instance == null)
        {
            return;
        }

        _engineHandle = SoundManager.Instance.StartLoop(
            SoundCueType.BikeEngine,
            transform
        );
    }

    void StopEngine()
    {
        if (!_engineHandle.IsValid)
        {
            return;
        }

        SoundManager.Instance?.StopLoop(_engineHandle);
        _engineHandle = SoundLoopHandle.Invalid;
    }
}
