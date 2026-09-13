using Unity.VisualScripting;
using UnityEngine;

public class HandleArmFollower : MonoBehaviour
{
    [Header("Bones")]
    [SerializeField] Transform _shoulder; // LeftUpperArm / RightUpperArm
    [SerializeField] Transform _elbow;    // LeftLowerArm / RightLowerArm
    [SerializeField] Transform _hand;     // LeftHand / RightHand

    [Header("Targets")]
    [SerializeField] Transform _gripTarget;
    [SerializeField] Transform _elbowPole;

    [Range(0f, 1f)]
    [SerializeField] float _weight = 1f;

    float _upperArmLength;
    float _forearmLength;

    void Awake()
    {
        float minReach = Mathf.Abs(_upperArmLength - _forearmLength);
        float maxReach = _upperArmLength + _forearmLength;
        float distance = Vector3.Distance(_shoulder.position, _gripTarget.position);



        if (_shoulder == null || _elbow == null || _hand == null)
        {
            enabled = false;
            return;
        }

        _upperArmLength = Vector3.Distance(_shoulder.position, _elbow.position);
        _forearmLength = Vector3.Distance(_elbow.position, _hand.position);
    }

    void LateUpdate()
    {
        if (_gripTarget == null || _elbowPole == null || _weight <= 0f)
        {
            return;
        }

        Vector3 shoulderPosition = _shoulder.position;
        Vector3 toTarget = _gripTarget.position - shoulderPosition;
        float targetDistance = toTarget.magnitude;

        if (targetDistance < 0.0001f)
        {
            return;
        }

        // 腕の長さを超える位置には届かせず、手首の引き伸ばしを防ぐ。
        float minReach = Mathf.Abs(_upperArmLength - _forearmLength) + 0.001f;
        float maxReach = _upperArmLength + _forearmLength - 0.001f;
        targetDistance = Mathf.Clamp(targetDistance, minReach, maxReach);

        Vector3 targetDirection = toTarget.normalized;
        Vector3 poleDirection = (_elbowPole.position - shoulderPosition).normalized;
        Vector3 planeNormal = Vector3.Cross(targetDirection, poleDirection).normalized;
        if (planeNormal.sqrMagnitude < 0.0001f)
        {
            return;
        }

        Vector3 bendDirection = Vector3.Cross(planeNormal, targetDirection).normalized;

        float elbowForwardDistance =
            (_upperArmLength * _upperArmLength +
             targetDistance * targetDistance -
             _forearmLength * _forearmLength) / (2f * targetDistance);

        float elbowSideDistance = Mathf.Sqrt(
            Mathf.Max(0f, _upperArmLength * _upperArmLength -
                          elbowForwardDistance * elbowForwardDistance));

        Vector3 desiredElbowPosition =
            shoulderPosition +
            targetDirection * elbowForwardDistance +
            bendDirection * elbowSideDistance;

        RotateBoneToTarget(
            _shoulder,
            _elbow.position - _shoulder.position,
            desiredElbowPosition - _shoulder.position);

        // 肩を回した後の肘・手の位置で、前腕をグリップへ合わせる。
        RotateBoneToTarget(
            _elbow,
            _hand.position - _elbow.position,
            _gripTarget.position - _elbow.position);

        _hand.rotation = Quaternion.Slerp(
            _hand.rotation,
            _gripTarget.rotation,
            _weight);
    }

    void RotateBoneToTarget(Transform bone, Vector3 currentDirection, Vector3 targetDirection)
    {
        if (currentDirection.sqrMagnitude < 0.0001f ||
            targetDirection.sqrMagnitude < 0.0001f)
        {
            return;
        }

        Quaternion delta = Quaternion.FromToRotation(currentDirection, targetDirection);
        bone.rotation = Quaternion.Slerp(
            bone.rotation,
            delta * bone.rotation,
            _weight);
    }

}
