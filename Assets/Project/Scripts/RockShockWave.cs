using EditorAttributes;
using UnityEngine;

public class RockShockWave : MonoBehaviour
{
    [SerializeField] float _growthSpeed = 0.1f;  // ‘å‚«‚­‚È‚Á‚Ä‚¢‚­‘¬“x

    [Line(lineThickness: 1f)]
    [SerializeField, Rename("Š„‡‚ÅŒ¸‘¬‚³‚¹‚é")] bool _useRatio;
    [SerializeField, Clamp(0f, 25565f), HideField(nameof(_useRatio)), Suffix("km/h"), Rename("Œ¸‘¬“x")] float _slowdownSpeed;
    [SerializeField, Clamp(0f, 100f), ShowField(nameof(_useRatio)), Suffix("%"), Rename("Œ¸‘¬Š„‡")] float _slowdownRatio;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {
        if(transform.localScale.x >= 20.0f)
            Destroy(gameObject);
    }

    private void FixedUpdate()
    {
        transform.localScale = new Vector3(transform.localScale.x + _growthSpeed, 0.01f, transform.localScale.z + _growthSpeed);
    }

    private void OnTriggerEnter(Collider collision)
    {
        if (collision.gameObject.CompareTag("Player"))
        {
            BikeBoostStack boostStack = collision.gameObject.GetComponent<BikeBoostStack>();
            if (!boostStack.IsInvincible && boostStack)
            {
                Rigidbody playerRig = collision.gameObject.GetComponent<Rigidbody>();
                if (_useRatio)
                {
                    playerRig.linearVelocity -= Vector3.forward * (playerRig.linearVelocity.z * (_slowdownRatio * .01f));
                }
                else
                {
                    playerRig.linearVelocity -= Vector3.forward * (_slowdownSpeed * .28f);
                }
            }
        }
    }
}
