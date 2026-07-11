using UnityEngine;

[DisallowMultipleComponent]
public sealed class GameplayHudView : MonoBehaviour
{
    public const string RESOURCE_PATH = "UI/gameplay_hud";

    [SerializeField] SpeedUI _speedUI;
    [SerializeField] EnemySensorUI _enemySensorUI;
    [SerializeField] BoostGaugeUI _boostGaugeUI;
    [SerializeField] EnemyProximitySensor _enemyProximitySensor;

    public bool IsConfigured =>
        _speedUI != null &&
        _enemySensorUI != null &&
        _boostGaugeUI != null &&
        _enemyProximitySensor != null;

    public void Bind(
        BikeController bikeController,
        PlayerShockwaveState shockwaveState,
        BikeBoostStack boostStack,
        Transform playerTransform
    )
    {
        if (!IsConfigured)
        {
            Debug.LogError("GameplayHudView: required prefab references are missing.", this);
            return;
        }

        _enemyProximitySensor.SetPlayer(playerTransform);
        _speedUI.SetController(bikeController);
        _speedUI.SetShockwaveState(shockwaveState);
        _enemySensorUI.SetSensor(_enemyProximitySensor);
        _enemySensorUI.SetShockwaveState(shockwaveState);
        _boostGaugeUI.SetBoostStack(boostStack);
    }

    void OnValidate()
    {
        if (_speedUI == null)
        {
            _speedUI = GetComponentInChildren<SpeedUI>(true);
        }

        if (_enemySensorUI == null)
        {
            _enemySensorUI = GetComponentInChildren<EnemySensorUI>(true);
        }

        if (_boostGaugeUI == null)
        {
            _boostGaugeUI = GetComponentInChildren<BoostGaugeUI>(true);
        }

        if (_enemyProximitySensor == null)
        {
            _enemyProximitySensor = GetComponent<EnemyProximitySensor>();
        }
    }
}
