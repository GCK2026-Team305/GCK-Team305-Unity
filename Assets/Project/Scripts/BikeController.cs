using System;
using System.Collections.Generic;
using EditorAttributes;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Serialization;

[RequireComponent(typeof(Rigidbody))]
public class BikeController : MonoBehaviour
{
    // コース方向は常に固定し、左右入力は旋回ではなく横方向の速度制御として扱う。
    [Serializable]
    struct AxleSettings
    {
        [FormerlySerializedAs("wheel")]
        [SerializeField, PropertyDropdown] WheelCollider _wheel;

        [FormerlySerializedAs("visualWheel")]
        [SerializeField] Transform _visualWheel;

        [FormerlySerializedAs("motor")]
        [SerializeField] bool _isMotor;

        [FormerlySerializedAs("frontWheel")]
        [SerializeField] bool _isFrontWheel;

        public WheelCollider Wheel => _wheel;
        public Transform VisualWheel => _visualWheel;
        public bool IsMotor => _isMotor;
        public bool IsFrontWheel => _isFrontWheel;
    }

    sealed class WheelVisualState
    {
        public WheelCollider _collider;
        public Transform _visual;
        public bool _isFrontWheel;
        public Vector3 _restVisualLocalPosition;
        public Quaternion _restVisualRotationOffset;
        public float _restPoseDistance;
        public float _suspensionOffset;
        public float _suspensionVelocity;
        public float _spinAngle;
        public float _spinSpeed;
        public bool _isGroundedLastFrame;
    }

    [Header("Forward Motion")]
    [FormerlySerializedAs("maxSpeed")]
    [SerializeField, Suffix("km/h"), Min(0f), Rename("最高速度")]
    float _maxSpeed = 180f;

    public float MaxSpeed => _maxSpeed;

    [FormerlySerializedAs("maxMotorTorque")]
    [SerializeField, Suffix("N\u00b7m"), Min(0f), Rename("最大モータートルク倍率")]
    float _maxMotorTorque = 300f;

    [FormerlySerializedAs("boostTargetSpeed")]
    [SerializeField, Suffix("km/h"), Min(0f), Rename("初期ブースト目標速度")]
    float _boostTargetSpeed = 100f;

    [FormerlySerializedAs("initialBoostAcceleration")]
    [SerializeField, Suffix("m/s\u00b2"), Min(0f), Rename("初期ブースト加速度")]
    float _initialBoostAcceleration = 20f;

    [Header("Corridor Handling")]
    [FormerlySerializedAs("maxLateralSpeed")]
    [SerializeField, Suffix("m/s"), Min(0.01f), Rename("最大左右移動速度")]
    float _maxLateralSpeed = 10f;

    [FormerlySerializedAs("lateralAcceleration")]
    [SerializeField, Suffix("m/s\u00b2"), Min(0.01f), Rename("左右加速度")]
    float _lateralAcceleration = 18f;

    [FormerlySerializedAs("lateralDeceleration")]
    [SerializeField, Suffix("m/s\u00b2"), Min(0.01f), Rename("左右減速度")]
    float _lateralDeceleration = 24f;

    [FormerlySerializedAs("lateralJerk")]
    [SerializeField, Suffix("m/s\u00b3"), Min(0.01f), Rename("左右加速度変化上限")]
    float _lateralJerk = 80f;

    [FormerlySerializedAs("lateralResponseTime")]
    [SerializeField, Suffix("秒"), Min(0.01f), Rename("左右速度応答時間")]
    float _lateralResponseTime = 0.2f;

    [FormerlySerializedAs("inputDeadzone")]
    [SerializeField, Range(0f, 1f), Rename("入力デッドゾーン")]
    float _inputDeadzone = 0.1f;

    [FormerlySerializedAs("headingCorrection")]
    [SerializeField, Min(0f), Rename("進行方向復元力")]
    float _headingCorrection = 12f;

    [FormerlySerializedAs("headingDamping")]
    [SerializeField, Min(0f), Rename("進行方向減衰")]
    float _headingDamping = 6f;

    [FormerlySerializedAs("airbornePitchSpring")]
    [SerializeField, Min(0f), Rename("空中ピッチ復元力")]
    float _airbornePitchSpring = 10f;

    [FormerlySerializedAs("airbornePitchDamping")]
    [SerializeField, Min(0f), Rename("空中ピッチ減衰")]
    float _airbornePitchDamping = 5f;

