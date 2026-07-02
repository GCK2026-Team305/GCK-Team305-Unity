using System.Collections.Generic;
using UnityEngine;

public class SpeedAura : MonoBehaviour
{
    private const string PLAYER_TAG = "Player";
    private const string PLAYER_AURA_TAG = "PlayerAura";

    [System.Serializable]
    private class AuraParticleSizeSettings
    {
        [SerializeField] private ParticleSystem _auraParticleSystem;
        [SerializeField] private Vector3 _minStartSize = Vector3.zero;
        [SerializeField] private Vector3 _maxStartSize = Vector3.one;

        public ParticleSystem AuraParticleSystem => _auraParticleSystem;
        public Vector3 MinStartSize => _minStartSize;
        public Vector3 MaxStartSize => _maxStartSize;
    }

    [SerializeField]
    private List<AuraParticleSizeSettings> _auraParticleSizeSettingsList
        = new List<AuraParticleSizeSettings>();

    [SerializeField] private float _auraStartSpeedKmh = 100.0f;
    [SerializeField] private float _auraMaxSpeedKmh = 300.0f;
    [SerializeField] private float _auraSmooth = 8.0f;

    [SerializeField] private float _auraMinColliderRadius = 1.0f;
    [SerializeField] private float _auraMaxColliderRadius = 3.0f;

    private readonly List<Vector3> _currentStartSizes = new List<Vector3>();

    private Rigidbody _bikeRigidbody;
    private BikeController _auraBikeController;
    private CapsuleCollider _playerAuraCapsuleCollider;

    private bool _isAuraVisible;
    private float _currentAuraColliderRadius;

    private void Start()
    {
        InitializeCurrentStartSizes();
        SetPlayerRigidbody();
        SetPlayerAuraCapsuleCollider();
        SetBikeController();
        StopAuraParticles();

        _currentAuraColliderRadius = _auraMinColliderRadius;
    }

    private void Update()
    {
        if (_bikeRigidbody == null)
        {
            return;
        }

        float kmhSpeed = _bikeRigidbody.linearVelocity.magnitude * 3.6f;
        bool shouldShowAura = kmhSpeed >= _auraStartSpeedKmh;

        float speedRate = Mathf.InverseLerp(
            _auraStartSpeedKmh,
            _auraMaxSpeedKmh,
            kmhSpeed
        );

        ApplyAuraParticleStartSizes(speedRate, shouldShowAura);
        ApplyAuraColliderRadius(speedRate, shouldShowAura);
    }

    private void InitializeCurrentStartSizes()
    {
        _currentStartSizes.Clear();

        for (int i = 0; i < _auraParticleSizeSettingsList.Count; i++)
        {
            _currentStartSizes.Add(Vector3.zero);
        }
    }

    private void ApplyAuraParticleStartSizes(float speedRate, bool shouldShowAura)
    {
        bool hasJustBecomeVisible = shouldShowAura && !_isAuraVisible;

        for (int i = 0; i < _auraParticleSizeSettingsList.Count; i++)
        {
            AuraParticleSizeSettings auraParticleSizeSettings = _auraParticleSizeSettingsList[i];

            if (auraParticleSizeSettings == null || auraParticleSizeSettings.AuraParticleSystem == null)
            {
                continue;
            }

            Vector3 targetStartSize = Vector3.Lerp(
                auraParticleSizeSettings.MinStartSize,
                auraParticleSizeSettings.MaxStartSize,
                speedRate
            );

            if (!shouldShowAura)
            {
                targetStartSize = Vector3.zero;
            }

            if (hasJustBecomeVisible)
            {
                _currentStartSizes[i] = auraParticleSizeSettings.MinStartSize;

                auraParticleSizeSettings.AuraParticleSystem.Clear();
                auraParticleSizeSettings.AuraParticleSystem.Play();
            }

            _currentStartSizes[i] = Vector3.Lerp(
                _currentStartSizes[i],
                targetStartSize,
                Time.deltaTime * _auraSmooth
            );

            SetParticleStartSize3D(
                auraParticleSizeSettings.AuraParticleSystem,
                _currentStartSizes[i]
            );

            if (!shouldShowAura)
            {
                auraParticleSizeSettings.AuraParticleSystem.Stop();
            }
        }

        _isAuraVisible = shouldShowAura;
    }

