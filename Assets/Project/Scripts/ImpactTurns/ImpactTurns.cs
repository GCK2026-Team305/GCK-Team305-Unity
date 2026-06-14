using UnityEngine;

public class ImpactTurns : MonoBehaviour
{
    [SerializeField] private float returnSpeed = 90f;

    private bool isTouchingGuardrail;

    private void Update()
    {
        if (!isTouchingGuardrail)
        {
            return;
        }

        Vector3 angles = transform.eulerAngles;
        float currentY = Mathf.DeltaAngle(0f, angles.y);
        float currentZ = Mathf.DeltaAngle(0f, angles.z);
        float nextY = Mathf.MoveTowardsAngle(currentY, 0f, returnSpeed * Time.deltaTime);
        float nextZ = Mathf.MoveTowardsAngle(currentZ, 0f, returnSpeed * Time.deltaTime);

        transform.eulerAngles = new Vector3(angles.x, nextY, nextZ);
    }

    private void OnCollisionStay(Collision collision)
    {
        if (collision.gameObject.CompareTag("Guardrail"))
        {
            isTouchingGuardrail = true;
        }
    }

    private void OnCollisionExit(Collision collision)
    {
        if (collision.gameObject.CompareTag("Guardrail"))
        {
            isTouchingGuardrail = false;
        }
    }

    private void OnTriggerStay(Collider other)
    {
        if (other.CompareTag("Guardrail"))
        {
            isTouchingGuardrail = true;
        }
    }

    private void OnTriggerExit(Collider other)
    {
        if (other.CompareTag("Guardrail"))
        {
            isTouchingGuardrail = false;
        }
    }
}