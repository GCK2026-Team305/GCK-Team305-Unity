using UnityEngine;

public class OilSlowZone : MonoBehaviour
{
    [SerializeField]
    private GameObject _hitEffectPrefab;

    [SerializeField, Min(0.1f)]
    private float _effectLifetime = 5f;

    private const string PlayerTag = "Player";

    private GameplayTuning.OilTuning _tuning;

    // MudEffectManagerを保存しておく変数
    private MudEffectManager _mudEffectManager;

    private void Start()
    {
        // ゲーム開始時に探して保存しておく
        _mudEffectManager = Object.FindFirstObjectByType<MudEffectManager>();
    }

    private void Awake()
    {
        if (!GameplayTuningProvider.TryGet(
                out GameplayTuning gameplayTuning))
        {
            enabled = false;
            return;
        }

        _tuning = gameplayTuning.Obstacles.Oil;
    }

    private void OnTriggerEnter(Collider other)
    {
        if (!TryGetPlayerRigidbody(other, out _))
        {
            return;
        }

        Vector3 hitPosition =
            other.ClosestPoint(transform.position);

        SoundManager.Instance?.PlaySeAtPosition(SoundCueType.OilSlowdown, hitPosition);
        PlayHitEffect(hitPosition);

        // 泥エフェクトを表示する
        _mudEffectManager?.ShowMudEffect();
    }

    private void OnTriggerStay(Collider other)
    {
        SlowDown(other);
    }

    private void OnCollisionEnter(Collision collision)
    {
        if (!TryGetPlayerRigidbody(
                collision.collider,
                out _))
        {
            return;
        }

        Vector3 hitPosition = collision.contactCount > 0
            ? collision.GetContact(0).point
            : collision.transform.position;

        SoundManager.Instance?.PlaySeAtPosition(SoundCueType.OilSlowdown, hitPosition);
        PlayHitEffect(hitPosition);

        _mudEffectManager?.ShowMudEffect();
    }

    private void OnCollisionStay(Collision collision)
    {
        SlowDown(collision.collider);
    }

    private void SlowDown(Collider other)
    {
        if (!TryGetPlayerRigidbody(
                   other,
                   out Rigidbody rb))
        {
            return;
        }

        // ブーストによる無敵時間中は減速させない
        if (rb.TryGetComponent(
                out BikeBoostStack boostStack) &&
            boostStack.IsInvincible)
        {
            return;
        }

        Vector3 velocity = rb.linearVelocity;

        Vector3 horizontalVelocity = new Vector3(
            velocity.x,
            0f,
            velocity.z
        );

        float speedMps = horizontalVelocity.magnitude;

        float oilMaxSpeedMps =
            _tuning.MaxSpeedKmh / 3.6f;

        if (speedMps <= oilMaxSpeedMps)
        {
            return;
        }

        float slowdownMps =
            (_tuning.SlowdownKmhPerSecond / 3.6f)
            * Time.fixedDeltaTime;

        float newSpeedMps = Mathf.MoveTowards(
            speedMps,
            oilMaxSpeedMps,
            slowdownMps
        );

        Vector3 slowedHorizontalVelocity =
            horizontalVelocity.normalized * newSpeedMps;

        rb.linearVelocity = new Vector3(
            slowedHorizontalVelocity.x,
            velocity.y,
            slowedHorizontalVelocity.z
        );
    }

    private bool TryGetPlayerRigidbody(
    Collider other,
    out Rigidbody playerRigidbody)
    {
        playerRigidbody = null;

        // Collider自身と親を確認し、PlayerAura配下なら除外
        for (Transform current = other.transform;
             current != null;
             current = current.parent)
        {
            if (current.CompareTag("PlayerAura"))
            {
                return false;
            }
        }

        playerRigidbody =
            other.GetComponentInParent<Rigidbody>();

        if (playerRigidbody == null)
        {
            playerRigidbody =
                other.GetComponentInChildren<Rigidbody>();
        }

        if (playerRigidbody == null)
        {
            return false;
        }

        return other.CompareTag(PlayerTag) ||
               playerRigidbody.CompareTag(PlayerTag);
    }

    private void PlayHitEffect(Vector3 hitPosition)
    {
        if (_hitEffectPrefab == null)
        {
            Debug.LogWarning(
                "Hit Effect Prefabが設定されていません。",
                this
            );

            return;
        }
        hitPosition.y += 0.5f;
        GameObject effectObject = Instantiate(
            _hitEffectPrefab,
            hitPosition,
            _hitEffectPrefab.transform.rotation
        );

        effectObject.SetActive(true);

        // 子オブジェクトにあるParticle Systemもすべて再生
        ParticleSystem[] particleSystems =
            effectObject.GetComponentsInChildren<ParticleSystem>(
                true
            );

        foreach (ParticleSystem particleSystem
                 in particleSystems)
        {
            particleSystem.Play(true);
        }

        Destroy(effectObject, _effectLifetime);
    }
}
