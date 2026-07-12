using UnityEngine;

public class OilSlowZone : MonoBehaviour
{
    private string _playerTag = "Player";
    GameplayTuning.OilTuning tuning;

    void Awake()
    {
        if (!GameplayTuningProvider.TryGet(out GameplayTuning gameplayTuning))
        {
            enabled = false;
            return;
        }

        tuning = gameplayTuning.Obstacles.Oil;
    }

    void OnTriggerStay(Collider other)
    {
        SlowDown(other);
    }

    void OnCollisionStay(Collision collision)
    {
        SlowDown(collision.collider);
    }

    void SlowDown(Collider other)
    {
        //リジットボディ取得
        Rigidbody rb = other.GetComponentInParent<Rigidbody>();
        if (rb == null)
        {
            rb = other.GetComponentInChildren<Rigidbody>();
        }

        if (rb == null)
        {
            return;
        }
    　　//子クラスまで見る
        if (!other.CompareTag(_playerTag) && !rb.CompareTag(_playerTag))
        {
            return;
        }

        Vector3 velocity = rb.linearVelocity;
        Vector3 horizontalVelocity = new Vector3(velocity.x, 0f, velocity.z);
        float speedMps = horizontalVelocity.magnitude;
        float oilMaxSpeedMps = tuning.MaxSpeedKmh / 3.6f;

        //プレイヤーを最大で４０キロの速度になるまで落とす　oilMaxSpeedMpsで変更可能
        if (speedMps <= oilMaxSpeedMps)
        {
            return;
        }

        //速度を減らす
        float slowdownMps = (tuning.SlowdownKmhPerSecond / 3.6f) * Time.fixedDeltaTime;
        float newSpeedMps = Mathf.MoveTowards(speedMps, oilMaxSpeedMps, slowdownMps);
        Vector3 slowedHorizontalVelocity = horizontalVelocity.normalized * newSpeedMps;

        rb.linearVelocity = new Vector3(
            slowedHorizontalVelocity.x,
            velocity.y,
            slowedHorizontalVelocity.z
        );
    }
}
