using EditorAttributes;
using UnityEngine;

public class EnemyShockwaveBreakthrough : MonoBehaviour
{
    [SerializeField, SceneDropdown] string gameOverSceneName = "GameOver";
    [SerializeField, Min(0f)] float knockbackPower = 0.7f;
    [SerializeField] float upwardImpulse = 4f;
    [SerializeField, Min(0f)] float repeatContactDelay = 0.1f;

    Rigidbody rb;
    float lastContactTime = -999f;

    void Awake()
    {
        rb = GetComponent<Rigidbody>();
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
        if (other == null || Time.time - lastContactTime < repeatContactDelay)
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
        if (rb == null)
        {
            return;
        }

        // ミカより：今の速度をそのまま敵の吹き飛びに使う
        Vector3 direction = (transform.position - playerState.transform.position).normalized;
        Vector3 impulse = new Vector3(
            direction.x * knockbackPower * playerState.CurrentSpeedMps,
            upwardImpulse,
            direction.z * knockbackPower * playerState.CurrentSpeedMps
        );

        rb.AddForce(impulse, ForceMode.Impulse);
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
