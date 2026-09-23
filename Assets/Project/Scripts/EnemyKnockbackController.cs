using System.Collections;
using System.Net.Http.Headers;
using UnityEngine;
using static UnityEditor.Experimental.AssetDatabaseExperimental.AssetDatabaseCounters;

[DisallowMultipleComponent]
[RequireComponent(typeof(Rigidbody))]
public class EnemyKnockbackController : MonoBehaviour
{
    const int InvalidLayer = -1;

    [Header("Identity")]
    [SerializeField] string knockedLayerName = "KnockedEnemy";
    [SerializeField] string knockedTag = "Untagged";

    [Header("Ragdoll")]
    [SerializeField] LayerMask knockedColliderExcludeLayers;
    GameplayTuning.EnemyKnockbackTuning tuning;
    float ragdollTotalMass => tuning.RagdollTotalMass;
    float ragdollBaseRadius => tuning.RagdollBaseRadius;
    float ragdollColliderLengthScale => tuning.RagdollColliderLengthScale;
    float inheritedVelocityScale => tuning.InheritedVelocityScale;
    float horizontalImpulsePerMps => tuning.HorizontalImpulsePerMps;
    float upwardImpulse => tuning.UpwardImpulse;
    float sideImpulse => tuning.SideImpulse;
    float torqueImpulse => tuning.TorqueImpulse;
    float cleanupDelay => tuning.CleanupDelay;
    bool enableSlowMotion => tuning.EnableSlowMotion;
    float slowMotionTimeScale => tuning.SlowMotionTimeScale;
    float slowMotionDuration => tuning.SlowMotionDuration;
    float slowMotionFadeIn => tuning.SlowMotionFadeIn;
    float slowMotionFadeOut => tuning.SlowMotionFadeOut;
    float knockbackDelay => tuning.KnockbackDelay;

    Rigidbody rb;
    Collider[] initialColliders;
    Animator[] animators;
    EnemyAttackBullet attackBullet;
    EnemyAttackMeteo attackMeteo;
    EnemyShockwaveBreakthrough shockwaveBreakthrough;
    EnemyGroupSlowMotionState _groupSlowMotionState;
    bool isKnocked;
    bool countedAsKnockback;

    public bool IsKnocked => isKnocked;
    public bool CanBeTargeted => !isKnocked;

    public void SetGroupSlowMotionState(EnemyGroupSlowMotionState groupSlowMotionState)
    {
        _groupSlowMotionState = groupSlowMotionState;
    }

    void Awake()
    {
        if (!GameplayTuningProvider.TryGet(out GameplayTuning gameplayTuning))
        {
            enabled = false;
            return;
        }

        tuning = gameplayTuning.Enemy.Knockback;
        rb = GetComponent<Rigidbody>();
        initialColliders = GetComponentsInChildren<Collider>(true);
        animators = GetComponentsInChildren<Animator>(true);
        attackBullet = GetComponent<EnemyAttackBullet>();
        attackMeteo = GetComponent<EnemyAttackMeteo>();
        shockwaveBreakthrough = GetComponent<EnemyShockwaveBreakthrough>();
        EnsureDefaultExcludeLayers();
    }

