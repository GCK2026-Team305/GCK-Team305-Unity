using UnityEngine;
using UnityEngine.TextCore.Text;

public class RiderAnimController : MonoBehaviour
{
    Rigidbody _rb;
    private Animator _animator;

    // Use this for initialization
    void Start()
    {
        _rb = GetComponent<Rigidbody>();
        _animator = GetComponent<Animator>();
    }

    // Update is called once per frame
    void Update()
    {
        float turn = Input.GetAxis("Horizontal");

        _animator.SetFloat("Turn", turn);
        Debug.Log(turn);
    }
}
