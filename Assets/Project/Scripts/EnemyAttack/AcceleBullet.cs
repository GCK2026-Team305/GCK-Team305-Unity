using UnityEngine;

public class AcceleBullet : Bullet
{
    [SerializeField] float _maxSpeed = 10.0f;
    [SerializeField] float _accele = 0.0f;

    private float _acceleBulletSpeed;
    GoalController _goalController;

    void Start()
    {
        Destroy(gameObject, _bulletTime);
        rb = GetComponent<Rigidbody>();
        _acceleBulletSpeed = _bulletSpped;
        GameObject game = GameObject.FindWithTag("Goal");
        _goalController = game.GetComponent<GoalController>();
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

        rb.linearVelocity = new Vector3(0.0f, 0.0f, -_acceleBulletSpeed);

        if (Mathf.Abs(transform.position.x) > 10f || _goalController.IsGoal)
        {
            Destroy(gameObject);
        }
    }
}
    
