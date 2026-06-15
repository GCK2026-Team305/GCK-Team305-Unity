using NUnit.Framework.Constraints;
using Unity.VisualScripting;
using UnityEngine;

public class SmashEnemy : MonoBehaviour
{
    [SerializeField] float smashThreshold = 3.5f;
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {

    }

    // Update is called once per frame
    void Update()
    {

    }

    private void OnTriggerEnter(Collider collider)
    {
        GameObject collObj = collider.gameObject;
        if (collObj.CompareTag("PlayerAura"))
        {
            collObj = collObj.transform.parent.gameObject;
        }
        if (collObj.CompareTag("Player") || collObj.CompareTag("Enemy"))
        {
            Vector3 enemypos = gameObject.GetComponent<Transform>().position;
            Vector3 playerpos = collObj.GetComponent<Transform>().position;

            Vector3 dir = (enemypos - playerpos).normalized;


            Rigidbody rb = this.gameObject.GetComponent<Rigidbody>();
            float power = .7f;
            float speed = smashThreshold;
            Rigidbody colRb;
            if (collObj.TryGetComponent<Rigidbody>(out colRb))
            {
                speed = colRb.linearVelocity.magnitude;
                Debug.Log(speed);
            }
            else
            {
                Debug.Log(collObj.name);
            }

            if (speed < smashThreshold)
            {
                if (collObj.GetComponent<Rigidbody>())
                {
                    collObj.GetComponent<Rigidbody>().linearVelocity = Vector3.zero;
                }
            }
            else
            {
                rb.AddForce(new Vector3(dir.x * power * speed, 4f, dir.z * power * speed), ForceMode.Impulse);
                LifeTimer lt = gameObject.AddComponent<LifeTimer>();
                lt.Initialize(10);
            }
        }
    }
}