    [Header("Visual Response")]
    [FormerlySerializedAs("maxLeanAngle")]
    [SerializeField, Range(0f, 45f), Suffix("deg"), Rename("最大傾き角度")]
    float _maxLeanAngle = 18f;

    [FormerlySerializedAs("steeringLeanBias")]
    [SerializeField, Range(0f, 1f), Rename("入力由来の傾き比率")]
    float _steeringLeanBias = 0.75f;

    [FormerlySerializedAs("visualSmoothTime")]
    [SerializeField, Suffix("秒"), Min(0.01f), Rename("見た目の応答時間")]
    float _visualSmoothTime = 0.16f;

    [FormerlySerializedAs("maxVisualYaw")]
    [SerializeField, Range(0f, 15f), Suffix("deg"), Rename("最大見た目ヨー角")]
    float _maxVisualYaw = 3f;

    [FormerlySerializedAs("maxAccelerationPitch")]
    [SerializeField, Range(0f, 10f), Suffix("deg"), Rename("最大加速ピッチ角")]
    float _maxAccelerationPitch = 2f;

    [FormerlySerializedAs("maxFrontVisualSteer")]
    [SerializeField, Range(0f, 15f), Suffix("deg"), Rename("前輪見た目ステア角")]
    float _maxFrontVisualSteer = 4f;

    [FormerlySerializedAs("maxVisualSuspensionTravel")]
    [SerializeField, Suffix("m"), Range(0f, 0.05f), Rename("見た目のサスペンション最大移動量")]
    float _maxVisualSuspensionTravel = 0.01f;

    [FormerlySerializedAs("visualSuspensionSmoothTime")]
    [SerializeField, Suffix("秒"), Min(0.01f), Rename("見た目のサスペンション応答時間")]
    float _visualSuspensionSmoothTime = 0.06f;

    [FormerlySerializedAs("leanStartSpeed")]
    [SerializeField, Suffix("m/s"), Min(0f), Rename("リーン開始速度")]
    float _leanStartSpeed = 2f;

    [FormerlySerializedAs("leanFullSpeed")]
    [SerializeField, Suffix("m/s"), Min(0.01f), Rename("リーン最大速度")]
    float _leanFullSpeed = 22f;

    [Header("Bindings")]
    [FormerlySerializedAs("bikeTransform")]
    [SerializeField, Rename("バイクメッシュ Transform")]
    Transform _bikeTransform;

    [FormerlySerializedAs("lean")]
    [SerializeField, Rename("リーン")]
    InputAction _lean;

    [FormerlySerializedAs("axles")]
    [SerializeField, Rename("車軸")]
    List<AxleSettings> _axles = new List<AxleSettings>();

    [Header("Goal Auto Drive")]
    [FormerlySerializedAs("goalCenterX")]
    [SerializeField, Rename("道の中央のX座標")]
    float _goalCenterX;

    [FormerlySerializedAs("autoSteerPower")]
    [SerializeField, Min(0f), Rename("中央へ寄る強さ")]
    float _autoSteerPower = 0.5f;

    [Header("Runtime Debug")]
    [FormerlySerializedAs("rb")]
    [SerializeField, ReadOnly] Rigidbody _rb;

    [FormerlySerializedAs("initBoosted")]
    [SerializeField, ReadOnly] bool _isInitialBoostComplete;

    [FormerlySerializedAs("motorWheel")]
    [SerializeField, ReadOnly] WheelCollider _motorWheel;

    [FormerlySerializedAs("frontWheel")]
    [SerializeField, ReadOnly] WheelCollider _frontWheel;

    [FormerlySerializedAs("viewLogger")]
    [SerializeField, ReadOnly] ViewLogger _viewLogger;

    [FormerlySerializedAs("currentLateralAcceleration")]
    [SerializeField, ReadOnly] float _currentLateralAcceleration;

    [FormerlySerializedAs("currentVisualLean")]
    [SerializeField, ReadOnly] float _currentVisualLean;

    readonly List<WheelVisualState> _wheelVisuals = new List<WheelVisualState>();

    Quaternion _visualBaseLocalRotation;
    Vector3 _courseForward;
    Vector3 _courseRight;
    float _previousForwardSpeed;
    float _previousLateralSpeed;
    float _measuredForwardAcceleration;
    float _measuredLateralAcceleration;
    float _visualSteeringInput;
    float _visualLeanVelocity;
    float _visualYaw;
    float _visualYawVelocity;
    float _visualPitch;
    float _visualPitchVelocity;
    float _frontVisualSteer;
    float _frontVisualSteerVelocity;
    bool _isGoalReached;

