using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(BikeController))]
public sealed class BikeSoundController : MonoBehaviour
{
    const float MOVEMENT_THRESHOLD_MPS = 0.1f;

    BikeController _bikeController;
    GameplaySoundTuning _soundTuning;
    SoundLoopHandle _idleHandle = SoundLoopHandle.Invalid;
    SoundLoopHandle _engineHandle = SoundLoopHandle.Invalid;
    bool _hasStartedMoving;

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
        GameStartManager.StartSequenceStarted -= HandleStartSequenceStarted;
        GameStartManager.StartSequenceStarted += HandleStartSequenceStarted;
        _hasStartedMoving = GameStartManager.IsGameStarted &&
            _bikeController != null &&
            _bikeController.CurrentSpeedMps > MOVEMENT_THRESHOLD_MPS;
        if (GameStartManager.IsStartSequenceActive)
        {
            if (_hasStartedMoving)
            {
                StartEngine();
            }
            else
            {
                StartIdleEngine();
            }
        }
    }

    void OnDisable()
    {
        GameStartManager.StartSequenceStarted -= HandleStartSequenceStarted;
        StopAllEngineSounds();
    }

    void OnDestroy()
    {
        StopAllEngineSounds();
    }

    void Update()
    {
        if (_bikeController == null ||
            _soundTuning == null ||
            _bikeController.IsGoalReached ||
            !GameStartManager.IsStartSequenceActive ||
            (GameStartManager.IsGameStarted && !_bikeController.enabled))
        {
            StopAllEngineSounds();
            return;
        }

        if (!_hasStartedMoving &&
            GameStartManager.IsGameStarted &&
            _bikeController.CurrentSpeedMps > MOVEMENT_THRESHOLD_MPS)
        {
            _hasStartedMoving = true;
            StopIdleEngine();
            StartEngine();
        }

        if (!_hasStartedMoving)
        {
            StartIdleEngine();
            return;
        }

        if (!_engineHandle.IsValid)
        {
            StartEngine();
        }

        float maximumSpeedMps = Mathf.Max(0.01f, _bikeController.MaxSpeed / 3.6f);
        float normalizedSpeed = GameStartManager.IsGameStarted
            ? Mathf.Clamp01(_bikeController.CurrentSpeedMps / maximumSpeedMps)
            : 0f;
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

    void HandleStartSequenceStarted()
    {
        _hasStartedMoving = false;
        StopEngine();
        StartIdleEngine();
    }

    void StartIdleEngine()
    {
        if (_idleHandle.IsValid || SoundManager.Instance == null)
        {
            return;
        }

        _idleHandle = SoundManager.Instance.StartLoop(
            SoundCueType.StartBike,
            transform
        );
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

    void StopIdleEngine()
    {
        if (!_idleHandle.IsValid)
        {
            return;
        }

        SoundManager.Instance?.StopLoop(_idleHandle);
        _idleHandle = SoundLoopHandle.Invalid;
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

    void StopAllEngineSounds()
    {
        StopIdleEngine();
        StopEngine();
    }
}
