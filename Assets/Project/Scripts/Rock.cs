using EditorAttributes;
using UnityEngine;

public class Rock : MonoBehaviour
{
    [SerializeField]
    float _RockSpeed;
    [SerializeField]
    GameObject _shockWave;

    BikeController _bike;

    float _second;
    bool _canShock = true; // è’åÇÇó^Ç¶ÇƒÇ¢Ç¢Ç©
    bool _canShockWave = true;  // è’åÇîgÇèoÇ∑Ç©

    [SerializeField, Rename("PlayerÇ…ìñÇΩÇÈÇ‹Ç≈ÇÃéûä‘ÇíºÇ≈ì¸óÕ")] bool _useSecond;
    [SerializeField, Rename("ïb")] float _Scond;

    Rigidbody _rb;
    [Line(lineThickness: 1f)]
    [SerializeField, Rename("äÑçáÇ≈å∏ë¨Ç≥ÇπÇÈ")] bool _useRatio;
    [SerializeField, Clamp(0f, 25565f), HideField(nameof(_useRatio)), Suffix("km/h"), Rename("å∏ë¨ìx")] float _slowdownSpeed;
    [SerializeField, Clamp(0f, 100f), ShowField(nameof(_useRatio)), Suffix("%"), Rename("å∏ë¨äÑçá")] float _slowdownRatio;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        _rb = GetComponent<Rigidbody>();
        _rb.constraints = RigidbodyConstraints.FreezeAll;
        _second = 3.2f;// Mathf.Abs(transform.position.y) / _RockSpeed;
        if (_useSecond)
        {
            _second = _Scond;
        }
        _bike = GameObject.FindAnyObjectByType<BikeController>();
    }

    // Update is called once per frame
    void Update()
    {

    }

    private void FixedUpdate()
    {
        if (!GameStartManager.IsGameStarted) return;

        Rigidbody bikeRb = _bike.GetComponent<Rigidbody>();
        float bikeSpeed = bikeRb.linearVelocity.z;

        float dis = _second * bikeSpeed;
        float distance = transform.position.z - _bike.transform.position.z;

        //Debug.Log("dis" + dis + "distance" + distance);

        if (_canShock && dis > distance)
        {
            _rb.constraints = RigidbodyConstraints.None;
            _rb.constraints = RigidbodyConstraints.FreezePositionZ;
            _rb.AddForce(-_RockSpeed, 0.0f, 0.0f, ForceMode.Impulse);

            _canShock = false;  // Ç∑Ç≈Ç…ó^Ç¶èIÇ¶ÇΩ
        }


        if (transform.position.z + 30.0f < _bike.transform.position.z)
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

        if (_canShockWave)
        {
            if (collision.gameObject.CompareTag("") || collision.gameObject.CompareTag("Player"))
            {
                {
                    Instantiate(_shockWave, new Vector3(transform.position.x, 0.1f, transform.position.z), Quaternion.identity);
                    _canShockWave = false;
                }
            }
        }
    }
}