    public float CurrentSpeedMps => _rb != null ? _rb.linearVelocity.magnitude : 0f;
    public float VisualLeanDegrees => _currentVisualLean;
    public float VisualPitchDegrees => _visualPitch;
    public bool IsAirborne => HasConfiguredWheel() && !HasGroundedWheel();

    // ゴール到達後はプレイヤー入力を無視し、同じ横移動制御で中央へ寄せる。
    public void OnGoalReached()
    {
        _isGoalReached = true;
    }

    void Awake()
    {
        _rb = GetComponent<Rigidbody>();
        _rb.maxAngularVelocity = 5f;
        _rb.maxLinearVelocity = _maxSpeed / 3.6f;
        _rb.interpolation = RigidbodyInterpolation.Interpolate;
        _rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;

        // 物理ルートの進行方向は初期姿勢から固定し、見た目のYawとは分離する。
        _courseForward = Vector3.ProjectOnPlane(transform.forward, Vector3.up).normalized;
        if (_courseForward.sqrMagnitude < 0.001f)
        {
            _courseForward = Vector3.forward;
        }
        _courseRight = Vector3.Cross(Vector3.up, _courseForward).normalized;

        if (_bikeTransform != null)
        {
            _visualBaseLocalRotation = _bikeTransform.localRotation;
        }
        else
        {
            Debug.LogWarning("BikeController: bike visual root is not assigned; handling will work without chassis animation.", this);
        }

        GameObject gameManager = GameObject.Find("GameManager");
        if (gameManager != null)
        {
            _viewLogger = gameManager.GetComponent<ViewLogger>();
        }

        InitializeAxles();

        _previousForwardSpeed = GetForwardSpeedMps();
        _previousLateralSpeed = GetLateralSpeedMps();
    }

    void OnEnable()
    {
        _lean?.Enable();
    }

    void OnDisable()
    {
        _lean?.Disable();
        _currentLateralAcceleration = 0f;
        SetWheelTorque(0f);
    }

    public void FixedUpdate()
    {
        if (_rb == null)
        {
            return;
        }

        if (transform.position.y < -100f)
        {
            ResetAfterFall();
        }

        float fixedDeltaTime = Mathf.Max(Time.fixedDeltaTime, 0.0001f);
        float forwardSpeed = GetForwardSpeedMps();
        float lateralSpeed = GetLateralSpeedMps();

        _measuredForwardAcceleration = (forwardSpeed - _previousForwardSpeed) / fixedDeltaTime;
        _measuredLateralAcceleration = (lateralSpeed - _previousLateralSpeed) / fixedDeltaTime;
        _previousForwardSpeed = forwardSpeed;
        _previousLateralSpeed = lateralSpeed;

        // 後退・停止操作は追加せず、常に前進するゲーム契約を維持する。
        PreventReverseMotion(forwardSpeed);
        ApplyForwardDrive(Mathf.Max(0f, forwardSpeed));
        ApplyLateralHandling(lateralSpeed, fixedDeltaTime);
        ApplyHeadingStability();
        ApplyAirbornePitchStability();

        LogDebug($"speed={forwardSpeed * 3.6f:0.0} km/h, lateral={lateralSpeed:0.00} m/s, lateralAccel={_currentLateralAcceleration:0.00} m/s\u00b2");
    }

    void LateUpdate()
    {
        if (_rb == null)
        {
            return;
        }

        float forwardSpeed = Mathf.Abs(GetForwardSpeedMps());
        float lateralSpeed = GetLateralSpeedMps();
        float speedLeanFactor = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(_leanStartSpeed, Mathf.Max(_leanStartSpeed + 0.01f, _leanFullSpeed), forwardSpeed));
        float gravity = Mathf.Max(0.01f, Physics.gravity.magnitude);

        float inputLean = -_visualSteeringInput * _maxLeanAngle * speedLeanFactor;
        float accelerationLean = -Mathf.Atan2(_measuredLateralAcceleration, gravity) * Mathf.Rad2Deg * speedLeanFactor;
        accelerationLean = Mathf.Clamp(accelerationLean, -_maxLeanAngle, _maxLeanAngle);

        // 横速度を止める反力は入力と逆向きになるため、見た目の反対傾斜には使わない。
        bool hasSteeringIntent = Mathf.Abs(_visualSteeringInput) >= _inputDeadzone;
        bool isAccelerationSupportingIntent = hasSteeringIntent &&
            Mathf.Sign(accelerationLean) == Mathf.Sign(inputLean);
        if (!isAccelerationSupportingIntent)
        {
            accelerationLean = 0f;
        }

