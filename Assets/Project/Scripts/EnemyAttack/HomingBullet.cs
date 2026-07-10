using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.Rendering;

public class HomingBullet : Bullet
{
    [SerializeField] float _homingTime = 5.0f;
    [SerializeField, Range(0.0f, 1.0f)] float _homingRate = 0.5f;

    BikeController _bike;

    TrailRenderer _trailRenderer;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        Destroy(gameObject, _bulletTime);
        rb = GetComponent<Rigidbody>();

        _trailRenderer = GetComponent<TrailRenderer>();

        _bike = GameObject.FindAnyObjectByType<BikeController>();
    }

    // Update is called once per frame
    void Update()
    {

    }

    protected override void FixedUpdate()
    {
        Vector3 bikePos = _bike.transform.position;
        float bikeSpeed = _bike.CurrentSpeedMps;

        float distance = transform.position.z - bikePos.z;

        if (distance == 0.0f)
            distance = Mathf.Epsilon;

        float bulletReachTime = distance / (bikeSpeed + _bulletSpped);

        if (_homingTime < bulletReachTime)
        {
            float speedX = (bikePos.x - transform.position.x) / (bulletReachTime * _homingRate);

            rb.linearVelocity = new Vector3(speedX, 0.0f, -_bulletSpped);
        }
        else
        {
            rb.linearVelocity = new Vector3(rb.linearVelocity.x, rb.linearVelocity.y, -_bulletSpped);

            _trailRenderer.startColor = Color.white;
            _trailRenderer.endColor = Color.white;
        }
    }
}