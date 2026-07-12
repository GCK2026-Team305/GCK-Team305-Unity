using UnityEngine;
using static Unity.VisualScripting.Member;

// 先行ヒット用クラス
// スピードが速すぎてヒットストップの前に通り抜けているように見えるため用意
public class PreHit : MonoBehaviour
{
    [SerializeField] float _hitStopSeconds = 0.1f;  // ヒットストップ時間
    [SerializeField] float _preHitDist = 10.0f;     // 当たるまでの距離
    bool _hasTriggered = false; // 一度当たったら判定を切る
    BikeController _bike;
    void Awake()
    {
        _bike = GameObject.FindAnyObjectByType<BikeController>();
    }

    void Update()
    {
        if (_bike == null)
            return;
        // 当たり判定ではなく距離で当たったかどうか判定
        float dist = (_bike.transform.position - transform.position).magnitude;
        if (_preHitDist > dist)
        {
            TryPreHit();
        }
    }

    // 当たったときの処理
    void TryPreHit()
    {
        if (_hasTriggered)
            return;
        Rigidbody bikerb = _bike.GetComponent<Rigidbody>();
        if (bikerb == null)
            return;
        Debug.Log("ヒットストップ");
        _hasTriggered = true;
        // スピードに応じてヒットストップの時間を変更
        float rate = bikerb.linearVelocity.magnitude / bikerb.maxLinearVelocity;
        if (rate > 1.0f)
            rate = 1.0f;
        HitStopController.Instance.Play(_hitStopSeconds * rate);
    }
}
