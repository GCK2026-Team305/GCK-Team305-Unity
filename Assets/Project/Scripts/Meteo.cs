using UnityEngine;

public class Meteo : MonoBehaviour
{
    [SerializeField]
    float _Meteo_speed;

    float _Meteo_destroy = -10.0f;

    [SerializeField]
    GameObject _DropPoint;

    GameObject _Copy_DropPoint;

    Rigidbody rb;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        rb = GetComponent<Rigidbody>();
        _Copy_DropPoint = Instantiate(_DropPoint, new Vector3(transform.position.x, 0.1f, transform.position.z), Quaternion.identity);
    }

    // Update is called once per frame
    void Update()
    {
        
    }

    private void FixedUpdate()
    {
        rb.AddForce(0.0f, -_Meteo_speed, 0.0f);

        if(transform.position.y < _Meteo_destroy)
        {
            Destroy(gameObject);
            Destroy(_Copy_DropPoint);
        }
    }

    private void OnCollisionEnter(Collision collision)
    {
        if (collision.gameObject.CompareTag("Player"))
        {
            Destroy(gameObject);
            Destroy(_Copy_DropPoint);
        }
    }
}
