using UnityEngine;

public class SpeedAura : MonoBehaviour
{
    [SerializeField] private Transform _aura;
    [SerializeField] private Transform _aura_target;

    [SerializeField] private float _aura_minScale = 1.0f;
    [SerializeField] private float _aura_maxScale = 3.0f;
    [SerializeField] private float _aura_maxSpeed = 10.0f;
    [SerializeField] private float _aura_smooth = 8.0f;

    private Vector3 _aura_baseScale;
    private Vector3 _aura_previousPosition;

    void Start()
    {
        _aura_baseScale = _aura.localScale;
        _aura_previousPosition = _aura_target.position;
    }

    void Update()
    {
        Vector3 currentPosition = _aura_target.position;

        float playerSpeed = (currentPosition - _aura_previousPosition).magnitude / Time.deltaTime;
        float speedRate = Mathf.Clamp01(playerSpeed / _aura_maxSpeed);

        float scale = Mathf.Lerp(_aura_minScale, _aura_maxScale, speedRate);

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

        _aura_previousPosition = currentPosition;
    }
}