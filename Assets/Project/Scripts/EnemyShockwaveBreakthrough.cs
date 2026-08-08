using EditorAttributes;
using UnityEngine;

public class EnemyShockwaveBreakthrough : MonoBehaviour
{
    [SerializeField, SceneDropdown] string gameOverSceneName = "GameOver";

    EnemyKnockbackController knockbackController;
    GameplayTuning.EnemyBreakthroughTuning tuning;
    float lastContactTime = -999f;
    [SerializeField] GameObject _hitEffectPrefab;
    GameObject _hitEffect;
    GoalController _goal;

    void Awake()
    {
        if (!GameplayTuningProvider.TryGet(out GameplayTuning gameplayTuning))
        {
            enabled = false;
            return;
        }
        _goal = GameObject.FindAnyObjectByType<GoalController>();
        tuning = gameplayTuning.Enemy.Breakthrough;
        knockbackController = GetComponent<EnemyKnockbackController>();
    }

    void OnTriggerEnter(Collider other)
    {
        ResolveContact(other);
    }

    void OnCollisionEnter(Collision collision)
    {
        ResolveContact(collision.collider);
    }

    void ResolveContact(Collider other)
    {
        if (other == null || Time.time - lastContactTime < tuning.RepeatContactDelay)
        {
            return;
        }

        if (knockbackController != null && knockbackController.IsKnocked)
        {
            return;
        }

        // ミカより：PlayerかPlayerAuraに触れた時だけ突破可否を見る
        PlayerShockwaveState playerState = other.GetComponentInParent<PlayerShockwaveState>();
        if (playerState == null)
        {
            return;
        }

        lastContactTime = Time.time;
        SoundManager.Instance?.PlaySeAtPosition(SoundCueType.PlayerAttack, transform.position);

        if (!playerState.CanBreakThroughEnemies)
        {
            TryStartGameOver(playerState);
            return;
        }

        BreakThrough(playerState);

        if (_hitEffectPrefab == null)
        {
            return;
        }

        Rigidbody playerrb = other.GetComponentInParent<Rigidbody>();
        if (playerState != null)
        {
            Vector3 pos = transform.position + Vector3.forward * (((playerrb.linearVelocity.magnitude * 3.6f) / 100f));
            pos.y += 2.0f;
            _hitEffect = Instantiate(_hitEffectPrefab, pos, Quaternion.identity, other.transform);
            Destroy(_hitEffect, 0.01f);
        }
    }

    void BreakThrough(PlayerShockwaveState playerState)
    {
        if (knockbackController == null)
        {
            Debug.LogWarning("EnemyKnockbackController is missing, so this enemy cannot be knocked back.", this);
            return;
        }
        if (_goal.HasReachedGoal != true)
        knockbackController.TryKnockback(playerState.transform, playerState.CurrentSpeedMps);
    }

    void TryStartGameOver(PlayerShockwaveState playerState)
    {
        PlayerDeathPresentationController deathPresentationController =
            playerState.GetComponent<PlayerDeathPresentationController>();

        if (deathPresentationController != null &&
            deathPresentationController.TryPlay(DeathCauseType.LowSpeedEnemyContact, gameOverSceneName, transform.position))
        {
            return;
        }

        GameOverSceneLoader.TryLoad(gameOverSceneName);
    }
}
