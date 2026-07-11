using EditorAttributes;
using UnityEngine;

public class Meteo : MonoBehaviour
{
    [SerializeField]
    float _MeteoSpeed;

    float _MeteoDestroy = -10.0f;

    [SerializeField]
    GameObject _DropPoint;

    GameObject _CopyDropPoint;

    Rigidbody _rb;
    [Line(lineThickness: 1f)]
    [SerializeField, Rename("割合で減速させる")] bool _useRatio;
    [SerializeField, Clamp(0f, 25565f), HideField(nameof(_useRatio)), Suffix("km/h"), Rename("減速度")] float _slowdownSpeed;
    [SerializeField, Clamp(0f, 100f), ShowField(nameof(_useRatio)), Suffix("%"), Rename("減速割合")] float _slowdownRatio;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        _rb = GetComponent<Rigidbody>();
        _CopyDropPoint = Instantiate(_DropPoint, new Vector3(0f, 0.1f, transform.position.z), Quaternion.identity);
    }

    // Update is called once per frame
    void Update()
    {

    }

    private void FixedUpdate()
    {
        _rb.AddForce(0.0f, -_MeteoSpeed, 0.0f);

        if (transform.position.y < _MeteoDestroy)
        {
            Destroy(gameObject);
            Destroy(_CopyDropPoint);
        }
    }

    private void OnCollisionEnter(Collision collision)
    {
        if (collision.gameObject.CompareTag("Player"))
        {
            BikeBoostStack boostStack = collision.gameObject.GetComponent<BikeBoostStack>();
            if (boostStack != null && !boostStack.IsInvincible)
            {
                Rigidbody playerRig = collision.gameObject.GetComponent<Rigidbody>();
                if (_useRatio)
                {
                    playerRig.linearVelocity -= Vector3.forward * (playerRig.linearVelocity.z * (_slowdownRatio * .01f));
                }
                else
                {
                    playerRig.linearVelocity -= Vector3.forward * (_slowdownSpeed * .28f);
                } 
            }
            Destroy(gameObject);
            Destroy(_CopyDropPoint);
        }
    }
}