    public bool TryKnockback(Transform source, float sourceSpeedMps)
    {
        if (isKnocked || source == null || rb == null)
        {
            return false;
        }

        Rigidbody sourcerb = source.GetComponent<Rigidbody>();
        if (sourcerb == null)
        {
            return false;
        }

        EnemyKnockBackCounter counter = EnemyKnockBackCounter.Instance;
        if (counter == null)
        {
            Debug.LogError("EnemyKnockBackController could not find EnemyKnockBackCounter.Instance and was disabled.", this);
            return false;
        }

        if (!counter.CanKnockBack())
        {
            return false;
        }

        isKnocked = true; 
        counter.CountKnockBack();
        countedAsKnockback = true;
        Vector3 sourcePosition = source.position;
        Vector3 sourceVelocity = ResolveSourceVelocity(source, sourceSpeedMps);
        float sourceMass = sourcerb.mass;

        BeginSlowMotion();
        DisableEnemyGameplay();
        MoveToKnockedLayerAndTag();
        DisableInitialPhysics();
        CountDefeatedEnemy();
        SoundManager.Instance?.PlaySeAtPosition(SoundCueType.Explosion, transform.position);

        if (knockbackDelay > 0f)
        {
            StartCoroutine(ApplyRagdollAfterDelay(sourcePosition, sourceVelocity, sourceSpeedMps, sourceMass));
        }
        else
        {
            BuildAndApplyRagdoll(sourcePosition, sourceVelocity, sourceSpeedMps, sourceMass);
        }

        Destroy(gameObject, cleanupDelay);

        return true;
    }

    void DisableEnemyGameplay()
    {
        if (attackBullet != null)
        {
            attackBullet.enabled = false;
        }

        if (attackMeteo != null)
        {
            attackMeteo.enabled = false;
        }

        if (shockwaveBreakthrough != null)
        {
            shockwaveBreakthrough.enabled = false;
        }

        if (animators == null)
        {
            return;
        }

        for (int i = 0; i < animators.Length; i++)
        {
            if (animators[i] != null)
            {
                animators[i].enabled = false;
            }
        }
    }

    void MoveToKnockedLayerAndTag()
    {
        int knockedLayer = LayerMask.NameToLayer(knockedLayerName);
        if (knockedLayer != InvalidLayer)
        {
            SetLayerRecursively(transform, knockedLayer);
        }
        else
        {
            Debug.LogWarning($"Layer '{knockedLayerName}' is missing. Knocked enemy will keep its current layer.", this);
        }

        SetTagRecursively(transform, knockedTag);
    }

    void DisableInitialPhysics()
    {
        if (initialColliders != null)
        {
            for (int i = 0; i < initialColliders.Length; i++)
            {
                if (initialColliders[i] != null)
                {
                    initialColliders[i].enabled = false;
                }
            }
        }

        if (rb == null)
        {
            return;
        }

        rb.isKinematic = false;
        rb.useGravity = false;
        rb.detectCollisions = false;
        rb.constraints = RigidbodyConstraints.None;
        rb.linearVelocity = Vector3.zero;
        rb.angularVelocity = Vector3.zero;
        rb.isKinematic = true;
    }

    IEnumerator ApplyRagdollAfterDelay(Vector3 sourcePosition, Vector3 sourceVelocity, float sourceSpeedMps, float sourceMass)
    {
        float elapsed = 0f;
        while (elapsed < knockbackDelay)
        {
            elapsed += Time.unscaledDeltaTime;
            yield return null;
        }

        BuildAndApplyRagdoll(sourcePosition, sourceVelocity, sourceSpeedMps, sourceMass);
    }

    void BuildAndApplyRagdoll(Vector3 sourcePosition, Vector3 sourceVelocity, float sourceSpeedMps, float sourceMass)
    {
        EnemyMeshChanger meshChanger = GetComponent<EnemyMeshChanger>();
        if (meshChanger != null)
        {
            meshChanger.SwitchMesh();
        }

        Physics.SyncTransforms();

        RuntimeHumanoidRagdoll.BuildResult ragdoll = RuntimeHumanoidRagdoll.BuildFixed(
            transform,
            ragdollTotalMass,
            ragdollBaseRadius,
            ragdollColliderLengthScale,
            knockedColliderExcludeLayers,
            Mathf.Max(20f, torqueImpulse * 4f));

        RagdollFollower limiter =
        GetComponent<RagdollFollower>();

        if (limiter == null)
        {
            limiter = gameObject.AddComponent<RagdollFollower>();
        }

        // bodies[0] は _boneSettings の先頭である Hips
        limiter.Configure(
            ragdoll.Bodies[0],
            ragdoll.Bodies,
            extraDistance: 0.1f);

        if (ragdoll.Bodies == null || ragdoll.Bodies.Length == 0)
        {
            Debug.LogWarning("Enemy ragdoll could not find humanoid bones. Falling back to root knockback.", this);
            ApplyRootFallback(sourcePosition, sourceVelocity, sourceSpeedMps);
            return;
        }

        ApplyRagdollImpulse(ragdoll.Bodies, sourcePosition, sourceVelocity, sourceSpeedMps, sourceMass);
    }

