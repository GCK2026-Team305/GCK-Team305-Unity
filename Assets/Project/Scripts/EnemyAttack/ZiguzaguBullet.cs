using UnityEngine;

public class ZiguzaguBullet : Bullet
{
    [SerializeField] float _ziguzaguTime = 2.0f;
    [SerializeField] float _rotate = 45.0f;

    float _time;
    Vector3 _direction;

    void Start()
    {
        Destroy(gameObject, _bulletTime);
        rb = GetComponent<Rigidbody>();
        
        _direction = transform.forward;

        if (Mathf.Abs(transform.position.x) > 10f)
        {
            Destroy(gameObject);
        }

        UpdateForward();
    }

    protected override void FixedUpdate()
    {
        if (rb == null) return;

        _time += Time.fixedDeltaTime;

        if (_time >= _ziguzaguTime)
        {
            _rotate *= -1.0f;
            UpdateForward();
            _time = 0.0f;
        }

        rb.linearVelocity = transform.forward * _bulletSpped;
    }

    void UpdateForward()
    {
        transform.forward = Quaternion.Euler(0f, _rotate, 0f) * _direction;
    }
}
