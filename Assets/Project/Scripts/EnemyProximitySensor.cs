using UnityEngine;

[DisallowMultipleComponent]
public class EnemyProximitySensor : MonoBehaviour
{
    [SerializeField] Transform playerTransform;
    [SerializeField] string enemyTag = "Enemy";
    GameplayTuning.EnemyProximityTuning tuning;

    Transform target;
    float currentDistanceMeters;
    EnemyProximityLevel currentLevel = EnemyProximityLevel.None;
    float nextRefreshTime;

    public bool HasTarget => target != null;
    public Transform Target => target;
    public float CurrentDistanceMeters => currentDistanceMeters;
    public EnemyProximityLevel CurrentLevel => currentLevel;
    public float CautionDistance => tuning != null ? tuning.CautionDistance : 0f;
    public float DangerDistance => tuning != null ? tuning.DangerDistance : 0f;
    public float ProximityRatio
    {
        get
        {
            if (!HasTarget || tuning == null)
            {
                return 0f;
            }

            if (tuning.CautionDistance <= tuning.DangerDistance)
            {
                return currentDistanceMeters <= tuning.DangerDistance ? 1f : 0f;
            }

            return Mathf.InverseLerp(tuning.CautionDistance, tuning.DangerDistance, currentDistanceMeters);
        }
    }

    public void SetPlayer(Transform player)
    {
        playerTransform = player;
        ForceRefresh();
    }

    public void ForceRefresh()
    {
        nextRefreshTime = 0f;
        RefreshTarget();
    }

    void Awake()
    {
        if (!GameplayTuningProvider.TryGet(out GameplayTuning gameplayTuning))
        {
            enabled = false;
            return;
        }

        tuning = gameplayTuning.Enemy.Proximity;
        ResolvePlayerReference();
        RefreshTarget();
    }

    void Update()
    {
        if (Time.time < nextRefreshTime)
        {
            return;
        }

        RefreshTarget();
    }

    void RefreshTarget()
    {
        nextRefreshTime = Time.time + tuning.UpdateInterval;

        ResolvePlayerReference();
        if (playerTransform == null)
        {
            ClearTarget();
            return;
        }

        GameObject[] enemies;
        try
        {
            enemies = GameObject.FindGameObjectsWithTag(enemyTag);
        }
        catch (UnityException)
        {
            ClearTarget();
            return;
        }

        Transform nearestTarget = null;
        float nearestDistance = float.MaxValue;
        Vector3 playerPosition = playerTransform.position;
        Vector2 playerPositionXZ = new Vector2(playerPosition.x, playerPosition.z);

        for (int i = 0; i < enemies.Length; i++)
        {
            GameObject enemy = enemies[i];
            if (enemy == null || !enemy.activeInHierarchy)
            {
                continue;
            }

            Transform enemyTransform = enemy.transform;
            float forwardDistance = enemyTransform.position.z - playerPosition.z;
            if (forwardDistance < -tuning.BehindIgnoreDistance)
            {
                continue;
            }

            Vector3 enemyPosition = enemyTransform.position;
            float horizontalDistance = Vector2.Distance(
                playerPositionXZ,
                new Vector2(enemyPosition.x, enemyPosition.z)
            );

            if (horizontalDistance >= nearestDistance)
            {
                continue;
            }

            nearestDistance = horizontalDistance;
            nearestTarget = enemyTransform;
        }

        if (nearestTarget == null)
        {
            ClearTarget();
            return;
        }

        target = nearestTarget;
        currentDistanceMeters = nearestDistance;
        currentLevel = ResolveLevel(nearestDistance);
    }

    void ResolvePlayerReference()
    {
        if (playerTransform != null)
        {
            return;
        }

        PlayerShockwaveState shockwaveState = FindFirstObjectByType<PlayerShockwaveState>();
        if (shockwaveState != null)
        {
            playerTransform = shockwaveState.transform;
            return;
        }

        BikeController bikeController = FindFirstObjectByType<BikeController>();
        if (bikeController != null)
        {
            playerTransform = bikeController.transform;
        }
    }

    EnemyProximityLevel ResolveLevel(float distanceMeters)
    {
        if (distanceMeters <= tuning.DangerDistance)
        {
            return EnemyProximityLevel.Danger;
        }

        if (distanceMeters <= tuning.CautionDistance)
        {
            return EnemyProximityLevel.Caution;
        }

        return EnemyProximityLevel.Safe;
    }

    void ClearTarget()
    {
        target = null;
        currentDistanceMeters = 0f;
        currentLevel = EnemyProximityLevel.None;
    }

}
