using System;
using System.Collections;
using System.Collections.Generic;
using EditorAttributes;
using Unity.Mathematics;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.InputSystem;
using Void = EditorAttributes.Void;

public class BikeController : MonoBehaviour
{
    [Serializable]
    struct AxleInfo
    {
        [SerializeField, PropertyDropdown] public WheelCollider wheel;
        public bool motor;
    }
    [Line(lineThickness: 1f)]
    [Space(10)]

    // ====== TABS ====== //
    [TabGroup(nameof(コンフィグ), nameof(コンポーネント割り当て), nameof(入力設定), nameof(車軸割り当て), nameof(DEBUG))]
    [SerializeField] private Void ___groupHolder;

    [VerticalGroup(nameof(maxLeanAngle), nameof(_leanAnimSec), nameof(maxSpeed), nameof(maxMotorTorque), nameof(maxBrakeTorque), nameof(boostTargetSpeed), nameof(leanAngleAddition), nameof(reverseTorqueMultiplier), nameof(hardBrakeMultiplier), nameof(reverseSpeedThreshold), nameof(maneuverabilitySpeedThureshold), nameof(inputDeadzone))]
    [SerializeField, HideInInspector, Rename("コンフィグ")] private Void コンフィグ;

    [VerticalGroup(nameof(_bikeTransform), nameof(_leanTimerObj))]
    [SerializeField, HideInInspector] private Void コンポーネント割り当て;

    [VerticalGroup(nameof(lean), nameof(hardBrake))]
    [SerializeField, HideInInspector, Rename("入力設定")] private Void 入力設定;

    [VerticalGroup(nameof(axles))]
    [SerializeField, HideInInspector, Rename("車軸割り当て")] private Void 車軸割り当て;

    [VerticalGroup(nameof(___debugMessageHolder), nameof(rb), nameof(initBoosted), nameof(mWheel), nameof(vl), nameof(_isSteering), nameof(_steeringTimer), nameof(_centeringFromAngle))]
    [SerializeField, HideInInspector, Rename("DEBUG")] private Void DEBUG;


    //===== Variables =====//
    //----- Configurations -----//
    [HideProperty, SerializeField, Suffix("deg"), Wrap(0f, 360f), Rename("最大傾き角度")] float maxLeanAngle = 20f;
    [HideProperty, SerializeField, Suffix("秒"), Wrap(0f, 2f), Rename("傾きアニメーション時間")] float _leanAnimSec = .4f;
    [HideProperty, SerializeField, Suffix("km/h"), Clamp(0f, 25565f), Rename("最高速度")] float maxSpeed = 180f;
    public float MaxSpeed { get { return maxSpeed; } }
    [HideProperty, SerializeField, Suffix("rpm"), Rename("最大モータートルク")] float maxMotorTorque = 300f;
    [HideProperty, SerializeField, Suffix("N·m"), Rename("最大ブレーキトルク")] float maxBrakeTorque = 600f;
    [HideProperty, SerializeField, Suffix("km/h"), Clamp(0f, 25565f), Rename("ブースト目標速度")] float boostTargetSpeed = 100f;
    [Space(5)]
    [HideProperty, SerializeField, Wrap(0f, 360f), Suffix("deg/Frame"), Rename("傾き角度最大増分")] float leanAngleAddition = 5f;
    [Space(5)]
    [HideProperty, SerializeField, Clamp(0f, 100f), Rename("逆走トルク倍率")] float reverseTorqueMultiplier = .7f;
    [HideProperty, SerializeField, Rename("ハードブレーキ倍率")] float hardBrakeMultiplier = 6000f;
    [HideProperty, SerializeField, Clamp(0f, 1f), Rename("左右移動減速倍率")] float _steeringSlowdownMultiplier = 0.9f;
    [Space(5)]
    [HideProperty, SerializeField, Suffix("km/h"), Clamp(0f, 25565f), Rename("逆走速度しきい値")] float reverseSpeedThreshold = 1.5f;
    [HideProperty, SerializeField, Suffix("km/h"), Clamp(0f, 25565f), Rename("操縦性速度しきい値")] float maneuverabilitySpeedThureshold = 5f;
    [Space(5)]
    [HideProperty, SerializeField, Clamp(0f, 1f), Rename("入力デッドゾーン")] float inputDeadzone = .1f;
    //----- ComponentBindings -----//
    [HideProperty, SerializeField, Rename("バイクメッシュ Transform")] Transform _bikeTransform;
    [HideProperty, SerializeField, Rename("アニメーションタイマー管理用 GameObject")] GameObject _leanTimerObj;
    //----- InputActions -----//
    [HideProperty, SerializeField, Rename("リーン")] InputAction lean;
    [HideProperty, SerializeField, Rename("ハードブレーキ")] InputAction hardBrake;
    //----- AxleBindings -----//
    [HideProperty, SerializeField, Rename("車軸")] List<AxleInfo> axles;
    //----- DEBUGS -----//
    [SerializeField, HideProperty, HelpBox("デバッグ用に変数の割り当て状態と値を確認するエリアです.", MessageMode.Log)] Void ___debugMessageHolder;
    [HideProperty, SerializeField, ReadOnly] Rigidbody rb;
    [HideProperty, SerializeField, ReadOnly] bool initBoosted = false;
    [HideProperty, SerializeField, ReadOnly] WheelCollider mWheel;
    [HideProperty, SerializeField, ReadOnly] ViewLogger vl;
    [HideProperty, SerializeField, ReadOnly] bool _isSteering = false;
    [HideProperty, SerializeField, ReadOnly] Timer _steeringTimer;
    [HideProperty, SerializeField, ReadOnly] float _centeringFromAngle;

