using UnityEngine;
using UnityEngine.Serialization;

[DefaultExecutionOrder(100)]
[DisallowMultipleComponent]
[RequireComponent(typeof(Animator))]
public sealed class BikeRiderPoseController : MonoBehaviour
{
    // Humanoid Avatarを前提に、車体側アンカーへ手足を固定する。
    [Header("Motion Source")]
    [FormerlySerializedAs("bikeController")]
    [SerializeField] BikeController _bikeController;

    [FormerlySerializedAs("bikeRigidbody")]
    [SerializeField] Rigidbody _bikeRigidbody;

    [Header("Bike Anchors")]
    [FormerlySerializedAs("seat")]
    [SerializeField] Transform _seat;

    [FormerlySerializedAs("leftHandGrip")]
    [SerializeField] Transform _leftHandGrip;

    [FormerlySerializedAs("rightHandGrip")]
    [SerializeField] Transform _rightHandGrip;

    [FormerlySerializedAs("leftFootPeg")]
    [SerializeField] Transform _leftFootPeg;

    [FormerlySerializedAs("rightFootPeg")]
    [SerializeField] Transform _rightFootPeg;

    [FormerlySerializedAs("leftElbowHint")]
    [SerializeField] Transform _leftElbowHint;

    [FormerlySerializedAs("rightElbowHint")]
    [SerializeField] Transform _rightElbowHint;

    [FormerlySerializedAs("leftKneeHint")]
    [SerializeField] Transform _leftKneeHint;

    [FormerlySerializedAs("rightKneeHint")]
    [SerializeField] Transform _rightKneeHint;

    [FormerlySerializedAs("lookTarget")]
    [SerializeField] Transform _lookTarget;

    [Header("IK")]
    [FormerlySerializedAs("ikBlendTime")]
    [SerializeField, Min(0.01f)] float _ikBlendTime = 0.12f;

    [FormerlySerializedAs("handPositionWeight")]
    [SerializeField, Range(0f, 1f)] float _handPositionWeight = 1f;

    [FormerlySerializedAs("handRotationWeight")]
    [SerializeField, Range(0f, 1f)] float _handRotationWeight = 1f;

    [FormerlySerializedAs("footPositionWeight")]
    [SerializeField, Range(0f, 1f)] float _footPositionWeight = 1f;

    [FormerlySerializedAs("footRotationWeight")]
    [SerializeField, Range(0f, 1f)] float _footRotationWeight = 0.75f;

    [Header("Body Response")]
    [FormerlySerializedAs("torsoCounterLean")]
    [SerializeField, Range(0f, 1f)] float _torsoCounterLean = 0.25f;

    [FormerlySerializedAs("maxTorsoLean")]
    [SerializeField, Min(0f)] float _maxTorsoLean = 5f;

    [FormerlySerializedAs("torsoPitchMultiplier")]
    [SerializeField, Range(0f, 4f)] float _torsoPitchMultiplier = 1f;

    [FormerlySerializedAs("maxTorsoPitch")]
    [SerializeField, Min(0f)] float _maxTorsoPitch = 4f;

    [FormerlySerializedAs("headCounterLean")]
    [SerializeField, Range(0f, 1f)] float _headCounterLean = 0.35f;

    [FormerlySerializedAs("maxHeadLean")]
    [SerializeField, Min(0f)] float _maxHeadLean = 6f;

    [Header("Landing")]
    [FormerlySerializedAs("landingCompressionPerMps")]
    [SerializeField, Min(0f)] float _landingCompressionPerMps = 0.008f;

    [FormerlySerializedAs("maxLandingCompression")]
    [SerializeField, Min(0f)] float _maxLandingCompression = 0.035f;

    [FormerlySerializedAs("landingRecoveryTime")]
    [SerializeField, Min(0.01f)] float _landingRecoveryTime = 0.18f;

    Animator _animator;
    Transform _hips;
    Transform _head;
    float _ikWeight;
    float _landingCompression;
    float _landingCompressionVelocity;
    float _lastAirborneVerticalSpeed;
    bool _isPreviouslyAirborne;
    bool _isHumanoidReady;
    bool _hasReportedValidation;

