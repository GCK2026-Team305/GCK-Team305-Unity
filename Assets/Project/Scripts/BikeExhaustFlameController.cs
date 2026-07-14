using System.Collections.Generic;
using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(BikeController), typeof(BikeBoostStack))]
public sealed class BikeExhaustFlameController : MonoBehaviour
{
    const int EXPECTED_EFFECT_ROOT_COUNT = 2;

    sealed class ParticleState
    {
        public ParticleSystem _particleSystem;
        public float _baseEmissionRateOverTime;
        public float _baseEmissionRateOverDistance;
        public float _baseStartSpeed;
        public float _baseSimulationSpeed;
    }

    sealed class EffectRootState
    {
        public Transform _transform;
        public Vector3 _baseLocalScale;
    }

    [Header("Bindings")]
    [SerializeField] BikeController _bikeController;
    [SerializeField] BikeBoostStack _bikeBoostStack;
    [SerializeField] Transform[] _effectRoots = new Transform[EXPECTED_EFFECT_ROOT_COUNT];

    readonly List<ParticleState> _particleStates = new List<ParticleState>();
    readonly List<EffectRootState> _effectRootStates = new List<EffectRootState>();

    GameplayTuning.BikeExhaustSettings _tuning;
    bool _isEmitting;

    public int EffectRootCount => _effectRoots != null ? _effectRoots.Length : 0;
    public int ParticleSystemCount => _particleStates.Count;
    public bool IsEmitting => _isEmitting;

    void Awake()
    {
        if (!GameplayTuningProvider.TryGet(out GameplayTuning gameplayTuning))
        {
            enabled = false;
            return;
        }

        _tuning = gameplayTuning.Bike.Exhaust;
        _bikeController ??= GetComponent<BikeController>();
        _bikeBoostStack ??= GetComponent<BikeBoostStack>();

        string configurationError = CacheParticleSystems();
        if (configurationError != null)
        {
            Debug.LogError($"BikeExhaustFlameController: {configurationError} Exhaust flames were disabled.", this);
            StopAndClear();
            enabled = false;
            return;
        }

        StopAndClear();
    }

    void Update()
    {
        if (!CanEmit())
        {
            SetEmission(false, 0f, false);
            return;
        }

        float speedFactor = Mathf.SmoothStep(
            0f,
            1f,
            Mathf.InverseLerp(
                _tuning.StartSpeedMps,
                _tuning.FullIntensitySpeedMps,
                _bikeController.CurrentSpeedMps));
        float emissionMultiplier = Mathf.Lerp(
            _tuning.MinimumEmissionMultiplier,
            _tuning.MaximumEmissionMultiplier,
            speedFactor);
        bool isInvincible = _bikeBoostStack.IsInvincible;
        SetEmission(true, emissionMultiplier, isInvincible);
    }

    void OnDisable()
    {
        StopAndClear();
    }

    bool CanEmit()
    {
        return GameStartManager.IsGameStarted &&
            !PauseManager.IsPaused &&
            _bikeController != null &&
            _bikeController.enabled &&
            !_bikeController.IsGoalReached &&
            _bikeController.CurrentSpeedMps >= _tuning.StartSpeedMps;
    }

