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

    GameplayTuning.BikeMovementTuning _tuning;

    public float MaxSpeed => _tuning != null ? _tuning.MaxSpeedKmh : 0f;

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

    [FormerlySerializedAs("handle")]
    [SerializeField, Rename("ハンドル")]
    Transform _handle;
    [SerializeField, Rename("ハンドルの傾き")]
    float _handleLean = 2f;

    [Header("Goal Auto Drive")]
    [FormerlySerializedAs("goalCenterX")]
    [SerializeField, Rename("道の中央のX座標")]
    float _goalCenterX;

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

    Quaternion _handleBaseLocalRotation;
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
    public bool IsGoalReached => _isGoalReached;

    // プレイ中の最高速度を記録する変数と公開用プロパティ
    private float _maxAchievedSpeedKmh = 0f;
    public float MaxAchievedSpeedKmh => _maxAchievedSpeedKmh;

    // ゴール到達後はプレイヤー入力を無視し、同じ横移動制御で中央へ寄せる。
    public void OnGoalReached()
    {
        if (_isGoalReached)
        {
            return;
        }

        _isGoalReached = true;
        _lean?.Disable();
        GetComponent<BikeBoostStack>()?.LockInput();
    }

    void Awake()
    {
        if (_handle != null)
        {
            _handleBaseLocalRotation = _handle.localRotation;
        }

        if (!GameplayTuningProvider.TryGet(out GameplayTuning gameplayTuning))
        {
            enabled = false;
            return;
        }

        _tuning = gameplayTuning.Bike.Movement;
        _rb = GetComponent<Rigidbody>();
        _rb.maxAngularVelocity = 5f;
        _rb.maxLinearVelocity = _tuning.MaxSpeedKmh / 3.6f;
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
        if (_tuning == null)
        {
            enabled = false;
            return;
        }

        if (!_isGoalReached)
        {
            _lean?.Enable();
        }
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
        if (transform.position.z > 99999f)
        {
            Vector3 pos = transform.position;
            pos.z = -99999f;
            transform.position = pos;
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

        // 現在の速度(時速)を計算し、最高速度を上回っていたら更新する
        float currentSpeedKmh = CurrentSpeedMps * 3.6f;
        if (currentSpeedKmh > _maxAchievedSpeedKmh)
        {
            _maxAchievedSpeedKmh = currentSpeedKmh;
        }

        LogDebug($"speed={forwardSpeed * 3.6f:0.0} km/h, lateral={lateralSpeed:0.00} m/s, lateralAccel={_currentLateralAcceleration:0.00} m/s\u00b2");
    }

    void LateUpdate()
    {
        if (_rb == null || Time.deltaTime <= 0f)
        {
            return;
        }

        float forwardSpeed = Mathf.Abs(GetForwardSpeedMps());
        float lateralSpeed = GetLateralSpeedMps();
        float speedLeanFactor = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(_tuning.LeanStartSpeed, _tuning.LeanFullSpeed, forwardSpeed));
        float gravity = Mathf.Max(0.01f, Physics.gravity.magnitude);

        float inputLean = -_visualSteeringInput * _tuning.MaxLeanAngle * speedLeanFactor;
        float accelerationLean = -Mathf.Atan2(_measuredLateralAcceleration, gravity) * Mathf.Rad2Deg * speedLeanFactor;
        accelerationLean = Mathf.Clamp(accelerationLean, -_tuning.MaxLeanAngle, _tuning.MaxLeanAngle);

        // 横速度を止める反力は入力と逆向きになるため、見た目の反対傾斜には使わない。
        bool hasSteeringIntent = Mathf.Abs(_visualSteeringInput) >= _tuning.InputDeadzone;
        bool isAccelerationSupportingIntent = hasSteeringIntent &&
            Mathf.Sign(accelerationLean) == Mathf.Sign(inputLean);
        if (!isAccelerationSupportingIntent)
        {
            accelerationLean = 0f;
        }

        float targetLean = hasSteeringIntent
            ? Mathf.Lerp(accelerationLean, inputLean, _tuning.SteeringLeanBias)
            : 0f;

        float targetYaw = Mathf.Atan2(lateralSpeed, Mathf.Max(1f, forwardSpeed)) * Mathf.Rad2Deg;
        targetYaw = Mathf.Clamp(targetYaw, -_tuning.MaxVisualYaw, _tuning.MaxVisualYaw);

        float targetPitch = Mathf.Clamp(-_measuredForwardAcceleration * 0.1f, -_tuning.MaxAccelerationPitch, _tuning.MaxAccelerationPitch);
        float targetFrontSteer = _visualSteeringInput * _tuning.MaxFrontVisualSteer;

        _currentVisualLean = Mathf.SmoothDampAngle(_currentVisualLean, targetLean, ref _visualLeanVelocity, _tuning.VisualSmoothTime);
        _visualYaw = Mathf.SmoothDampAngle(_visualYaw, targetYaw, ref _visualYawVelocity, _tuning.VisualSmoothTime);
        _visualPitch = Mathf.SmoothDampAngle(_visualPitch, targetPitch, ref _visualPitchVelocity, _tuning.VisualSmoothTime);
        _frontVisualSteer = Mathf.SmoothDampAngle(_frontVisualSteer, targetFrontSteer, ref _frontVisualSteerVelocity, _tuning.VisualSmoothTime);
        if (_handle != null)
        {
            _handle.localRotation =
                _handleBaseLocalRotation *
                Quaternion.Euler(0f, _frontVisualSteer * _handleLean, 0f);
        }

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
        float motorTorque = _tuning.MaxMotorTorque * Mathf.Max(0f, _tuning.MaxSpeedKmh - speedKmh);

        if (!_isInitialBoostComplete && forwardSpeed < _tuning.InitialBoostTargetSpeedKmh / 3.6f && _motorWheel != null && _motorWheel.isGrounded)
        {
            motorTorque = _tuning.MaxMotorTorque * 80f;
            _rb.AddForce(_courseForward * _tuning.InitialBoostAcceleration, ForceMode.Acceleration);
            LogDebug($"initial boost: {speedKmh:0.0} / {_tuning.InitialBoostTargetSpeedKmh:0.0} km/h");
        }
        else if (forwardSpeed >= _tuning.InitialBoostTargetSpeedKmh / 3.6f)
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
            targetLateralSpeed = Mathf.Clamp(positionError * _tuning.GoalAutoSteerPower, -_tuning.MaxLateralSpeed, _tuning.MaxLateralSpeed);
        }
        else
        {
            float steeringInput = _lean != null ? _lean.ReadValue<float>() : 0f;
            if (Mathf.Abs(steeringInput) < _tuning.InputDeadzone)
            {
                steeringInput = 0f;
            }
            targetLateralSpeed = steeringInput * _tuning.MaxLateralSpeed;
        }

        _visualSteeringInput = targetLateralSpeed / _tuning.MaxLateralSpeed;

        float lateralError = targetLateralSpeed - lateralSpeed;
        bool isSameDirection = Mathf.Abs(lateralSpeed) < 0.01f || Mathf.Sign(targetLateralSpeed) == Mathf.Sign(lateralSpeed);
        bool isGainingSpeed = isSameDirection && Mathf.Abs(targetLateralSpeed) > Mathf.Abs(lateralSpeed);
        float accelerationLimit = isGainingSpeed ? _tuning.LateralAcceleration : _tuning.LateralDeceleration;
        float desiredAcceleration = Mathf.Clamp(lateralError / _tuning.LateralResponseTime, -accelerationLimit, accelerationLimit);

        _currentLateralAcceleration = Mathf.MoveTowards(
            _currentLateralAcceleration,
            desiredAcceleration,
            _tuning.LateralJerk * fixedDeltaTime);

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
        _rb.AddTorque(Vector3.up * (headingError * _tuning.HeadingCorrection - yawSpeed * _tuning.HeadingDamping), ForceMode.Acceleration);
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
        _rb.AddTorque(_courseRight * (pitchError * _tuning.AirbornePitchSpring - pitchSpeed * _tuning.AirbornePitchDamping), ForceMode.Acceleration);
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
                -_tuning.MaxVisualSuspensionTravel,
                _tuning.MaxVisualSuspensionTravel);

            state._suspensionOffset = Mathf.SmoothDamp(
                state._suspensionOffset,
                targetSuspensionOffset,
                ref state._suspensionVelocity,
                _tuning.VisualSuspensionSmoothTime);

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