    public float CurrentSpeedMps => rb != null ? rb.linearVelocity.magnitude : 0f;

    // ゴールしたかどうかを判定するフラグ
    private bool _isGoalReached = false;

    // ゴール後の自動走行用の設定
    [Header("ゴール後の自動走行")]
    [SerializeField, Rename("道の中央のX座標")] private float _goalCenterX = 0f;
    [SerializeField, Rename("中央へ寄るハンドルの強さ")] private float _autoSteerPower = 0.5f;

    // ゴール時に外部（GoalController）から呼ばれる関数
    public void OnGoalReached()
    {
        _isGoalReached = true;
    }


    void Awake()
    {
        // throttle.Enable();
        lean.Enable();
        hardBrake.Enable();
        rb = GetComponent<Rigidbody>();
        rb.maxAngularVelocity = 1f;
        rb.maxLinearVelocity = maxSpeed / 3.6f;
        rb.interpolation = RigidbodyInterpolation.Interpolate;
        rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        mWheel = axles.Find(a => a.motor).wheel;
        vl = GameObject.Find("GameManager").GetComponent<ViewLogger>();
    }

    void OnDestroy()
    {
        // throttle.Disable();
        lean.Disable();
        hardBrake.Disable();
    }
    public void FixedUpdate()
    {

        if (transform.position.y < -100)
        {
            transform.position = new Vector3(0f, 5f, 0f);
            GetComponent<Rigidbody>().linearVelocity = Vector3.zero;
            GetComponent<Rigidbody>().angularVelocity = Vector3.zero;
            initBoosted = false;
        }
        float throttleInput = 1f;
        vl.Log($"ブレーキ状態: {hardBrake.IsPressed()}, アクセル: {throttleInput}", 0f);
        if (Mathf.Abs(throttleInput) < inputDeadzone)
        {
            throttleInput = 0f;
        }

        float steeringInput = lean.ReadValue<float>();
        if (Mathf.Abs(steeringInput) < inputDeadzone)
        {
            steeringInput = 0f;
        }

        // 変更：ゴール後は自動で中央へハンドルを切る
        if (_isGoalReached)
        {
            // ハンドル操作によるブレを防ぐため、完全に真っ直ぐ（0）に固定
            steeringInput = 0f;
            // 現在の位置から、目標の中央座標に向かって少しずつ横滑りさせる（磁石のような効果）
            // Lerp を使うことで、最初は速く、中央に近づくにつれてゆっくりと滑らかに吸い付く
            Vector3 targetPos = rb.position;

            // 2.0f の数値を大きくすると速く引き寄せられ、小さくするとゆっくりになる
            targetPos.x = Mathf.Lerp(rb.position.x, _goalCenterX, Time.fixedDeltaTime * 2.0f);

            // 物理演算（Rigidbody）を壊さない安全な移動方法で適用する
            rb.MovePosition(targetPos);
        }

        float motor = 0f;
        float brake = 0f;
        float speed = rb.linearVelocity.magnitude;

        if (throttleInput > 0f)
        {
            motor = (maxMotorTorque * (maxSpeed - speed)) * throttleInput;
            vl.Log($"motor: {motor}", 0);
        }
        else if (throttleInput < 0f)
        {
            if (speed < reverseSpeedThreshold)
            {
                motor = maxMotorTorque * throttleInput * reverseTorqueMultiplier;
            }
            else
            {
                brake = maxBrakeTorque * -throttleInput;
            }
        }
        if (hardBrake.IsPressed() && !_isGoalReached) // ゴールしている時はハードブレーキも無効化する
        {
            brake = maxBrakeTorque * hardBrakeMultiplier;
            motor = maxMotorTorque * -hardBrakeMultiplier;
            if (rb.linearVelocity.z > 0f)
            {
                rb.AddRelativeForce(new Vector3(0f, 0f, -1f) * hardBrakeMultiplier, ForceMode.Acceleration);
            }
            else
            {
                rb.AddRelativeForce(new Vector3(0f, 0f, 1f) * hardBrakeMultiplier, ForceMode.Acceleration);

            }
            if (rb.linearVelocity.magnitude < 3)
            {
                rb.linearVelocity = Vector3.zero;
                rb.angularVelocity = Vector3.zero;
            }
        }
        if (speed < boostTargetSpeed / 3.6f)
        {
            if (!initBoosted)
            {
                if (mWheel.isGrounded)
                {
                    motor = maxMotorTorque * 80f;
                    brake = 0f;
                    rb.AddRelativeForce(Vector3.forward * 20f, ForceMode.Acceleration);
                    vl.Log($"init Boost: {speed * 3.6f} / {boostTargetSpeed}", 0);
                }

            }

        }
        else
        {
            initBoosted = true;
        }

        float maneuverability = Mathf.Min(rb.linearVelocity.magnitude, maneuverabilitySpeedThureshold) / maneuverabilitySpeedThureshold;

        float rot = transform.rotation.eulerAngles.z;
        if (rot > 180f) rot -= 360f;
        float target = -steeringInput * maxLeanAngle;
        float angleDiff = target - rot;
        float leaning = angleDiff * leanAngleAddition;
        vl.Log($"leanInput: {steeringInput}", 0);
        float torqueY = steeringInput * maxLeanAngle * maneuverability;
        vl.Log($"TorqueY: {torqueY}, rot: {rot}, leaning: {leaning}, target: {target}, gap: {angleDiff}", 0);

        rb.AddRelativeForce(Vector3.right * torqueY, ForceMode.Acceleration);

        int inputDir = steeringInput > 0 ? 1 : (steeringInput < 0 ? -1 : 0);
        bool isInputting = inputDir != 0;

        if (isInputting != _isSteering)
        {
            _isSteering = isInputting;
            _centeringFromAngle = _bikeTransform.eulerAngles.z;
            if (_centeringFromAngle > 180) _centeringFromAngle -= 360;

            if (_steeringTimer != null)
                Destroy(_steeringTimer);

            float duration = Mathf.Abs(_centeringFromAngle) / maxLeanAngle * _leanAnimSec;
            if (isInputting) duration += _leanAnimSec;

            _steeringTimer = _leanTimerObj.AddComponent<Timer>().Initialize(duration);
            _steeringTimer.StartTimer();
        }

        if (!isInputting)
        {
            Vector3 vel = rb.linearVelocity;
            vel.x *= _steeringSlowdownMultiplier;
            rb.linearVelocity = vel;
        }

        float prg = (_steeringTimer == null) ? 1f : _steeringTimer.Progress;
        float targetAngle = -steeringInput * maxLeanAngle;
        // _bikeTransform.localEulerAngles = Vector3.forward * Mathf.Lerp(_centeringFromAngle, targetAngle, prg);
        _bikeTransform.eulerAngles = new Vector3(_bikeTransform.eulerAngles.x, _bikeTransform.eulerAngles.y, Mathf.Lerp(_centeringFromAngle, targetAngle, prg));
        vl.Log($"Bike EulerAngles = {{Local: {_bikeTransform.localEulerAngles}, Global: {_bikeTransform.eulerAngles} }}", 0);



        foreach (AxleInfo axle in axles)
        {
            if (axle.wheel == null)
                continue;
            if (axle.motor)
            {
                axle.wheel.motorTorque = motor;
                axle.wheel.brakeTorque = brake;
            }
            else
            {
                axle.wheel.motorTorque = 0;
                axle.wheel.brakeTorque = 0;
            }
        }
        WheelCollider RWheel = axles.Find(a => a.wheel.gameObject.name == "RColl").wheel;
        if (!RWheel.isGrounded)
        {
            rb.AddRelativeTorque(Vector3.left * 5f, ForceMode.Acceleration);
        }
        WheelCollider FWheel = axles.Find(a => a.wheel.gameObject.name == "FColl").wheel;
        if (!FWheel.isGrounded)
        {
            rb.AddRelativeTorque(Vector3.right * 5f, ForceMode.Acceleration);
        }
        vl.Log($"Wheel Grounding: F={FWheel.isGrounded}, R={RWheel.isGrounded}", 0);
        vl.Log($"steerAngle: {FWheel.steerAngle}, lV.x: {rb.linearVelocity.x}", 0);
    }
}