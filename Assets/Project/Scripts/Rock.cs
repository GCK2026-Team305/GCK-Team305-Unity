using UnityEngine;

public class Rock : MonoBehaviour
{
    BikeController _bike;
    Rigidbody _rb;
    GameplayTuning.RockTuning tuning;
    [SerializeField] private Mesh[] _mesh;
    SoundLoopHandle _rollLoopHandle = SoundLoopHandle.Invalid;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        if (!GameplayTuningProvider.TryGet(out GameplayTuning gameplayTuning))
        {
            enabled = false;
            return;
        }

        tuning = gameplayTuning.Obstacles.Rock;
        _bike = GameObject.FindAnyObjectByType<BikeController>();
        _rb = GetComponent<Rigidbody>();
        if (_bike == null || _rb == null || _mesh == null || _mesh.Length == 0)
        {
            Debug.LogError("Rock requires an active BikeController and Rigidbody.", this);
            enabled = false;
            return;
        }

        SetMesh();
        _rb.AddForce(tuning.LaunchForce, 0.0f, 0.0f, ForceMode.Impulse);
        _rollLoopHandle = SoundManager.Instance != null
            ? SoundManager.Instance.StartLoop(SoundCueType.RockRoll, transform)
            : SoundLoopHandle.Invalid;
    }

    void OnDestroy()
    {
        SoundManager.Instance?.StopLoop(_rollLoopHandle);
    }

    // Update is called once per frame
    void Update()
    {
        if (_bike != null && (transform.position.x < -50.0f || _bike.transform.position.z > transform.position.z))
        {
            Destroy(gameObject);
        }
    }

    private void OnCollisionEnter(Collision collision)
    {
        if (collision.gameObject.CompareTag("Player"))
        {
            SoundManager.Instance?.PlaySeAtPosition(SoundCueType.PlayerAttack, transform.position);
            BikeBoostStack boostStack = collision.gameObject.GetComponent<BikeBoostStack>();
            if (boostStack != null && !boostStack.IsInvincible)
            {
                Rigidbody playerRig = collision.gameObject.GetComponent<Rigidbody>();
                if (playerRig == null)
                {
                    return;
                }

                if (tuning.UseRatio)
                {
                    playerRig.linearVelocity -= Vector3.forward * (playerRig.linearVelocity.z * (tuning.SlowdownRatio * .01f));
                }
                else
                {
                    playerRig.linearVelocity -= Vector3.forward * (tuning.SlowdownSpeedKmh * .28f);
                }
            }
        }
    }

    void SetMesh()
    {
        int randomIndex = Random.Range(0, _mesh.Length);

        Mesh mesh = _mesh[randomIndex];

        // Debug.Log(randomIndex);

        MeshFilter meshFilter = GetComponent<MeshFilter>();

        meshFilter.mesh = mesh;
    }
}
