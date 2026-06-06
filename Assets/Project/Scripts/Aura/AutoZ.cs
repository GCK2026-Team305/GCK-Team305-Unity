using UnityEngine;

public class AutoZ : MonoBehaviour
{
    [SerializeField] private float _aura_prot_speed = 0.1f;
    [SerializeField] private float _aura_prot_speedpuls = 0.5f;

    private void Update()
    {
        _aura_prot_speed += _aura_prot_speedpuls;
        transform.position += transform.forward * _aura_prot_speed * Time.deltaTime;
    }
}