    public Animator Animator => _animator;

    void Awake()
    {
        _animator = GetComponent<Animator>();
        ResolveMotionSource();
        ValidateHumanoid();
    }

    void OnEnable()
    {
        _ikWeight = 0f;
        _landingCompression = 0f;
        _landingCompressionVelocity = 0f;
        _lastAirborneVerticalSpeed = 0f;
        _isPreviouslyAirborne = _bikeController != null && _bikeController.IsAirborne;
    }

    void Start()
    {
        ReportMissingAnchor(_leftHandGrip, "left hand grip");
        ReportMissingAnchor(_rightHandGrip, "right hand grip");
        ReportMissingAnchor(_leftFootPeg, "left foot peg");
        ReportMissingAnchor(_rightFootPeg, "right foot peg");
    }

    void Update()
    {
        if (!_isHumanoidReady)
        {
            return;
        }

        _ikWeight = Mathf.MoveTowards(_ikWeight, 1f, Time.deltaTime / Mathf.Max(0.01f, _ikBlendTime));
        UpdateLandingResponse();
    }

    void LateUpdate()
    {
        if (!_isHumanoidReady || _head == null || _seat == null || _bikeController == null)
        {
            return;
        }

        float headLean = Mathf.Clamp(
            -_bikeController.VisualLeanDegrees * _headCounterLean,
            -_maxHeadLean,
            _maxHeadLean);
        _head.rotation = Quaternion.AngleAxis(headLean, _seat.forward) * _head.rotation;
    }

    void OnAnimatorIK(int layerIndex)
    {
        if (!_isHumanoidReady || _animator == null)
        {
            return;
        }

        // 体幹補正を先に適用し、その後IKで手足の接触点を再固定する。
        ApplyBodyResponse();
        ApplyLimbIK(AvatarIKGoal.LeftHand, AvatarIKHint.LeftElbow, _leftHandGrip, _leftElbowHint, _handPositionWeight, _handRotationWeight);
        ApplyLimbIK(AvatarIKGoal.RightHand, AvatarIKHint.RightElbow, _rightHandGrip, _rightElbowHint, _handPositionWeight, _handRotationWeight);
        ApplyLimbIK(AvatarIKGoal.LeftFoot, AvatarIKHint.LeftKnee, _leftFootPeg, _leftKneeHint, _footPositionWeight, _footRotationWeight);
        ApplyLimbIK(AvatarIKGoal.RightFoot, AvatarIKHint.RightKnee, _rightFootPeg, _rightKneeHint, _footPositionWeight, _footRotationWeight);

        if (_lookTarget != null)
        {
            _animator.SetLookAtWeight(_ikWeight, 0.1f, 0.85f, 0.5f, 0.5f);
            _animator.SetLookAtPosition(_lookTarget.position);
        }
    }

    // Ragdoll生成より先にIKを停止し、物理ボーンとの競合を防ぐ。
    public void PrepareForRagdoll()
    {
        enabled = false;
    }

    void ResolveMotionSource()
    {
        if (_bikeController == null)
        {
            _bikeController = GetComponentInParent<BikeController>();
        }

        if (_bikeRigidbody == null && _bikeController != null)
        {
            _bikeRigidbody = _bikeController.GetComponent<Rigidbody>();
        }
    }

    void ValidateHumanoid()
    {
        _isHumanoidReady = _animator != null && _animator.avatar != null && _animator.avatar.isValid && _animator.avatar.isHuman;
        if (_isHumanoidReady)
        {
            _hips = _animator.GetBoneTransform(HumanBodyBones.Hips);
            _head = _animator.GetBoneTransform(HumanBodyBones.Head);
            _isHumanoidReady = _hips != null &&
                _animator.GetBoneTransform(HumanBodyBones.LeftHand) != null &&
                _animator.GetBoneTransform(HumanBodyBones.RightHand) != null &&
                _animator.GetBoneTransform(HumanBodyBones.LeftFoot) != null &&
                _animator.GetBoneTransform(HumanBodyBones.RightFoot) != null;
        }

        if (!_isHumanoidReady && !_hasReportedValidation)
        {
            _hasReportedValidation = true;
            Debug.LogError("BikeRiderPoseController requires a valid Humanoid Avatar with hips, hands, and feet. Rider posing is disabled; bike gameplay remains active.", this);
            enabled = false;
        }

    }

