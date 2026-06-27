using NUnit.Framework.Constraints;
using Unity.VisualScripting;
using UnityEngine;

public class SmashEnemy : MonoBehaviour
{
    [SerializeField] float smashThreshold = 3.5f;
    [SerializeField] float SmashMaxHeight = 1.0f;
    [SerializeField] float Power = .1f;
    [SerializeField] float Height = .5f;

    // 吹っ飛ばし処理を行ったかを判定するフラグ
    private bool _hasSmashed = false;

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
            float power = .1f;
            float height = .5f;
            float speed = smashThreshold;
            float smashHeight = SmashMaxHeight;
            Rigidbody colRb;
            if (collObj.TryGetComponent<Rigidbody>(out colRb))
            {
                speed = colRb.linearVelocity.magnitude;
                smashHeight = speed;
                Debug.Log(speed);
            }
            else
            {
                Debug.Log(collObj.name);
            }

            if (smashHeight > SmashMaxHeight)
                smashHeight = SmashMaxHeight;

            if (speed < smashThreshold)
            {
                if (collObj.GetComponent<Rigidbody>())
                {
                    collObj.GetComponent<Rigidbody>().linearVelocity = Vector3.zero;
                }
            }
            else
            {
                // まだ吹っ飛ばされていない場合のみ処理を行う
                if(!_hasSmashed)
                {
                    _hasSmashed = true; // フラグを立てて、2回目以降の処理を防ぐ

                    rb.AddForce(new Vector3(dir.x * Power * speed, smashHeight * Height, dir.z * Power * speed), ForceMode.Impulse);
                    LifeTimer lt = gameObject.AddComponent<LifeTimer>();

                    if (GameManager.Instance != null)
                    {
                        GameManager.Instance.AddDefeatedEnemy();
                    }
                    lt.Initialize(10);
                }
            }
        }
    }
}