        float targetLean = hasSteeringIntent
            ? Mathf.Lerp(accelerationLean, inputLean, _steeringLeanBias)
            : 0f;

        float targetYaw = Mathf.Atan2(lateralSpeed, Mathf.Max(1f, forwardSpeed)) * Mathf.Rad2Deg;
        targetYaw = Mathf.Clamp(targetYaw, -_maxVisualYaw, _maxVisualYaw);

        float targetPitch = Mathf.Clamp(-_measuredForwardAcceleration * 0.1f, -_maxAccelerationPitch, _maxAccelerationPitch);
        float targetFrontSteer = _visualSteeringInput * _maxFrontVisualSteer;

        _currentVisualLean = Mathf.SmoothDampAngle(_currentVisualLean, targetLean, ref _visualLeanVelocity, _visualSmoothTime);
        _visualYaw = Mathf.SmoothDampAngle(_visualYaw, targetYaw, ref _visualYawVelocity, _visualSmoothTime);
        _visualPitch = Mathf.SmoothDampAngle(_visualPitch, targetPitch, ref _visualPitchVelocity, _visualSmoothTime);
        _frontVisualSteer = Mathf.SmoothDampAngle(_frontVisualSteer, targetFrontSteer, ref _frontVisualSteerVelocity, _visualSmoothTime);

        Quaternion visualReaction = Quaternion.Euler(_visualPitch, _visualYaw, _currentVisualLean);
        if (_bikeTransform != null)
        {
            _bikeTransform.localRotation = _visualBaseLocalRotation * visualReaction;
        }

