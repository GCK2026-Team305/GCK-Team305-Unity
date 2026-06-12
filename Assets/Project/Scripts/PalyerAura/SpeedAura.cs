using UnityEngine;

public class SpeedAura : MonoBehaviour
{
    [SerializeField] private Transform _aura;

    [SerializeField] private float _aura_minScale = 0.0f;
    [SerializeField] private float _aura_maxScale = 3.0f;
    [SerializeField] private float _aura_startSpeedKmh = 100.0f;
    [SerializeField] private float _aura_maxSpeedKmh = 300.0f;
    [SerializeField] private float _aura_smooth = 8.0f;

    private Vector3 _aura_baseScale;
    private Rigidbody bikeRig;

    void Start()
    {
        Debug.Log("SpeedAura Start");

        if (_aura == null)
        {
            Debug.LogError("_aura ‚ªİ’è‚³‚ê‚Ä‚¢‚Ü‚¹‚ñ");
            return;
        }

        _aura_baseScale = _aura.localScale;

        GameObject player = GameObject.FindWithTag("Player");
        Debug.Log("Player: " + player);

        if (player == null)
        {
            Debug.LogError("Playerƒ^ƒO‚ÌƒIƒuƒWƒFƒNƒg‚ªŒ©‚Â‚©‚è‚Ü‚¹‚ñ");
            return;
        }

        bikeRig = player.GetComponent<Rigidbody>();

        if (bikeRig == null)
        {
            bikeRig = player.GetComponentInParent<Rigidbody>();
        }

        if (bikeRig == null)
        {
            bikeRig = player.GetComponentInChildren<Rigidbody>();
        }

        Debug.Log("Rigidbody: " + bikeRig);

        if (bikeRig == null)
        {
            Debug.LogError("Player‚©‚çRigidbody‚ğæ“¾‚Å‚«‚Ü‚¹‚ñ‚Å‚µ‚½");
        }
    }

    void Update()
    {
        if (bikeRig == null)
        {
            return;
        }

        float KmhSpeed = bikeRig.linearVelocity.magnitude * 3.6f;
        Debug.Log("Speed: " + KmhSpeed.ToString("F1") + " km/h");
        //‘æˆêˆø”‚P‚O‚O@‚Q‚ª‚R‚O‚O@‚R‚ª‚P‚O‚O@‚È‚çspeedRate ‚Í@‚O‚É‚È‚é@’l‚Í‚O`‚P‚ğ•Ô‚·
        float speedRate = Mathf.InverseLerp(
            _aura_startSpeedKmh,
            _aura_maxSpeedKmh,
            KmhSpeed
        );
        


        float scale = Mathf.Lerp(
            _aura_minScale,
            _aura_maxScale,
            speedRate
        );

        if (KmhSpeed <= _aura_startSpeedKmh) scale = 0f;

            Vector3 targetScale = new Vector3(
            _aura_baseScale.x * scale,
            _aura_baseScale.y * scale,
            _aura_baseScale.z
        );

        _aura.localScale = Vector3.Lerp(
            _aura.localScale,
            targetScale,
            Time.deltaTime * _aura_smooth
        );
    }
}