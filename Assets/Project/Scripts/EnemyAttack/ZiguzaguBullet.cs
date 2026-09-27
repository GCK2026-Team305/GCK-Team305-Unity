using UnityEngine;

public class ZiguzaguBullet : Bullet
{
    [SerializeField] float _ziguzaguTime = 2.0f;
    [SerializeField] float _rotate = 45.0f;

    float _time;
    Vector3 _direction;
    Vector3 _forward;
    Vector3 _angle;

    GoalController _goalController;

    void Start()
    {
        Destroy(gameObject, _bulletTime);
        rb = GetComponent<Rigidbody>();

        _direction = new Vector3(0, 0, -1);
        // = new Vector3(0.0f, 1.0f, 0.0f);

        GameObject game = GameObject.FindWithTag("Goal");
        _goalController = game.GetComponent<GoalController>();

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
            transform.rotation = Quaternion.Euler(-90.0f, _rotate, 0.0f);
            UpdateForward();
            _time = 0.0f;
        }

        rb.linearVelocity = _forward * _bulletSpped;

        if (Mathf.Abs(transform.position.x) > 10f || _goalController.IsGoal)
        {
            Destroy(gameObject);
        }
    }

    void UpdateForward()
    {
        _forward = Quaternion.Euler(0f, _rotate, 0f) * _direction;
    }
}
