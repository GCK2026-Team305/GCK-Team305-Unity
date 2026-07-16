using UnityEngine;

public class LoopMoveZStage : MonoBehaviour
{
    [SerializeField]
    private float _moveSpeed = 5.0f;

    [SerializeField]
    private float _moveDistance = 20.0f;
    [SerializeField]
    private Vector3 _returnPosition = Vector3.zero;

    private void Update()
    {
        // Zマイナス方向へ移動
        transform.position += Vector3.back * _moveSpeed * Time.deltaTime;

        // 指定した距離まで進んだら原点へ戻す
        if (transform.position.z <= -_moveDistance)
        {
            transform.position = _returnPosition;
        }
    }
}
