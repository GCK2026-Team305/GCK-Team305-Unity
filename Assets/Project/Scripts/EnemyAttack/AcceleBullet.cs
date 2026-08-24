using UnityEngine;

public class AcceleBullet : Bullet
{
    [SerializeField] float _maxSpeed = 10.0f;
    [SerializeField] float _accele = 0.0f;

    private float _acceleBulletSpeed;

    void Start()
    {
        Destroy(gameObject, _bulletTime);
        rb = GetComponent<Rigidbody>();
        _acceleBulletSpeed = _bulletSpped;
    }

    protected override void FixedUpdate()
    {
        if (rb == null)
        {
            return;
        }

        _acceleBulletSpeed += _accele;
        if (_acceleBulletSpeed < _maxSpeed)
            _acceleBulletSpeed = _maxSpeed;

        rb.AddForce(0.0f, 0.0f, -_acceleBulletSpeed);

        if (Mathf.Abs(transform.position.x) > 10f)
        {
            Destroy(gameObject);
        }
    }
}
    