    string CacheParticleSystems()
    {
        _particleStates.Clear();
        _effectRootStates.Clear();

        if (_bikeController == null || _bikeBoostStack == null)
        {
            return "BikeController and BikeBoostStack bindings are required.";
        }
        if (_effectRoots == null || _effectRoots.Length != EXPECTED_EFFECT_ROOT_COUNT)
        {
            return $"exactly {EXPECTED_EFFECT_ROOT_COUNT} effect roots are required.";
        }

        HashSet<Transform> uniqueRoots = new HashSet<Transform>();
        for (int rootIndex = 0; rootIndex < _effectRoots.Length; rootIndex++)
        {
            Transform effectRoot = _effectRoots[rootIndex];
            if (effectRoot == null)
            {
                return $"effect root {rootIndex} is missing.";
            }
            if (!uniqueRoots.Add(effectRoot))
            {
                return "the same effect root is assigned more than once.";
            }

            _effectRootStates.Add(new EffectRootState
            {
                _transform = effectRoot,
                _baseLocalScale = effectRoot.localScale
            });

            ParticleSystem[] particleSystems = effectRoot.GetComponentsInChildren<ParticleSystem>(true);
            if (particleSystems.Length == 0)
            {
                return $"effect root '{effectRoot.name}' contains no ParticleSystem.";
            }

            for (int particleIndex = 0; particleIndex < particleSystems.Length; particleIndex++)
            {
                ParticleSystem particleSystem = particleSystems[particleIndex];
                ParticleSystem.MainModule main = particleSystem.main;
                ParticleSystem.EmissionModule emission = particleSystem.emission;
                main.playOnAwake = false;

                _particleStates.Add(new ParticleState
                {
                    _particleSystem = particleSystem,
                    _baseEmissionRateOverTime = emission.rateOverTimeMultiplier,
                    _baseEmissionRateOverDistance = emission.rateOverDistanceMultiplier,
                    _baseStartSpeed = main.startSpeedMultiplier,
                    _baseSimulationSpeed = main.simulationSpeed
                });
            }
        }

        return null;
    }

    void SetEmission(bool isEmissionRequested, float baseEmissionMultiplier, bool isInvincible)
    {
        if (!isEmissionRequested)
        {
            if (_isEmitting)
            {
                StopAndClear();
            }
            return;
        }

        float invincibleEmissionMultiplier = isInvincible ? _tuning.InvincibleEmissionMultiplier : 1f;
        float speedMultiplier = isInvincible ? _tuning.InvincibleSpeedMultiplier : 1f;
        float simulationSpeedMultiplier = isInvincible ? _tuning.InvincibleSimulationSpeedMultiplier : 1f;
        ApplyEffectRootScale(isInvincible);

        for (int i = 0; i < _particleStates.Count; i++)
        {
            ParticleState state = _particleStates[i];
            ParticleSystem particleSystem = state._particleSystem;
            if (particleSystem == null)
            {
                continue;
            }

            ParticleSystem.MainModule main = particleSystem.main;
            main.startSpeedMultiplier = state._baseStartSpeed * speedMultiplier;
            main.simulationSpeed = state._baseSimulationSpeed * simulationSpeedMultiplier;

            ParticleSystem.EmissionModule emission = particleSystem.emission;
            float finalEmissionMultiplier = baseEmissionMultiplier * invincibleEmissionMultiplier;
            emission.rateOverTimeMultiplier = state._baseEmissionRateOverTime * finalEmissionMultiplier;
            emission.rateOverDistanceMultiplier = state._baseEmissionRateOverDistance * finalEmissionMultiplier;
            emission.enabled = true;

            if (!_isEmitting)
            {
                particleSystem.Play(false);
            }
        }

        _isEmitting = true;
    }

    void ApplyEffectRootScale(bool isInvincible)
    {
        float thicknessMultiplier = isInvincible ? _tuning.InvincibleThicknessMultiplier : 1f;
        float lengthMultiplier = isInvincible ? _tuning.InvincibleLengthMultiplier : 1f;
        Vector3 scaleMultiplier = new Vector3(
            thicknessMultiplier,
            thicknessMultiplier,
            lengthMultiplier);

        for (int i = 0; i < _effectRootStates.Count; i++)
        {
            EffectRootState state = _effectRootStates[i];
            if (state._transform != null)
            {
                state._transform.localScale = Vector3.Scale(state._baseLocalScale, scaleMultiplier);
            }
        }
    }

    void StopAndClear()
    {
        for (int i = 0; i < _particleStates.Count; i++)
        {
            ParticleSystem particleSystem = _particleStates[i]._particleSystem;
            if (particleSystem == null)
            {
                continue;
            }

            ParticleSystem.EmissionModule emission = particleSystem.emission;
            emission.enabled = false;
            particleSystem.Stop(false, ParticleSystemStopBehavior.StopEmittingAndClear);
        }

        ApplyEffectRootScale(false);
        _isEmitting = false;
    }
}
