using UnityEngine;

public class Bullet : MonoBehaviour
{
    [SerializeField] GameObject _hitEffect;
    protected GameplayTuning.ProjectileTuning tuning;
    protected float _bulletSpped => tuning.Speed;
    protected float _bulletTime => tuning.Lifetime;

    protected Rigidbody rb;
    GoalController _goalController;

    protected virtual void Awake()
    {
        if (!GameplayTuningProvider.TryGet(out GameplayTuning gameplayTuning))
        {
            enabled = false;
            return;
        }

        tuning = gameplayTuning.EnemyAttacks.Projectile;
    }

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        Destroy(gameObject, _bulletTime);
        rb = GetComponent<Rigidbody>();

        GameObject game = GameObject.FindWithTag("Goal");
        _goalController = game.GetComponent<GoalController>();
    }

    protected virtual void FixedUpdate()
    {
        rb.AddForce(0.0f, 0.0f, -_bulletSpped);
        if (Mathf.Abs(transform.position.x) > 10f || _goalController.IsGoal)
        {
            Destroy(gameObject);
        }
    }

    private void OnTriggerEnter(Collider collision)
    {
        if (collision.gameObject.CompareTag("Player"))
        {
            SoundManager.Instance?.PlaySeAtPosition(SoundCueType.PlayerAttack, transform.position);
            BikeBoostStack boostStack = collision.gameObject.GetComponent<BikeBoostStack>();
            Instantiate(_hitEffect, transform.position + Vector3.forward * (((collision.gameObject.GetComponent<BikeController>().CurrentSpeedMps * 3.6f) / 100f) + 1f), Quaternion.identity, collision.transform);
            if (boostStack != null && !boostStack.IsInvincible)
            {
                Rigidbody playerRig = collision.gameObject.GetComponent<Rigidbody>();
                if (tuning.UseRatio)
                {
                    playerRig.linearVelocity -= Vector3.forward * (playerRig.linearVelocity.z * (tuning.SlowdownRatio * .01f));
                    playerRig.linearVelocity -= Vector3.forward * (tuning.AbsoluteDamageKmh * .28f);
                }
                else
                {
                    playerRig.linearVelocity -= Vector3.forward * (tuning.SlowdownSpeedKmh * .28f);
                }
            }
            Destroy(gameObject);
        }
        if (collision.gameObject.CompareTag("OutArea"))
        {
            Destroy(gameObject);
        }
    }
}
