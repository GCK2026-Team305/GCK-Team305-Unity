using EditorAttributes;
using UnityEngine;

public class Rock : MonoBehaviour
{
    [SerializeField]float _launchForce;
    [SerializeField] GameObject _shockWave;
    [SerializeField] float _rockTime;

    BikeController _bike;

    bool _canShockWave = true;  // è’åÇîgÇèoÇ∑Ç©

    Rigidbody _rb;
    [Line(lineThickness: 1f)]
    [SerializeField, Rename("äÑçáÇ≈å∏ë¨Ç≥ÇπÇÈ")] bool _useRatio;
    [SerializeField, Clamp(0f, 25565f), HideField(nameof(_useRatio)), Suffix("km/h"), Rename("å∏ë¨ìx")] float _slowdownSpeed;
    [SerializeField, Clamp(0f, 100f), ShowField(nameof(_useRatio)), Suffix("%"), Rename("å∏ë¨äÑçá")] float _slowdownRatio;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        _bike = GameObject.FindAnyObjectByType<BikeController>();
        _rb = GetComponent<Rigidbody>();
        //_rb.constraints = RigidbodyConstraints.FreezePositionZ;
        _rb.AddForce(_launchForce, 0.0f, 0.0f, ForceMode.Impulse);

        //Destroy(gameObject, _rockTime);
    }

    // Update is called once per frame
    void Update()
    {
        if(transform.position.x < -50.0f||_bike.transform.position.z > transform.position.z)
        {
            Destroy(gameObject);
        }
    }

    private void OnCollisionEnter(Collision collision)
    {
        if (collision.gameObject.CompareTag("Player"))
        {
            BikeBoostStack boostStack = collision.gameObject.GetComponent<BikeBoostStack>();
            if (!boostStack.IsInvincible && boostStack)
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
        }

        //if (_canShockWave)
        //{
        //    if (collision.gameObject.CompareTag("Road") || collision.gameObject.CompareTag("Player"))
        //    {
        //        Instantiate(_shockWave, new Vector3(transform.position.x, 0.1f, transform.position.z), Quaternion.identity);
        //        _canShockWave = false;
        //    }
        //}
    }
}