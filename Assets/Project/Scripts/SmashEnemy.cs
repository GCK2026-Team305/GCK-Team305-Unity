using NUnit.Framework.Constraints;
using Unity.VisualScripting;
using UnityEngine;

public class SmashEnemy : MonoBehaviour
{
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
        if (collider.gameObject.CompareTag("Player") || collider.gameObject.CompareTag("Enemy"))
        {
            Vector3 enemypos = gameObject.GetComponent<Transform>().position;
            Vector3 playerpos = collider.gameObject.GetComponent<Transform>().position;

            Vector3 dir = (enemypos - playerpos).normalized;


            Rigidbody rb = this.gameObject.GetComponent<Rigidbody>();
            float power = .7f;
            float speed = 3.5f;
            if (collider.GetComponent<Rigidbody>())
            {
                speed = collider.gameObject.GetComponent<Rigidbody>().linearVelocity.magnitude;
            }

            if (speed < 3.5f)
            {
                if (collider.GetComponent<Rigidbody>())
                {
                    collider.gameObject.GetComponent<Rigidbody>().linearVelocity = Vector3.zero;
                }
            }
            else
            {
                rb.AddForce(new Vector3(dir.x * power * speed, 4f, dir.z * power * speed), ForceMode.Impulse);

            }
        }
    }
}
