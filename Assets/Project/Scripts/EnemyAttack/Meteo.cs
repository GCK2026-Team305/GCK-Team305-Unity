using UnityEngine;

public class Meteo : MonoBehaviour
{
    float _MeteoDestroy = -10.0f;

    [SerializeField]
    GameObject _DropPoint;

    GameObject _CopyDropPoint;

    Rigidbody _rb;
    GameplayTuning.MeteoTuning tuning;
    SoundLoopHandle _fallLoopHandle = SoundLoopHandle.Invalid;

    void Awake()
    {
        if (!GameplayTuningProvider.TryGet(out GameplayTuning gameplayTuning))
        {
            enabled = false;
            return;
        }

        tuning = gameplayTuning.EnemyAttacks.Meteo;
    }

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        _rb = GetComponent<Rigidbody>();
        _CopyDropPoint = Instantiate(_DropPoint, new Vector3(0f, 0.1f, transform.position.z), Quaternion.identity);
        _fallLoopHandle = SoundManager.Instance != null
            ? SoundManager.Instance.StartLoop(SoundCueType.RockRoll, transform)
            : SoundLoopHandle.Invalid;
    }

    void OnDestroy()
    {
        SoundManager.Instance?.StopLoop(_fallLoopHandle);
    }

    private void FixedUpdate()
    {
        _rb.AddForce(0.0f, -tuning.FallSpeed, 0.0f);

        if (transform.position.y < _MeteoDestroy)
        {
            Destroy(gameObject);
            Destroy(_CopyDropPoint);
        }
    }

    private void OnCollisionEnter(Collision collision)
    {
        SoundManager.Instance?.StopLoop(_fallLoopHandle);
        _fallLoopHandle = SoundLoopHandle.Invalid;
        SoundManager.Instance?.PlaySeAtPosition(SoundCueType.Explosion, transform.position);

        if (collision.gameObject.CompareTag("Player"))
        {
            BikeBoostStack boostStack = collision.gameObject.GetComponent<BikeBoostStack>();
            if (boostStack != null && !boostStack.IsInvincible)
            {
                Rigidbody playerRig = collision.gameObject.GetComponent<Rigidbody>();
                if (tuning.UseRatio)
                {
                    playerRig.linearVelocity -= Vector3.forward * (playerRig.linearVelocity.z * (tuning.SlowdownRatio * .01f));
                }
                else
                {
                    playerRig.linearVelocity -= Vector3.forward * (tuning.SlowdownSpeedKmh * .28f);
                } 
            }
            Destroy(gameObject);
            Destroy(_CopyDropPoint);
        }
    }
}
