using UnityEngine;

public class Bullt : MonoBehaviour
{
    [SerializeField]
    float _bullet_spped = 20.0f;
    [SerializeField]
    float _bullet_time = 10.0f;

    Rigidbody rb;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        Destroy(gameObject, _bullet_time);
        rb = GetComponent<Rigidbody>();
    }

    // Update is called once per frame
    void Update()
    {
        
    }

    private void FixedUpdate()
    {
        rb.AddForce(0.0f, 0.0f, -_bullet_spped);
    }

    private void OnCollisionEnter(Collision collision)
    {
        if(collision.gameObject.CompareTag("Player"))
        {
            Destroy(gameObject);
        }
    }
}
