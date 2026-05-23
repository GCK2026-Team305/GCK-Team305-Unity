using EditorAttributes;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.InputSystem;

public class BikeController : MonoBehaviour
{
    [Header("─────────── Config ──────────")]
    [SerializeField] private float steeringAngle = 10f;
    [Header("─────────── Properties ──────────")]
    [SerializeField] private InputAction steering;
    [SerializeField] private InputAction acceleration;
    [Header("─────────── Debug ─────────")]
    [SerializeField, ReadOnly] private float steer;
    [SerializeField, ReadOnly] private float rotZ;
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        steering.Enable();
        acceleration.Enable();
        GetComponent<Rigidbody>().centerOfMass = new Vector3(0, -1.5f, 0);
    }
    void OnDestroy()
    {
        steering.Disable();
        acceleration.Disable();
    }

    void FixedUpdate()
    {
        steer = steering.ReadValue<float>();
        bool isAccel = acceleration.WasPressedThisFrame();

        rotZ = steeringAngle * steer;
        // transform.localEulerAngles = new Vector3(0, 0, rotZ);


    }
}
