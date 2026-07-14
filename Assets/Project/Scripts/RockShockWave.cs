using UnityEngine;

public class RockShockWave : MonoBehaviour
{
    GameplayTuning.RockShockwaveTuning tuning;

    void Awake()
    {
        if (!GameplayTuningProvider.TryGet(out GameplayTuning gameplayTuning))
        {
            enabled = false;
            return;
        }

        tuning = gameplayTuning.Obstacles.RockShockwave;
    }

    // Update is called once per frame
    void Update()
    {
        if (transform.localScale.x >= 20.0f)
            Destroy(gameObject);
    }

    private void FixedUpdate()
    {
        transform.localScale = new Vector3(transform.localScale.x + tuning.GrowthSpeed, 0.01f, transform.localScale.z + tuning.GrowthSpeed);
    }

    private void OnTriggerEnter(Collider collision)
    {
        if (collision.gameObject.CompareTag("Player"))
        {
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
}
