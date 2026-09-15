using UnityEngine;
using UnityEngine.UIElements;

public class CurveBullet : Bullet
{
    [SerializeField] float _curveTime = 0.0f;
    [SerializeField] float _rotate = 0.1f;

    BikeController _bike;
    Vector3 _baseDirection;
    float _angle = 0.0f;

    GoalController _goalController;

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

        _baseDirection = new Vector3(0.0f,0.0f,-1.0f);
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

        float Speed = Mathf.Max(0.01f, bikeSpeed + _bulletSpped);
        float bulletReachTime = distance / Speed;

        if(_curveTime < bulletReachTime)
        {
            _angle += _rotate;
            Vector3 forward = Quaternion.Euler(0f, _angle, 0f) * _baseDirection;
            transform.rotation = Quaternion.Euler(-90.0f, _angle, 0.0f);
            rb.linearVelocity = forward * _bulletSpped;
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