    void ApplyRagdollImpulse(Rigidbody[] bodies, Vector3 sourcePosition, Vector3 sourceVelocity, float sourceSpeedMps, float sourceMass)
    {
        Vector3 away = transform.position - sourcePosition;
        away.y = 0f;

        if (away.sqrMagnitude < 0.0001f)
        {
            away = transform.forward;
            away.y = 0f;
        }

        away.Normalize();

        float impactSpeed =
            (sourceMass * sourceSpeedMps) /
            (sourceMass + rb.mass);

        Vector3 side = Vector3.Cross(Vector3.up, away).normalized * Random.Range(-sideImpulse, sideImpulse);
        Vector3 velocityChange = away * horizontalImpulsePerMps * Mathf.Max(0f, sourceSpeedMps) * impactSpeed;
        velocityChange += side;
        velocityChange += Vector3.up * upwardImpulse;

        Vector3 inheritedVelocity = sourceVelocity * inheritedVelocityScale;
        Vector3 angularBias = Vector3.Cross(away, Vector3.up);
        if (angularBias.sqrMagnitude < 0.0001f)
        {
            angularBias = Random.onUnitSphere;
        }

        //// 全ボーンには同じ初速だけを渡す
        //for (int i = 0; i < bodies.Length; i++)
        //{
        //    if (bodies[i] != null)
        //    {
        //        bodies[i].linearVelocity = inheritedVelocity;
        //        bodies[i].angularVelocity = Vector3.zero;
        //    }
        //}

        // 衝撃・回転は Hips の Rigidbody だけに与える
        Rigidbody hipsBody = bodies[0];

        float forceVariance = Random.Range(0.85f, 1.15f);
        Vector3 angularDirection =
            (angularBias + Random.onUnitSphere * 0.5f).normalized;

        hipsBody.AddForce(
            velocityChange * forceVariance,
            ForceMode.Impulse);

        hipsBody.angularVelocity =
            angularDirection * torqueImpulse * Random.Range(0.6f, 1.15f);
    }

    void ApplyRootFallback(Vector3 sourcePosition, Vector3 sourceVelocity, float sourceSpeedMps)
    {
        if (rb == null)
        {
            return;
        }

        rb.isKinematic = false;
        rb.useGravity = true;
        rb.detectCollisions = true;
        rb.interpolation = RigidbodyInterpolation.Interpolate;
        rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        rb.maxAngularVelocity = Mathf.Max(rb.maxAngularVelocity, 50f);
        EnableInitialSolidColliders();

        Vector3 away = transform.position - sourcePosition;
        away.y = 0f;
        if (away.sqrMagnitude < 0.0001f)
        {
            away = transform.forward;
            away.y = 0f;
        }

        away.Normalize();
        rb.linearVelocity = sourceVelocity * inheritedVelocityScale;
        rb.AddForce(away * horizontalImpulsePerMps * Mathf.Max(0f, sourceSpeedMps) + Vector3.up * upwardImpulse, ForceMode.Impulse);
        rb.angularVelocity = Random.onUnitSphere * torqueImpulse;
    }

    void EnableInitialSolidColliders()
    {
        if (initialColliders == null)
        {
            return;
        }

        for (int i = 0; i < initialColliders.Length; i++)
        {
            Collider enemyCollider = initialColliders[i];
            if (enemyCollider == null || enemyCollider.isTrigger)
            {
                continue;
            }

            enemyCollider.enabled = true;
            enemyCollider.excludeLayers = knockedColliderExcludeLayers;
        }
    }

