using EditorAttributes;
using UnityEngine;

public class Bullet : MonoBehaviour
{
    [SerializeField]
    protected float _bulletSpped = 20.0f;
    [SerializeField]
    protected float _bulletTime = 10.0f;
    [Line(lineThickness: 1f)]

    [SerializeField] GameObject _hitEffect;

    [SerializeField, Rename("割合で減速させる")] bool _useRatio;
    [SerializeField, Clamp(0f, 25565f), HideField(nameof(_useRatio)), Suffix("km/h"), Rename("減速度")] float _slowdownSpeed;
    [SerializeField, Clamp(0f, 100f), ShowField(nameof(_useRatio)), Suffix("%"), Rename("減速割合")] float _slowdownRatio;
    [SerializeField, Clamp(0f, 50f), Suffix("km/h"), Rename("絶対ダメージ")] float _absoluteDamage;

    protected Rigidbody rb;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        Destroy(gameObject, _bulletTime);
        rb = GetComponent<Rigidbody>();
    }

    // Update is called once per frame
    void Update()
    {

    }

    protected virtual void FixedUpdate()
    {
        rb.AddForce(0.0f, 0.0f, -_bulletSpped);
    }

    private void OnTriggerEnter(Collider collision)
    {
        if (collision.gameObject.CompareTag("Player"))
        {
            BikeBoostStack boostStack = collision.gameObject.GetComponent<BikeBoostStack>();
            Instantiate(_hitEffect, transform.position + Vector3.forward * (((collision.gameObject.GetComponent<BikeController>().CurrentSpeedMps * 3.6f) / 100f) + 1f), Quaternion.identity, collision.transform);
            if (boostStack != null && !boostStack.IsInvincible)
            {
                Rigidbody playerRig = collision.gameObject.GetComponent<Rigidbody>();
                if (_useRatio)
                {
                    playerRig.linearVelocity -= Vector3.forward * (playerRig.linearVelocity.z * (_slowdownRatio * .01f));
                    playerRig.linearVelocity -= Vector3.forward * (_absoluteDamage * .28f);
                }
                else
                {
                    playerRig.linearVelocity -= Vector3.forward * (_slowdownSpeed * .28f);
                }
            }
            Destroy(gameObject);
        }
    }
}
