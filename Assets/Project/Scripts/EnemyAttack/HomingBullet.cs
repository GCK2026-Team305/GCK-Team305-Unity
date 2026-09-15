using UnityEngine;

public class HomingBullet : Bullet
{
    BikeController _bike;
    GameplayTuning.HomingTuning _homingTuning;

    GoalController _goalController;

    protected override void Awake()
    {
        base.Awake();
        if (!enabled)
        {
            return;
        }

        GameplayTuningProvider.TryGet(out GameplayTuning gameplayTuning);
        _homingTuning = gameplayTuning.EnemyAttacks.Homing;
    }

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        Destroy(gameObject, _bulletTime);
        rb = GetComponent<Rigidbody>();
        if (Mathf.Abs(transform.position.x) > 10f)
        {
            Destroy(gameObject);
        }

        _bike = GameObject.FindAnyObjectByType<BikeController>();
        if (_bike == null)
        {
            Debug.LogError("HomingBullet requires an active BikeController and TrailRenderer.", this);
            enabled = false;
        }

        GameObject game = GameObject.FindWithTag("Goal");
        _goalController = game.GetComponent<GoalController>();
    }

    protected override void FixedUpdate()
    {
        if (_bike == null || rb == null)
        {
            return;
        }

        Vector3 bikePos = _bike.transform.position;
        float bikeSpeed = _bike.CurrentSpeedMps;

        float distance = transform.position.z - bikePos.z;

        if (distance == 0.0f)
            distance = Mathf.Epsilon;

        float closingSpeed = Mathf.Max(0.01f, bikeSpeed + _bulletSpped);
        float bulletReachTime = distance / closingSpeed;

        if (_homingTuning.HomingTime < bulletReachTime)
        {
            float denominator = Mathf.Max(0.01f, bulletReachTime * _homingTuning.HomingRate);
            float speedX = (bikePos.x - transform.position.x) / denominator;

            rb.linearVelocity = new Vector3(speedX, 0.0f, -_bulletSpped);
        }
        else
        {
            rb.linearVelocity = new Vector3(rb.linearVelocity.x, rb.linearVelocity.y, -_bulletSpped);
        }

        if (Mathf.Abs(transform.position.x) > 10f || _goalController.IsGoal)
        {
            Destroy(gameObject);
        }
    }
}
