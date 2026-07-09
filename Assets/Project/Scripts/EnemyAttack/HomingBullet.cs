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
        rb.AddForce(0.0f, 0.0f, -_bulletSpped);

        _trailRenderer.startColor = Color.white;
        _trailRenderer.endColor = Color.white;

        Vector3 bikePos = _bike.transform.position;
        float bikeSpeed = _bike.CurrentSpeedMps * 3.6f;

        float distance = transform.position.z - bikePos.z;

        float bulletReachTime = distance / bikeSpeed;

        if(_homingTime < bulletReachTime)
        {
            _trailRenderer.startColor = Color.red;
            _trailRenderer.endColor = Color.red;
            float pos_x = Mathf.Lerp(transform.position.x,bikePos.x,_homingRate);
            transform.position = new Vector3(pos_x, transform.position.y, transform.position.z);
        }
    }
}