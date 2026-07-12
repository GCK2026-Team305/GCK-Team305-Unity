using System.Collections.Generic;
using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(BikeController), typeof(Rigidbody))]
public sealed class BikeWheelDustController : MonoBehaviour
{
    const string DUST_PREFAB_RESOURCE_PATH = "Effects/fx_dust_tire_smoke";

    sealed class WheelDustState
    {
        public WheelCollider _wheel;
        public Transform _effectRoot;
        public ParticleSystem[] _particleSystems;
        public float[] _baseEmissionRates;
        public float _noiseSeed;
        public float _noiseDistance;
        public bool _isEmitting;
    }

    GameplayTuning.BikeDustTuning _tuning;

    readonly List<WheelDustState> _wheelDustStates = new List<WheelDustState>();

    Rigidbody _rigidbody;

    void Awake()
    {
        if (!GameplayTuningProvider.TryGet(out GameplayTuning gameplayTuning))
        {
            enabled = false;
            return;
        }

        _tuning = gameplayTuning.Bike.Dust;
        _rigidbody = GetComponent<Rigidbody>();
        CreateWheelEffects();
    }

    void LateUpdate()
    {
        if (_rigidbody == null)
        {
            StopAllEmission();
            return;
        }

        for (int i = 0; i < _wheelDustStates.Count; i++)
        {
            UpdateWheelEffect(_wheelDustStates[i]);
        }
    }

    void OnDisable()
    {
        StopAllEmission();
    }

    void CreateWheelEffects()
    {
        GameObject dustPrefab = Resources.Load<GameObject>(DUST_PREFAB_RESOURCE_PATH);
        if (dustPrefab == null)
        {
            Debug.LogError($"BikeWheelDustController: Resources/{DUST_PREFAB_RESOURCE_PATH} is missing; wheel dust was disabled.", this);
            enabled = false;
            return;
        }

        WheelCollider[] wheels = GetComponentsInChildren<WheelCollider>(true);
        if (wheels.Length == 0)
        {
            Debug.LogWarning("BikeWheelDustController: no WheelCollider was found; wheel dust was disabled.", this);
            enabled = false;
            return;
        }

        // Локальная +Z является направлением движения байка, поэтому минимальная Z принадлежит заднему колесу.
        WheelCollider rearWheel = FindRearWheel(wheels);
        if (rearWheel == null)
        {
            Debug.LogWarning("BikeWheelDustController: the rear WheelCollider could not be resolved; wheel dust was disabled.", this);
            enabled = false;
            return;
        }

        GameObject effect = Instantiate(dustPrefab);
        effect.name = $"{dustPrefab.name}_{rearWheel.name}";
        effect.transform.SetParent(transform, true);
        effect.transform.localScale *= _tuning.EffectScale;

        ParticleSystem[] particleSystems = effect.GetComponentsInChildren<ParticleSystem>(true);
        if (particleSystems.Length == 0)
        {
            Debug.LogError($"BikeWheelDustController: '{dustPrefab.name}' contains no ParticleSystem.", effect);
            Destroy(effect);
            enabled = false;
            return;
        }

        float[] baseEmissionRates = new float[particleSystems.Length];
        for (int particleIndex = 0; particleIndex < particleSystems.Length; particleIndex++)
        {
            ParticleSystem particleSystem = particleSystems[particleIndex];
            ParticleSystem.MainModule main = particleSystem.main;
            main.playOnAwake = false;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startSizeMultiplier *= _tuning.ParticleSizeMultiplier;
            main.startLifetimeMultiplier *= _tuning.ParticleLifetimeMultiplier;

            ParticleSystem.EmissionModule emission = particleSystem.emission;
            baseEmissionRates[particleIndex] = emission.rateOverTimeMultiplier;
            emission.enabled = false;
            particleSystem.Stop(false, ParticleSystemStopBehavior.StopEmittingAndClear);
        }

        _wheelDustStates.Add(new WheelDustState
        {
            _wheel = rearWheel,
            _effectRoot = effect.transform,
            _particleSystems = particleSystems,
            _baseEmissionRates = baseEmissionRates,
            _noiseSeed = GetNoiseSeed(rearWheel)
        });
    }