    private void ApplyAuraColliderRadius(float speedRate, bool shouldShowAura)
    {
        if (_playerAuraCapsuleCollider == null)
        {
            return;
        }

        _playerAuraCapsuleCollider.enabled = shouldShowAura;

        if (!shouldShowAura)
        {
            return;
        }

        float targetRadius = Mathf.Lerp(
            _auraMinColliderRadius,
            _auraMaxColliderRadius,
            speedRate
        );

        _currentAuraColliderRadius = Mathf.Lerp(
            _currentAuraColliderRadius,
            targetRadius,
            Time.deltaTime * _auraSmooth
        );

        _playerAuraCapsuleCollider.radius = _currentAuraColliderRadius;
    }

    private void SetParticleStartSize3D(ParticleSystem auraParticleSystem, Vector3 startSize)
    {
        ParticleSystem.MainModule mainModule = auraParticleSystem.main;

        mainModule.startSize3D = true;
        mainModule.startSizeX = new ParticleSystem.MinMaxCurve(startSize.x);
        mainModule.startSizeY = new ParticleSystem.MinMaxCurve(startSize.y);
        mainModule.startSizeZ = new ParticleSystem.MinMaxCurve(startSize.z);
    }

    private void StopAuraParticles()
    {
        for (int i = 0; i < _auraParticleSizeSettingsList.Count; i++)
        {
            AuraParticleSizeSettings auraParticleSizeSettings = _auraParticleSizeSettingsList[i];

            if (auraParticleSizeSettings == null || auraParticleSizeSettings.AuraParticleSystem == null)
            {
                continue;
            }

            auraParticleSizeSettings.AuraParticleSystem.Stop();
            auraParticleSizeSettings.AuraParticleSystem.Clear();
        }
    }

    private void SetPlayerRigidbody()
    {
        GameObject player = GameObject.FindWithTag(PLAYER_TAG);

        if (player == null)
        {
            Debug.LogError("Playerタグのオブジェクトが見つかりません");
            return;
        }

        _bikeRigidbody = player.GetComponent<Rigidbody>();

        if (_bikeRigidbody == null)
        {
            _bikeRigidbody = player.GetComponentInParent<Rigidbody>();
        }

        if (_bikeRigidbody == null)
        {
            _bikeRigidbody = player.GetComponentInChildren<Rigidbody>();
        }

        if (_bikeRigidbody == null)
        {
            Debug.LogError("PlayerからRigidbodyを取得できませんでした");
        }
    }

    private void SetBikeController()
    {
        GameObject player = GameObject.FindWithTag(PLAYER_TAG);

        if (player == null)
        {
            return;
        }

        _auraBikeController = player.GetComponent<BikeController>();

        if (_auraBikeController == null)
        {
            _auraBikeController = player.GetComponentInParent<BikeController>();
        }

        if (_auraBikeController == null)
        {
            _auraBikeController = player.GetComponentInChildren<BikeController>();
        }

        if (_auraBikeController != null)
        {
            _auraMaxSpeedKmh = _auraBikeController.MaxSpeed;
        }
    }

    private void SetPlayerAuraCapsuleCollider()
    {
        GameObject playerAura = GameObject.FindWithTag(PLAYER_AURA_TAG);

        if (playerAura == null)
        {
            Debug.LogError("PlayerAuraタグのオブジェクトが見つかりません");
            return;
        }

        _playerAuraCapsuleCollider = playerAura.GetComponent<CapsuleCollider>();

        if (_playerAuraCapsuleCollider == null)
        {
            Debug.LogError("PlayerAuraタグのオブジェクトからCapsuleColliderを取得できませんでした");
            return;
        }

        _playerAuraCapsuleCollider.enabled = false;
        _playerAuraCapsuleCollider.radius = _auraMinColliderRadius;
    }
}