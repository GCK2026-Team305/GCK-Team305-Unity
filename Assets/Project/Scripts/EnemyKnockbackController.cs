using System.Collections;
using UnityEngine;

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
    [SerializeField, Min(1f)] float ragdollTotalMass = 35f;
    [SerializeField, Min(0.01f)] float ragdollBaseRadius = 0.055f;
    [SerializeField, Range(0.1f, 1f)] float ragdollColliderLengthScale = 0.6f;
    [SerializeField, Range(0f, 1f)] float inheritedVelocityScale = 0.55f;
    [SerializeField, Min(0f)] float horizontalImpulsePerMps = 0.32f;
    [SerializeField, Min(0f)] float upwardImpulse = 10.5f;
    [SerializeField, Min(0f)] float sideImpulse = 2.25f;
    [SerializeField, Min(0f)] float torqueImpulse = 6f;
    [SerializeField, Min(0f)] float cleanupDelay = 10f;

    [Header("Slow Motion")]
    [SerializeField] bool enableSlowMotion = true;
    [SerializeField, Range(0.05f, 1f)] float slowMotionTimeScale = 0.35f;
    [SerializeField, Min(0f)] float slowMotionDuration = 2f;
    [SerializeField, Min(0f)] float slowMotionFadeIn = 0.05f;
    [SerializeField, Min(0f)] float slowMotionFadeOut = 0.25f;
    [SerializeField, Min(0f)] float knockbackDelay = 0.08f;

    Rigidbody rb;
    Collider[] initialColliders;
    Animator[] animators;
    EnemyAttackBullet attackBullet;
    EnemyAttackMeteo attackMeteo;
    EnemyShockwaveBreakthrough shockwaveBreakthrough;
    bool isKnocked;

    public bool IsKnocked => isKnocked;

    void Awake()
    {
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
        Rigidbody sourcerb = source.GetComponent<Rigidbody>();
        if (isKnocked || source == null || rb == null || sourcerb == null)
        {
            return false;
        }

        isKnocked = true;
        Vector3 sourcePosition = source.position;
        Vector3 sourceVelocity = ResolveSourceVelocity(source, sourceSpeedMps);
        float sourceMass = sourcerb.mass;

        BeginSlowMotion();
        DisableEnemyGameplay();
        MoveToKnockedLayerAndTag();
        DisableInitialPhysics();
        CountDefeatedEnemy();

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
        RuntimeHumanoidRagdoll.BuildResult ragdoll = RuntimeHumanoidRagdoll.Build(
            transform,
            ragdollTotalMass,
            ragdollBaseRadius,
            ragdollColliderLengthScale,
            knockedColliderExcludeLayers,
            Mathf.Max(20f, torqueImpulse * 4f));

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

        for (int i = 0; i < bodies.Length; i++)
        {
            Rigidbody body = bodies[i];
            if (body == null)
            {
                continue;
            }

            float forceVariance = Random.Range(0.85f, 1.15f);
            Vector3 angularDirection = (angularBias + Random.onUnitSphere * 0.5f).normalized;
            body.linearVelocity = inheritedVelocity;
            body.AddForce(velocityChange * forceVariance, ForceMode.Impulse);
            body.angularVelocity = angularDirection * torqueImpulse * Random.Range(0.6f, 1.15f);
        }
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

        GameplaySlowMotion.Play(slowMotionTimeScale, slowMotionDuration, slowMotionFadeIn, slowMotionFadeOut);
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

    void OnValidate()
    {
        ragdollTotalMass = Mathf.Max(1f, ragdollTotalMass);
        ragdollBaseRadius = Mathf.Max(0.01f, ragdollBaseRadius);
        ragdollColliderLengthScale = Mathf.Clamp(ragdollColliderLengthScale, 0.1f, 1f);
        inheritedVelocityScale = Mathf.Clamp01(inheritedVelocityScale);
        horizontalImpulsePerMps = Mathf.Max(0f, horizontalImpulsePerMps);
        upwardImpulse = Mathf.Max(0f, upwardImpulse);
        sideImpulse = Mathf.Max(0f, sideImpulse);
        torqueImpulse = Mathf.Max(0f, torqueImpulse);
        cleanupDelay = Mathf.Max(0f, cleanupDelay);
        slowMotionTimeScale = Mathf.Clamp(slowMotionTimeScale, 0.05f, 1f);
        slowMotionDuration = Mathf.Max(0f, slowMotionDuration);
        slowMotionFadeIn = Mathf.Max(0f, slowMotionFadeIn);
        slowMotionFadeOut = Mathf.Max(0f, slowMotionFadeOut);
        knockbackDelay = Mathf.Max(0f, knockbackDelay);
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
}
