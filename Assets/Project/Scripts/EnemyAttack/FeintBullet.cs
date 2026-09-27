using UnityEngine;

public class FeintBullet : Bullet
{
    [SerializeField] float _feintDistanceTime = 1;
    [SerializeField] float _feintTime = 1;

    BikeController _bike;
    float _time = 0.0f;
    bool _isFeint = true;
    bool _canStop = false;
    float speedX = 0.0f;

    GoalController _goalController;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        Destroy(gameObject, _bulletTime);
        rb = GetComponent<Rigidbody>();
        if (Mathf.Abs(transform.position.x) > 10f)
        {
            Destroy(gameObject);
        }

        GameObject game = GameObject.FindWithTag("Goal");
        _goalController = game.GetComponent<GoalController>();

        _bike = GameObject.FindAnyObjectByType<BikeController>();
        if (_bike == null)
        {
            Debug.LogError("HomingBullet requires an active BikeController and TrailRenderer.", this);
            enabled = false;
        }
    }

    // Update is called once per frame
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

        if(_feintDistanceTime > bulletReachTime && !_canStop)
        {
            if(_time >= _feintTime)
            {
                _isFeint = true;
                _canStop = true;
                speedX = (bikePos.x - transform.position.x) / bulletReachTime;
            }

            rb.linearVelocity = Vector3.zero;
            _time += Time.deltaTime;
        }
        else if(_isFeint)
        {
            rb.linearVelocity = new Vector3(speedX, rb.linearVelocity.y, -_bulletSpped);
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
