using EditorAttributes;
using UnityEngine;

public class EnemyShockwaveBreakthrough : MonoBehaviour
{
    [SerializeField, SceneDropdown] string gameOverSceneName = "GameOver";
    [SerializeField, Min(0f)] float repeatContactDelay = 0.1f;

    EnemyKnockbackController knockbackController;
    float lastContactTime = -999f;

    void Awake()
    {
        knockbackController = GetComponent<EnemyKnockbackController>();
    }

    void OnTriggerEnter(Collider other)
    {
        //if (other.gameObject.CompareTag("PlayerAura"))
        //    HitStopController.Instance.Play(0.10f);
        ResolveContact(other);
    }

    void OnCollisionEnter(Collision collision)
    {
        //if (collision.gameObject.CompareTag("PlayerAura"))
        //    HitStopController.Instance.Play(0.10f);
        ResolveContact(collision.collider);
    }

    void ResolveContact(Collider other)
    {
        if (other == null || Time.time - lastContactTime < repeatContactDelay)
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

        if (!playerState.CanBreakThroughEnemies)
        {
            TryStartGameOver(playerState);
            return;
        }

        BreakThrough(playerState);
    }

    void BreakThrough(PlayerShockwaveState playerState)
    {
        if (knockbackController == null)
        {
            Debug.LogWarning("EnemyKnockbackController is missing, so this enemy cannot be knocked back.", this);
            return;
        }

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
