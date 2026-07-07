using UnityEngine;

[DisallowMultipleComponent]
public class EnemyProximitySensor : MonoBehaviour
{
    [SerializeField] Transform playerTransform;
    [SerializeField] string enemyTag = "Enemy";
    [SerializeField, Min(0.01f)] float updateInterval = 0.1f;
    [SerializeField, Min(0f)] float cautionDistance = 200f;
    [SerializeField, Min(0f)] float dangerDistance = 80f;
    [SerializeField, Min(0f)] float behindIgnoreDistance = 5f;

    Transform target;
    float currentDistanceMeters;
    EnemyProximityLevel currentLevel = EnemyProximityLevel.None;
    float nextRefreshTime;

    public bool HasTarget => target != null;
    public Transform Target => target;
    public float CurrentDistanceMeters => currentDistanceMeters;
    public EnemyProximityLevel CurrentLevel => currentLevel;
    public float CautionDistance => cautionDistance;
    public float DangerDistance => dangerDistance;
    public float ProximityRatio
    {
        get
        {
            if (!HasTarget)
            {
                return 0f;
            }

            if (cautionDistance <= dangerDistance)
            {
                return currentDistanceMeters <= dangerDistance ? 1f : 0f;
            }

            return Mathf.InverseLerp(cautionDistance, dangerDistance, currentDistanceMeters);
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
        nextRefreshTime = Time.time + updateInterval;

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
            if (forwardDistance < -behindIgnoreDistance)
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
        if (distanceMeters <= dangerDistance)
        {
            return EnemyProximityLevel.Danger;
        }

        if (distanceMeters <= cautionDistance)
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

    void OnValidate()
    {
        updateInterval = Mathf.Max(0.01f, updateInterval);
        cautionDistance = Mathf.Max(0f, cautionDistance);
        dangerDistance = Mathf.Clamp(dangerDistance, 0f, cautionDistance);
        behindIgnoreDistance = Mathf.Max(0f, behindIgnoreDistance);
    }
}
