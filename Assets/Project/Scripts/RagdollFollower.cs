using UnityEngine;

public class RagdollFollower : MonoBehaviour
{
    Rigidbody hipsBody;
    Rigidbody[] bodies;
    float[] maxDistances;

    // 許容距離: 0.1f なら、初期位置より10cm以上は離れない
    public void Configure(
        Rigidbody hips,
        Rigidbody[] ragdollBodies,
        float extraDistance = 0.1f)
    {
        hipsBody = hips;
        bodies = ragdollBodies;

        if (hipsBody == null || bodies == null)
        {
            return;
        }

        maxDistances = new float[bodies.Length];

        for (int i = 0; i < bodies.Length; i++)
        {
            Rigidbody body = bodies[i];

            if (body == null || body == hipsBody)
            {
                continue;
            }

            // 生成直後の Hips からの距離を基準にする
            maxDistances[i] =
                Vector3.Distance(hipsBody.position, body.position) +
                Mathf.Max(0f, extraDistance);
        }
    }

    void FixedUpdate()
    {
        if (hipsBody == null || bodies == null || maxDistances == null)
        {
            return;
        }

        Vector3 hipsPosition = hipsBody.position;

        for (int i = 0; i < bodies.Length; i++)
        {
            Rigidbody body = bodies[i];

            if (body == null || body == hipsBody)
            {
                continue;
            }

            Vector3 offset = body.position - hipsPosition;
            float distance = offset.magnitude;
            float maxDistance = maxDistances[i];

            if (distance <= maxDistance || distance < 0.0001f)
            {
                continue;
            }

            Vector3 direction = offset / distance;

            // 上限距離の座標へ強制的に固定
            body.position = hipsPosition + direction * maxDistance;

            // Hips から遠ざかる向きの速度だけを除去
            float outwardVelocity =
                Vector3.Dot(body.linearVelocity, direction);

            if (outwardVelocity > 0f)
            {
                body.linearVelocity -= direction * outwardVelocity;
            }
        }
    }
}