    void ReportMissingAnchor(Transform anchor, string label)
    {
        if (anchor == null)
        {
            Debug.LogWarning($"BikeRiderPoseController: {label} is not assigned; only that limb IK is disabled.", this);
        }
    }

    void UpdateLandingResponse()
    {
        bool isAirborne = _bikeController != null && _bikeController.IsAirborne;
        float verticalSpeed = _bikeRigidbody != null ? _bikeRigidbody.linearVelocity.y : 0f;

        if (isAirborne)
        {
            _lastAirborneVerticalSpeed = Mathf.Min(_lastAirborneVerticalSpeed, verticalSpeed);
        }
        else if (_isPreviouslyAirborne)
        {
            // 着地直前の落下速度だけを使い、通常走行の上下動は誇張しない。
            float impactSpeed = Mathf.Max(0f, -_lastAirborneVerticalSpeed);
            _landingCompression = Mathf.Min(_maxLandingCompression, impactSpeed * _landingCompressionPerMps);
            _landingCompressionVelocity = 0f;
            _lastAirborneVerticalSpeed = 0f;
        }

        _isPreviouslyAirborne = isAirborne;
        _landingCompression = Mathf.SmoothDamp(
            _landingCompression,
            0f,
            ref _landingCompressionVelocity,
            _landingRecoveryTime);
    }

    void ApplyBodyResponse()
    {
        if (_seat == null || _hips == null)
        {
            return;
        }

        // モデルごとの脚長差はHipsをSeatへ合わせ、手足のIKで吸収する。
        Vector3 desiredHipsPosition = _seat.position - _seat.up * _landingCompression;
        _animator.bodyPosition += desiredHipsPosition - _hips.position;

        if (_bikeController == null)
        {
            return;
        }

        float torsoLean = Mathf.Clamp(
            -_bikeController.VisualLeanDegrees * _torsoCounterLean,
            -_maxTorsoLean,
            _maxTorsoLean);
        float torsoPitch = Mathf.Clamp(
            _bikeController.VisualPitchDegrees * _torsoPitchMultiplier,
            -_maxTorsoPitch,
            _maxTorsoPitch);

        Quaternion leanRotation = Quaternion.AngleAxis(torsoLean, _seat.forward);
        Quaternion pitchRotation = Quaternion.AngleAxis(torsoPitch, _seat.right);
        _animator.bodyRotation = pitchRotation * leanRotation * _animator.bodyRotation;
    }

    void ApplyLimbIK(
        AvatarIKGoal goal,
        AvatarIKHint hint,
        Transform target,
        Transform hintTarget,
        float positionWeight,
        float rotationWeight)
    {
        if (target == null)
        {
            // 欠けたアンカーだけを無効化し、他の手足とバイク制御は継続する。
            _animator.SetIKPositionWeight(goal, 0f);
            _animator.SetIKRotationWeight(goal, 0f);
            _animator.SetIKHintPositionWeight(hint, 0f);
            return;
        }

        _animator.SetIKPositionWeight(goal, _ikWeight * positionWeight);
        _animator.SetIKRotationWeight(goal, _ikWeight * rotationWeight);
        _animator.SetIKPosition(goal, target.position);
        _animator.SetIKRotation(goal, target.rotation);

        float hintWeight = hintTarget != null ? _ikWeight : 0f;
        _animator.SetIKHintPositionWeight(hint, hintWeight);
        if (hintTarget != null)
        {
            _animator.SetIKHintPosition(hint, hintTarget.position);
        }
    }
}
