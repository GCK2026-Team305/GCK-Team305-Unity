using System.Collections.Generic;
using UnityEngine;

[DisallowMultipleComponent]
public class EnemyProximitySensor : MonoBehaviour
{
    const string ENEMY_LAYER_NAME = "Enemy";
    const int INVALID_LAYER = -1;

    [SerializeField] Transform playerTransform;
    [SerializeField] string enemyTag = "Enemy";
    GameplayTuning.EnemyProximityTuning tuning;

    readonly HashSet<EnemyKnockbackController> _seenControllers = new HashSet<EnemyKnockbackController>();

    Transform target;
    EnemyKnockbackController _targetController;
    bool _hasCachedTarget;
    float _nextRefreshUnscaledTime;
    int _enemyLayerMask;

    public bool HasTarget => IsEligibleTarget(target, _targetController);
    public Transform Target => HasTarget ? target : null;
    public float CurrentDistanceMeters => TryGetCurrentDistance(out float distanceMeters)
        ? distanceMeters
        : 0f;
    public EnemyProximityLevel CurrentLevel => tuning != null && TryGetCurrentDistance(out float distanceMeters)
        ? ResolveLevel(distanceMeters)
        : EnemyProximityLevel.None;
    public float CautionDistance => tuning != null ? tuning.CautionDistance : 0f;
    public float DangerDistance => tuning != null ? tuning.DangerDistance : 0f;
    public float ProximityRatio
    {
        get
        {
            if (!TryGetCurrentDistance(out float distanceMeters) || tuning == null)
            {
                return 0f;
            }

            if (tuning.CautionDistance <= tuning.DangerDistance)
            {
                return distanceMeters <= tuning.DangerDistance ? 1f : 0f;
            }

            return Mathf.InverseLerp(tuning.CautionDistance, tuning.DangerDistance, distanceMeters);
        }
    }

    public void SetPlayer(Transform player)
    {
        playerTransform = player;
        ForceRefresh();
    }

    public void ForceRefresh()
    {
        _nextRefreshUnscaledTime = 0f;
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
        int enemyLayer = LayerMask.NameToLayer(ENEMY_LAYER_NAME);
        if (enemyLayer == INVALID_LAYER)
        {
            Debug.LogError($"EnemyProximitySensor: required layer '{ENEMY_LAYER_NAME}' is missing.", this);
            enabled = false;
            return;
        }

        _enemyLayerMask = 1 << enemyLayer;
        ResolvePlayerReference();
        RefreshTarget();
    }

    void Update()
    {
        if (PauseManager.IsPaused)
        {
            return;
        }

        if (_hasCachedTarget)
        {
            if (!IsEligibleTarget(target, _targetController))
            {
                ClearTarget();
                _nextRefreshUnscaledTime = Time.unscaledTime + tuning.UpdateInterval;
                return;
            }
        }

        if (Time.unscaledTime < _nextRefreshUnscaledTime)
        {
            return;
        }

        RefreshTarget();
    }

    void RefreshTarget()
    {
        if (tuning == null)
        {
            ClearTarget();
            return;
        }

        _nextRefreshUnscaledTime = Time.unscaledTime + tuning.UpdateInterval;

        ResolvePlayerReference();
        if (playerTransform == null)
        {
            ClearTarget();
            return;
        }

        GetDetectionBox(out Vector3 boxCenter, out Vector3 boxHalfExtents);
        Collider[] enemyColliders = Physics.OverlapBox(
            boxCenter,
            boxHalfExtents,
            Quaternion.identity,
            _enemyLayerMask,
            QueryTriggerInteraction.Ignore
        );

        Transform nearestTarget = null;
        EnemyKnockbackController nearestTargetController = null;
        float nearestDistance = float.MaxValue;
        _seenControllers.Clear();
        for (int i = 0; i < enemyColliders.Length; i++)
        {
            Collider enemyCollider = enemyColliders[i];
            if (enemyCollider == null)
            {
                continue;
            }

            EnemyKnockbackController enemyController =
                enemyCollider.GetComponentInParent<EnemyKnockbackController>();
            if (enemyController == null || !_seenControllers.Add(enemyController))
            {
                continue;
            }

            Transform enemyTransform = enemyController.transform;
            if (!IsEligibleTarget(enemyTransform, enemyController))
            {
                continue;
            }

            float horizontalDistance = CalculateDistanceMeters(enemyTransform);

            if (horizontalDistance >= nearestDistance)
            {
                continue;
            }

            nearestDistance = horizontalDistance;
            nearestTarget = enemyTransform;
            nearestTargetController = enemyController;
        }

        if (nearestTarget == null)
        {
            ClearTarget();
            return;
        }

        target = nearestTarget;
        _targetController = nearestTargetController;
        _hasCachedTarget = true;
    }

    bool TryGetCurrentDistance(out float distanceMeters)
    {
        if (!IsEligibleTarget(target, _targetController))
        {
            distanceMeters = 0f;
            return false;
        }

        distanceMeters = CalculateDistanceMeters(target);
        return true;
    }

    float CalculateDistanceMeters(Transform candidate)
    {
        Vector3 playerPosition = playerTransform.position;
        Vector3 candidatePosition = candidate.position;
        return Vector2.Distance(
            new Vector2(playerPosition.x, playerPosition.z),
            new Vector2(candidatePosition.x, candidatePosition.z)
        );
    }

    bool IsEligibleTarget(Transform candidate, EnemyKnockbackController candidateController)
    {
        if (candidate == null || playerTransform == null || tuning == null || !candidate.gameObject.activeInHierarchy)
        {
            return false;
        }

        if (!candidate.CompareTag(enemyTag) ||
            candidateController == null ||
            candidateController.transform != candidate ||
            !candidateController.CanBeTargeted)
        {
            return false;
        }

        return IsInsideDetectionBox(candidate.position);
    }

    bool IsInsideDetectionBox(Vector3 candidatePosition)
    {
        Vector3 offset = candidatePosition - playerTransform.position;
        return offset.z > 0f &&
            offset.z <= tuning.DetectionDistance &&
            Mathf.Abs(offset.x) <= tuning.DetectionHalfWidth &&
            Mathf.Abs(offset.y) <= tuning.DetectionHalfHeight;
    }

    void GetDetectionBox(out Vector3 center, out Vector3 halfExtents)
    {
        float halfDistance = tuning.DetectionDistance * 0.5f;
        center = playerTransform.position + Vector3.forward * halfDistance;
        halfExtents = new Vector3(
            tuning.DetectionHalfWidth,
            tuning.DetectionHalfHeight,
            halfDistance
        );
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
        _targetController = null;
        _hasCachedTarget = false;
    }

}
