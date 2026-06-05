using System.Collections;
using System.Linq;
using UnityEngine;

public class BikeTestProbe : MonoBehaviour
{
    public BikeController controller;
    public float duration = 5f;
    public float sampleInterval = 0.5f;

    IEnumerator Start()
    {
        if (controller == null)
        {
            controller = FindFirstObjectByType<BikeController>();
        }

        if (controller == null)
        {
            Debug.LogError("[BikeTest] BikeController not found.");
            Application.Quit(1);
            yield break;
        }

        controller.useDebugInput = true;
        controller.debugInput = new Vector2(1f, 1f);

        float elapsed = 0f;
        float nextSample = 0f;

        while (elapsed < duration)
        {
            if (elapsed >= nextSample)
            {
                Vector3 velocity = controller.GetComponent<Rigidbody>().linearVelocity;
                Vector3 euler = controller.transform.eulerAngles;
                float steeringAngle = controller.axleInfos
                    .Where(a => a != null && a.steering && a.Wheel != null)
                    .Select(a => a.Wheel.steerAngle)
                    .DefaultIfEmpty(0f)
                    .First();
                Debug.Log(
                    $"[BikeTest] t={elapsed:0.00}s pos={controller.transform.position} vel={velocity} yaw={euler.y:0.0} steer={steeringAngle:0.0}"
                );
                nextSample += sampleInterval;
            }

            elapsed += Time.deltaTime;
            yield return null;
        }

        Vector3 finalVelocity = controller.GetComponent<Rigidbody>().linearVelocity;
        float finalSteeringAngle = controller.axleInfos
            .Where(a => a != null && a.steering && a.Wheel != null)
            .Select(a => a.Wheel.steerAngle)
            .DefaultIfEmpty(0f)
            .First();
        Debug.Log(
            $"[BikeTest] done pos={controller.transform.position} vel={finalVelocity} yaw={controller.transform.eulerAngles.y:0.0} steer={finalSteeringAngle:0.0}"
        );
        Application.Quit(0);
    }
}