    void UpdateWheelEffect(WheelDustState state)
    {
        if (state._wheel == null || !state._wheel.enabled || !state._wheel.GetGroundHit(out WheelHit hit))
        {
            SetEmission(state, false, 0f);
            return;
        }

        Vector3 contactVelocity = _rigidbody.GetPointVelocity(hit.point);
        Vector3 surfaceVelocity = Vector3.ProjectOnPlane(contactVelocity, hit.normal);
        float speed = surfaceVelocity.magnitude;
        if (speed < _tuning.StartSpeedMps)
        {
            SetEmission(state, false, 0f);
            return;
        }

        state._noiseDistance += speed * Mathf.Max(0f, Time.deltaTime);

        Vector3 surfaceForward = surfaceVelocity.normalized;
        Vector3 surfaceRight = Vector3.Cross(hit.normal, surfaceForward).normalized;
        if (surfaceRight.sqrMagnitude < 0.0001f)
        {
            surfaceRight = Vector3.ProjectOnPlane(transform.right, hit.normal).normalized;
        }

        float lateralOffset = SampleSignedNoise(
            state._noiseSeed + 71f,
            state._noiseDistance,
            _tuning.PlacementNoiseFrequencyPerMeter) * _tuning.LateralJitter;
        float longitudinalOffset = SampleSignedNoise(
            state._noiseSeed + 113f,
            state._noiseDistance,
            _tuning.PlacementNoiseFrequencyPerMeter * 0.73f) * _tuning.LongitudinalJitter;
        float upwardDirectionWeight = SampleNoiseRange(
            _tuning.UpwardDirectionWeightRange,
            SampleNoise(state._noiseSeed + 157f, state._noiseDistance, _tuning.DirectionNoiseFrequencyPerMeter));

        Vector3 effectPosition = hit.point +
            hit.normal * _tuning.ContactOffset +
            surfaceRight * lateralOffset +
            surfaceForward * longitudinalOffset;
        state._effectRoot.SetPositionAndRotation(
            effectPosition,
            Quaternion.FromToRotation(
                Vector3.forward,
                GetEmissionDirection(surfaceVelocity, hit.normal, upwardDirectionWeight)));

        float speedFactor = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(_tuning.StartSpeedMps, _tuning.FullIntensitySpeedMps, speed));
        float baseEmissionMultiplier = Mathf.Lerp(
            _tuning.MinimumEmissionMultiplier,
            _tuning.MaximumEmissionMultiplier,
            speedFactor);
        float slowDensityMultiplier = SampleNoiseRange(
            _tuning.SlowDensityMultiplierRange,
            SampleNoise(state._noiseSeed + 11f, state._noiseDistance, _tuning.SlowDensityFrequencyPerMeter));
        float fastDensityMultiplier = SampleNoiseRange(
            _tuning.FastDensityMultiplierRange,
            SampleNoise(state._noiseSeed + 37f, state._noiseDistance, _tuning.FastDensityFrequencyPerMeter));
        float emissionMultiplier = baseEmissionMultiplier *
            slowDensityMultiplier *
            fastDensityMultiplier *
            GetSlipMultiplier(hit);
        SetEmission(state, true, emissionMultiplier);
    }

    Vector3 GetEmissionDirection(Vector3 surfaceVelocity, Vector3 surfaceNormal, float upwardDirectionWeight)
    {
        Vector3 backward = surfaceVelocity.sqrMagnitude > 0.0001f
            ? -surfaceVelocity.normalized
            : -Vector3.ProjectOnPlane(transform.forward, surfaceNormal).normalized;

        Vector3 direction = Vector3.Lerp(backward, surfaceNormal, Mathf.Clamp01(upwardDirectionWeight));
        return direction.sqrMagnitude > 0.0001f ? direction.normalized : surfaceNormal;
    }

    WheelCollider FindRearWheel(WheelCollider[] wheels)
    {
        WheelCollider rearWheel = null;
        float rearLocalPosition = float.PositiveInfinity;

        for (int i = 0; i < wheels.Length; i++)
        {
            WheelCollider wheel = wheels[i];
            if (wheel == null)
            {
                continue;
            }

            float localPosition = transform.InverseTransformPoint(wheel.transform.position).z;
            if (localPosition < rearLocalPosition)
            {
                rearLocalPosition = localPosition;
                rearWheel = wheel;
            }
        }

        return rearWheel;
    }

    float GetNoiseSeed(WheelCollider wheel)
    {
        Vector3 localPosition = transform.InverseTransformPoint(wheel.transform.position);
        return Mathf.Abs(
            localPosition.x * 12.9898f +
            localPosition.y * 78.233f +
            localPosition.z * 37.719f) + 1f;
    }

    float GetSlipMultiplier(WheelHit hit)
    {
        float combinedSlip = Mathf.Abs(hit.forwardSlip) + Mathf.Abs(hit.sidewaysSlip);
        if (float.IsNaN(combinedSlip) || float.IsInfinity(combinedSlip))
        {
            combinedSlip = 0f;
        }

        float slipFactor = Mathf.Clamp01(combinedSlip * _tuning.SlipSensitivity);
        return 1f + slipFactor * _tuning.MaximumSlipBoost;
    }

    static float SampleNoise(float seed, float distance, float frequencyPerMeter)
    {
        return Mathf.PerlinNoise(seed, distance * Mathf.Max(0f, frequencyPerMeter));
    }

    static float SampleSignedNoise(float seed, float distance, float frequencyPerMeter)
    {
        return SampleNoise(seed, distance, frequencyPerMeter) * 2f - 1f;
    }

    static float SampleNoiseRange(Vector2 range, float noise)
    {
        return Mathf.Lerp(Mathf.Min(range.x, range.y), Mathf.Max(range.x, range.y), noise);
    }

    static void SetEmission(WheelDustState state, bool isEmissionEnabled, float emissionMultiplier)
    {
        for (int i = 0; i < state._particleSystems.Length; i++)
        {
            ParticleSystem particleSystem = state._particleSystems[i];
            if (particleSystem == null)
            {
                continue;
            }

            ParticleSystem.EmissionModule emission = particleSystem.emission;
            emission.rateOverTimeMultiplier = state._baseEmissionRates[i] * emissionMultiplier;
            emission.enabled = isEmissionEnabled;

            if (isEmissionEnabled && !state._isEmitting)
            {
                particleSystem.Play(false);
            }
            else if (!isEmissionEnabled && state._isEmitting)
            {
                particleSystem.Stop(false, ParticleSystemStopBehavior.StopEmitting);
            }
        }

        state._isEmitting = isEmissionEnabled;
    }

    void StopAllEmission()
    {
        for (int i = 0; i < _wheelDustStates.Count; i++)
        {
            SetEmission(_wheelDustStates[i], false, 0f);
        }
    }
}
