using UnityEngine;
using UnityEngine.UIElements;

public class CurveBullet : Bullet
{
    [SerializeField] float _curveTime;
    [SerializeField] float _rotate = 1.0f;

    BikeController _bike;
    Vector3 _baseDirection;
    float _angle = 0.0f;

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

        _baseDirection = transform.forward;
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

        if(_curveTime < bulletReachTime)
        {
            _angle += _rotate;
            transform.forward = Quaternion.Euler(0f, _angle, 0f) * _baseDirection;
            rb.linearVelocity = transform.forward * _bulletSpped;
        }
        else
        {
           rb.linearVelocity = new Vector3(rb.linearVelocity.x, rb.linearVelocity.y, -_bulletSpped);
        }
    }
}