    void BeginSlowMotion()
    {
        if (!enableSlowMotion || slowMotionDuration <= 0f)
        {
            return;
        }

        if (_groupSlowMotionState != null && !_groupSlowMotionState.TryBeginSlowMotion())
        {
            return;
        }

        float timeScale = slowMotionTimeScale;
        float duration = slowMotionDuration;
        // もし最後の群れだったら、スローモーションを派手にする
        // 最後の群れの場合はスローモーションの演出を派手にし、カメラを切り替える
        if (_groupSlowMotionState != null && _groupSlowMotionState.IsLastGroup)
        {
            timeScale = 0.05f; // スピード
            duration = 3.0f;   // 継続時間（現実の秒数）
            // カメラが設定されていればONにし、戻すためのタイマー（コルーチン）をスタートする
            if (_groupSlowMotionState.ActionCamera != null)
            {
                Debug.Log("最後の群れにヒット！カメラをONにします！");
                _groupSlowMotionState.ActionCamera.SetActive(true);
                // コルーチンにもカメラを渡す
                StartCoroutine(DeactivateCameraAfterDelay(duration, _groupSlowMotionState.ActionCamera));
            }
            else
            {
                Debug.LogWarning("カメラの変数が空っぽです！"); // ← 【追加】もしカメラが渡ってきていない場合のログ
            }
        }
        GameplaySlowMotion.Play(timeScale, duration, slowMotionFadeIn, slowMotionFadeOut);
    }

    private System.Collections.IEnumerator DeactivateCameraAfterDelay(float delaySeconds, GameObject cameraObj)
    {
        yield return new WaitForSecondsRealtime(delaySeconds);
        if (cameraObj != null)
        {
            cameraObj.SetActive(false);
        }
    }

    static Vector3 ResolveSourceVelocity(Transform source, float sourceSpeedMps)
    {
        Rigidbody sourceRigidbody = source.GetComponent<Rigidbody>();
        if (sourceRigidbody == null)
        {
            sourceRigidbody = source.GetComponentInParent<Rigidbody>();
        }

        if (sourceRigidbody != null)
        {
            return sourceRigidbody.linearVelocity;
        }

        Vector3 fallbackDirection = source.forward;
        fallbackDirection.y = 0f;
        if (fallbackDirection.sqrMagnitude < 0.0001f)
        {
            fallbackDirection = Vector3.forward;
        }

        return fallbackDirection.normalized * Mathf.Max(0f, sourceSpeedMps);
    }

    void CountDefeatedEnemy()
    {
        if (GameManager.Instance != null)
        {
            GameManager.Instance.AddDefeatedEnemy();
        }
    }

    void EnsureDefaultExcludeLayers()
    {
        if (knockedColliderExcludeLayers.value != 0)
        {
            return;
        }

        knockedColliderExcludeLayers = LayerMask.GetMask("Player", "Wheels", "Vehicle");
    }

    static void SetLayerRecursively(Transform root, int layer)
    {
        root.gameObject.layer = layer;

        for (int i = 0; i < root.childCount; i++)
        {
            SetLayerRecursively(root.GetChild(i), layer);
        }
    }

    static void SetTagRecursively(Transform root, string tagName)
    {
        root.gameObject.tag = tagName;

        for (int i = 0; i < root.childCount; i++)
        {
            SetTagRecursively(root.GetChild(i), tagName);
        }
    }

    private void OnDestroy()
    {
        EnemyKnockBackCounter counter = EnemyKnockBackCounter.Instance;
        if (counter == null)
        {
            Debug.LogError("EnemyKnockBackController could not find EnemyKnockBackCounter.Instance and was disabled.", this);
            return;
        }
        if (!countedAsKnockback)
            return;

        counter.DecreaseKnockBackCount();
    }
}
