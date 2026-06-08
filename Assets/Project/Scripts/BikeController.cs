using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class BikeController : MonoBehaviour
{
    public List<AxleInfo> axleInfos;
    public float maxMotorTorque;
    public float maxSteeringAngle;
    public float maxBrakeTorque = 500f;
    public bool overrideCenterOfMass;
    public Vector3 centerOfMassOffset = new Vector3(0f, -0.5f, -0.2f);
    public float inputDeadzone = 0.1f;
    public float steeringAtSpeedReduction = 0.015f;
    public float lowSpeedSteeringMultiplier = 1.6f;
    public float highSpeedSteeringMultiplier = 0.9f;
    public float maxSteeringSpeed = 28f;
    public float reverseSpeedThreshold = 1.5f;
    public float reverseTorqueMultiplier = 0.7f;
    public float steeringResponse = 60f;
    public float steeringReturnRate = 35f;
    public float steeringEaseInSpeed = 5f;
    public float steeringEaseOutSpeed = 30f;
    public float minimumYawRate = 0.55f;
    public float maximumYawRate = 0.22f;
    public float yawRateResponse = 5f;
    public float minimumSteeringScale = 0.8f;
    public float maxLeanAngle = 18f;
    public float leanSmoothSpeed = 8f;
    public float leanSpeedStart = 2f;
    public float leanSpeedEnd = 22f;
    public Transform visualRoot;
    public bool useDebugInput;
    public Vector2 debugInput;
    public bool logTransformChanges;
    public float transformLogInterval = 0.2f;
    public bool logInputValues;

    Rigidbody rb;
    float currentSteeringAngle;
    float currentLeanAngle;
    float nextTransformLogTime;
    readonly List<Transform> leanTargets = new List<Transform>();
    readonly List<Quaternion> leanBaseRotations = new List<Quaternion>();

    public float CurrentSpeedMps => rb != null ? rb.linearVelocity.magnitude : 0f;

    void Awake()
    {
        rb = GetComponent<Rigidbody>();
        rb.centerOfMass = centerOfMassOffset;
        rb.constraints = RigidbodyConstraints.FreezeRotationX | RigidbodyConstraints.FreezeRotationZ;
        rb.maxAngularVelocity = 5f;
        rb.interpolation = RigidbodyInterpolation.Interpolate;
        rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;

        leanTargets.Clear();
        leanBaseRotations.Clear();
        if (visualRoot != null)
        {
            leanTargets.Add(visualRoot);
            leanBaseRotations.Add(visualRoot.localRotation);
        }
        else
        {
            foreach (Transform child in transform)
            {
                if (child.GetComponent<WheelCollider>() != null)
                {
                    continue;
                }

                leanTargets.Add(child);
                leanBaseRotations.Add(child.localRotation);
                break;
            }
        }
    }

    public void ApplyLocalPositionToVisuals(WheelCollider collider)
    {
        if (collider.transform.childCount == 0)
        {
            return;
        }
        Transform visualWheel = collider.transform.GetChild(0);
        Vector3 position;
        Quaternion rotation;
        collider.GetWorldPose(out position, out rotation);
        visualWheel.transform.position = position;
        visualWheel.transform.rotation = rotation;
    }
    public void FixedUpdate()
    {
        if (transform.position.y < -100)
        {
            transform.position = new Vector3(0f, 5f, 0f);
            GetComponent<Rigidbody>().linearVelocity = Vector3.zero;
            GetComponent<Rigidbody>().angularVelocity = Vector3.zero;
        }
        float throttleInput = useDebugInput ? debugInput.y : Input.GetAxisRaw("Vertical");
        if (Mathf.Abs(throttleInput) < inputDeadzone)
        {
            throttleInput = 0f;
        }

        float steeringInput = useDebugInput ? debugInput.x : Input.GetAxisRaw("Horizontal");
        if (Mathf.Abs(steeringInput) < inputDeadzone)
        {
            steeringInput = 0f;
        }

        float motor = 0f;
        float brake = 0f;
        float speed = rb.linearVelocity.magnitude;

        if (throttleInput > 0f)
        {
            motor = maxMotorTorque * throttleInput;
        }
        else if (throttleInput < 0f)
        {
            if (speed < reverseSpeedThreshold)
            {
                motor = maxMotorTorque * throttleInput * reverseTorqueMultiplier;
            }
            else
            {
                brake = maxBrakeTorque * -throttleInput;
            }
        }

        float speedT = Mathf.InverseLerp(steeringEaseInSpeed, steeringEaseOutSpeed, speed);
        speedT = Mathf.SmoothStep(0f, 1f, speedT);

        float steeringScale = Mathf.Lerp(lowSpeedSteeringMultiplier, highSpeedSteeringMultiplier, speedT);
        steeringScale = Mathf.Max(steeringScale, minimumSteeringScale);
        float targetSteering = maxSteeringAngle * steeringInput * steeringScale;
        float steeringRate = Mathf.Abs(steeringInput) > 0f ? steeringResponse : steeringReturnRate;
        currentSteeringAngle = Mathf.MoveTowards(
            currentSteeringAngle,
            targetSteering,
            steeringRate * Time.fixedDeltaTime
        );

        float leanSpeedT = Mathf.InverseLerp(leanSpeedStart, leanSpeedEnd, speed);
        leanSpeedT = Mathf.SmoothStep(0f, 1f, leanSpeedT);
        float targetLeanAngle = -currentSteeringAngle * (maxLeanAngle / Mathf.Max(0.001f, maxSteeringAngle)) * leanSpeedT;
        currentLeanAngle = Mathf.MoveTowards(
            currentLeanAngle,
            targetLeanAngle,
            leanSmoothSpeed * Time.fixedDeltaTime
        );

        for (int i = 0; i < leanTargets.Count; i++)
        {
            if (leanTargets[i] == null)
            {
                continue;
            }

            leanTargets[i].localRotation = leanBaseRotations[i] * Quaternion.Euler(0f, 0f, currentLeanAngle);
        }

        foreach (AxleInfo axleInfo in axleInfos)
        {
            if (axleInfo.Wheel == null)
            {
                continue;
            }

            if (axleInfo.steering)
            {
                axleInfo.Wheel.steerAngle = currentSteeringAngle;
            }
            else
            {
                axleInfo.Wheel.steerAngle = 0f;
            }

            if (axleInfo.motor)
            {
                axleInfo.Wheel.motorTorque = motor;
                axleInfo.Wheel.brakeTorque = brake;
            }
            else
            {
                axleInfo.Wheel.motorTorque = 0f;
                axleInfo.Wheel.brakeTorque = 0f;
            }

            ApplyLocalPositionToVisuals(axleInfo.Wheel);
        }

        if (steeringInput != 0f)
        {
            float desiredYawRate = steeringInput * Mathf.Lerp(minimumYawRate, maximumYawRate, speedT);
            float yawError = desiredYawRate - rb.angularVelocity.y;
            rb.AddRelativeTorque(new Vector3(0f, yawError * yawRateResponse, 0f), ForceMode.Acceleration);
        }

        if (logTransformChanges && Time.time >= nextTransformLogTime)
        {
            Vector3 position = transform.position;
            Vector3 euler = transform.eulerAngles;
            Vector3 velocity = rb.linearVelocity;
            Vector3 angularVelocity = rb.angularVelocity;
            string message =
                $"[BikeTransform] t={Time.time:0.00} pos=({position.x:0.000},{position.y:0.000},{position.z:0.000}) " +
                $"rot=({euler.x:0.0},{euler.y:0.0},{euler.z:0.0}) vel=({velocity.x:0.000},{velocity.y:0.000},{velocity.z:0.000}) " +
                $"angVel=({angularVelocity.x:0.000},{angularVelocity.y:0.000},{angularVelocity.z:0.000}) steer={currentSteeringAngle:0.0}";

            if (logInputValues)
            {
                message += $" input=({steeringInput:0.00},{throttleInput:0.00})";
            }

            Debug.Log(message);
            nextTransformLogTime = Time.time + transformLogInterval;
        }
    }
}
[System.Serializable]
public class AxleInfo
{
    public WheelCollider Wheel;
    public bool motor;
    public bool steering;
}