        SyncWheelVisuals(visualReaction);
    }

    void InitializeAxles()
    {
        _wheelVisuals.Clear();
        _motorWheel = null;
        _frontWheel = null;

        for (int i = 0; i < _axles.Count; i++)
        {
            AxleSettings axle = _axles[i];
            if (axle.Wheel == null)
            {
                Debug.LogError($"BikeController: axle {i} has no WheelCollider assigned.", this);
                continue;
            }

            axle.Wheel.steerAngle = 0f;
            axle.Wheel.brakeTorque = 0f;

            if (axle.IsMotor && _motorWheel == null)
            {
                _motorWheel = axle.Wheel;
            }
            if (axle.IsFrontWheel && _frontWheel == null)
            {
                _frontWheel = axle.Wheel;
            }

            if (axle.VisualWheel == null)
            {
                Debug.LogWarning($"BikeController: visual wheel is missing for '{axle.Wheel.name}'; physics remains active without wheel animation.", this);
                continue;
            }

            axle.Wheel.GetWorldPose(out Vector3 posePosition, out _);
            float initialSpinSpeed = GetForwardSpeedMps() / GetWheelWorldRadius(axle.Wheel) * Mathf.Rad2Deg;
            _wheelVisuals.Add(new WheelVisualState
            {
                _collider = axle.Wheel,
                _visual = axle.VisualWheel,
                _isFrontWheel = axle.IsFrontWheel,
                _restVisualLocalPosition = axle.Wheel.transform.InverseTransformPoint(axle.VisualWheel.position),
                _restVisualRotationOffset = Quaternion.Inverse(axle.Wheel.transform.rotation) * axle.VisualWheel.rotation,
                _restPoseDistance = Vector3.Dot(posePosition - axle.Wheel.transform.position, axle.Wheel.transform.up),
                _spinSpeed = initialSpinSpeed,
                _isGroundedLastFrame = axle.Wheel.isGrounded
            });
        }

        if (_motorWheel == null)
        {
            Debug.LogError("BikeController: no motor axle is assigned; the bike cannot accelerate.", this);
        }
        if (_frontWheel == null)
        {
            Debug.LogWarning("BikeController: no front axle is assigned; airborne pitch correction is limited.", this);
        }
    }

    void ApplyForwardDrive(float forwardSpeed)
    {
        // 速度上限は既存のkm/h設定を維持し、WheelColliderには負トルクを与えない。
        float speedKmh = forwardSpeed * 3.6f;
        float motorTorque = _maxMotorTorque * Mathf.Max(0f, _maxSpeed - speedKmh);

        if (!_isInitialBoostComplete && forwardSpeed < _boostTargetSpeed / 3.6f && _motorWheel != null && _motorWheel.isGrounded)
        {
            motorTorque = _maxMotorTorque * 80f;
            _rb.AddForce(_courseForward * _initialBoostAcceleration, ForceMode.Acceleration);
            LogDebug($"initial boost: {speedKmh:0.0} / {_boostTargetSpeed:0.0} km/h");
        }
        else if (forwardSpeed >= _boostTargetSpeed / 3.6f)
        {
            _isInitialBoostComplete = true;
        }

        SetWheelTorque(motorTorque);
    }

    void ApplyLateralHandling(float lateralSpeed, float fixedDeltaTime)
    {
        // 入力値ではなく目標横速度を制御することで、離した時も自然に中央速度へ戻す。
        float targetLateralSpeed;
        if (_isGoalReached)
        {
            float positionError = _goalCenterX - _rb.position.x;
            targetLateralSpeed = Mathf.Clamp(positionError * _autoSteerPower, -_maxLateralSpeed, _maxLateralSpeed);
        }
        else
        {
            float steeringInput = _lean != null ? _lean.ReadValue<float>() : 0f;
            if (Mathf.Abs(steeringInput) < _inputDeadzone)
            {
                steeringInput = 0f;
            }
            targetLateralSpeed = steeringInput * _maxLateralSpeed;
        }

        _visualSteeringInput = _maxLateralSpeed > 0.001f ? targetLateralSpeed / _maxLateralSpeed : 0f;

        float lateralError = targetLateralSpeed - lateralSpeed;
        bool isSameDirection = Mathf.Abs(lateralSpeed) < 0.01f || Mathf.Sign(targetLateralSpeed) == Mathf.Sign(lateralSpeed);
        bool isGainingSpeed = isSameDirection && Mathf.Abs(targetLateralSpeed) > Mathf.Abs(lateralSpeed);
        float accelerationLimit = isGainingSpeed ? _lateralAcceleration : _lateralDeceleration;
        float desiredAcceleration = Mathf.Clamp(lateralError / Mathf.Max(0.01f, _lateralResponseTime), -accelerationLimit, accelerationLimit);

        _currentLateralAcceleration = Mathf.MoveTowards(
            _currentLateralAcceleration,
            desiredAcceleration,
            _lateralJerk * fixedDeltaTime);

        _rb.AddForce(_courseRight * _currentLateralAcceleration, ForceMode.Acceleration);
    }

    void ApplyHeadingStability()
    {
        Vector3 flatForward = Vector3.ProjectOnPlane(transform.forward, Vector3.up).normalized;
        if (flatForward.sqrMagnitude < 0.001f)
        {
            return;
        }

        float headingError = Vector3.SignedAngle(flatForward, _courseForward, Vector3.up) * Mathf.Deg2Rad;
        float yawSpeed = Vector3.Dot(_rb.angularVelocity, Vector3.up);
        _rb.AddTorque(Vector3.up * (headingError * _headingCorrection - yawSpeed * _headingDamping), ForceMode.Acceleration);
    }

    void ApplyAirbornePitchStability()
    {
        // 前後輪が両方離れた時だけ姿勢を戻し、接地中のWheelCollider挙動には干渉しない。
        if (_motorWheel == null || _frontWheel == null || _motorWheel.isGrounded || _frontWheel.isGrounded)
        {
            return;
        }

        Vector3 pitchForward = Vector3.ProjectOnPlane(transform.forward, _courseRight).normalized;
        if (pitchForward.sqrMagnitude < 0.001f)
        {
            return;
        }

        float pitchError = Vector3.SignedAngle(pitchForward, _courseForward, _courseRight) * Mathf.Deg2Rad;
        float pitchSpeed = Vector3.Dot(_rb.angularVelocity, _courseRight);
        _rb.AddTorque(_courseRight * (pitchError * _airbornePitchSpring - pitchSpeed * _airbornePitchDamping), ForceMode.Acceleration);
    }

    void SetWheelTorque(float motorTorque)
    {
        for (int i = 0; i < _axles.Count; i++)
        {
            WheelCollider wheel = _axles[i].Wheel;
            if (wheel == null)
            {
                continue;
            }

            wheel.steerAngle = 0f;
            wheel.brakeTorque = 0f;
            wheel.motorTorque = _axles[i].IsMotor ? Mathf.Max(0f, motorTorque) : 0f;
        }
    }

    void SyncWheelVisuals(Quaternion visualReaction)
    {
        // ホイール中心・サスペンション・回転を分離し、回転で中心座標が振れないようにする。
        Quaternion reactionWorld = transform.rotation * visualReaction * Quaternion.Inverse(transform.rotation);
        float forwardSpeed = GetForwardSpeedMps();
        float deltaTime = Time.deltaTime;

        for (int i = 0; i < _wheelVisuals.Count; i++)
        {
            WheelVisualState state = _wheelVisuals[i];
            if (state._collider == null || state._visual == null)
            {
                continue;
            }

            state._collider.GetWorldPose(out Vector3 posePosition, out _);
            float poseDistance = Vector3.Dot(posePosition - state._collider.transform.position, state._collider.transform.up);
            float targetSuspensionOffset = Mathf.Clamp(
                poseDistance - state._restPoseDistance,
                -_maxVisualSuspensionTravel,
                _maxVisualSuspensionTravel);

            state._suspensionOffset = Mathf.SmoothDamp(
                state._suspensionOffset,
                targetSuspensionOffset,
                ref state._suspensionVelocity,
                _visualSuspensionSmoothTime);

            Vector3 stableCenter = state._collider.transform.TransformPoint(state._restVisualLocalPosition);
            state._visual.position = stableCenter + state._collider.transform.up * state._suspensionOffset;

            // 接地中は移動距離、空中では最後の角速度を使って回転を継続する。
            if (state._collider.isGrounded)
            {
                state._spinSpeed = forwardSpeed / GetWheelWorldRadius(state._collider) * Mathf.Rad2Deg;
            }
            else if (state._isGroundedLastFrame)
            {
                float colliderSpinSpeed = Mathf.Abs(state._collider.rpm * 6f);
                if (colliderSpinSpeed > 0.01f)
                {
                    state._spinSpeed = Mathf.Sign(Mathf.Approximately(forwardSpeed, 0f) ? 1f : forwardSpeed) * colliderSpinSpeed;
                }
            }
            state._isGroundedLastFrame = state._collider.isGrounded;
            state._spinAngle = Mathf.Repeat(state._spinAngle + state._spinSpeed * deltaTime, 360f);

            Quaternion baseRotation = state._collider.transform.rotation * state._restVisualRotationOffset;
            Quaternion spinRotation = Quaternion.AngleAxis(state._spinAngle, state._collider.transform.right);
            Quaternion reactedRotation = reactionWorld * spinRotation * baseRotation;
            if (state._isFrontWheel)
            {
                Vector3 steerAxis = reactionWorld * state._collider.transform.up;
                reactedRotation = Quaternion.AngleAxis(_frontVisualSteer, steerAxis) * reactedRotation;
            }
            state._visual.rotation = reactedRotation;
        }
    }

    void PreventReverseMotion(float forwardSpeed)
    {
        if (forwardSpeed >= 0f)
        {
            return;
        }

        _rb.linearVelocity -= _courseForward * forwardSpeed;
        _previousForwardSpeed = 0f;
    }

    void ResetAfterFall()
    {
        _rb.position = new Vector3(0f, 5f, 0f);
        _rb.linearVelocity = Vector3.zero;
        _rb.angularVelocity = Vector3.zero;
        _isInitialBoostComplete = false;
        _currentLateralAcceleration = 0f;
        _measuredForwardAcceleration = 0f;
        _measuredLateralAcceleration = 0f;
        _previousForwardSpeed = 0f;
        _previousLateralSpeed = 0f;
    }

    float GetForwardSpeedMps()
    {
        return Vector3.Dot(_rb.linearVelocity, _courseForward);
    }

    float GetLateralSpeedMps()
    {
        return Vector3.Dot(_rb.linearVelocity, _courseRight);
    }

    bool HasConfiguredWheel()
    {
        for (int i = 0; i < _axles.Count; i++)
        {
            if (_axles[i].Wheel != null)
            {
                return true;
            }
        }

        return false;
    }

    bool HasGroundedWheel()
    {
        for (int i = 0; i < _axles.Count; i++)
        {
            WheelCollider wheel = _axles[i].Wheel;
            if (wheel != null && wheel.enabled && wheel.isGrounded)
            {
                return true;
            }
        }

        return false;
    }

    static float GetWheelWorldRadius(WheelCollider wheel)
    {
        Vector3 scale = wheel.transform.lossyScale;
        float radialScale = Mathf.Max(Mathf.Abs(scale.y), Mathf.Abs(scale.z));
        return Mathf.Max(0.01f, wheel.radius * radialScale);
    }

    void LogDebug(string message)
    {
        _viewLogger?.Log(message, 0f);
    }
}
