using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Serialization;

[CreateAssetMenu(fileName = "gameplay_tuning", menuName = "Team305/Gameplay Tuning")]
public sealed class GameplayTuning : ScriptableObject
{
    public const string RESOURCE_PATH = "Data/gameplay_tuning";

    [SerializeField] BikeTuning _bike = new BikeTuning();
    [SerializeField] PlayerTuning _player = new PlayerTuning();
    [SerializeField] GoalSlowMotionSettings _goalSlowMotion = new GoalSlowMotionSettings();
    [SerializeField] EnemyTuning _enemy = new EnemyTuning();
    [SerializeField] EnemyAttackTuning _enemyAttacks = new EnemyAttackTuning();
    [SerializeField] ObstacleTuning _obstacles = new ObstacleTuning();
    [SerializeField] HudTuning _hud = new HudTuning();
    [SerializeField] GameplaySoundTuning _sound = new GameplaySoundTuning();

    public BikeTuning Bike => _bike;
    public PlayerTuning Player => _player;
    public GoalSlowMotionSettings GoalSlowMotion => _goalSlowMotion;
    public EnemyTuning Enemy => _enemy;
    public EnemyAttackTuning EnemyAttacks => _enemyAttacks;
    public ObstacleTuning Obstacles => _obstacles;
    public HudTuning Hud => _hud;
    public GameplaySoundTuning Sound => _sound;

    public IReadOnlyList<string> GetValidationErrors()
    {
        List<string> errors = new List<string>();
        if (_bike == null) errors.Add("Bike section is missing."); else _bike.Validate(errors);
        if (_player == null) errors.Add("Player section is missing."); else _player.Validate(errors);
        if (_goalSlowMotion == null) errors.Add("Goal Slow Motion section is missing."); else _goalSlowMotion.Validate(errors);
        if (_enemy == null) errors.Add("Enemy section is missing."); else _enemy.Validate(errors);
        if (_enemyAttacks == null) errors.Add("Enemy Attacks section is missing."); else _enemyAttacks.Validate(errors);
        if (_obstacles == null) errors.Add("Obstacles section is missing."); else _obstacles.Validate(errors);
        if (_hud == null) errors.Add("HUD section is missing."); else _hud.Validate(errors);
        if (_sound == null) errors.Add("Sound section is missing."); else _sound.Validate(errors);
        return errors;
    }

    void OnValidate()
    {
        _bike ??= new BikeTuning();
        _player ??= new PlayerTuning();
        _goalSlowMotion ??= new GoalSlowMotionSettings();
        _enemy ??= new EnemyTuning();
        _enemyAttacks ??= new EnemyAttackTuning();
        _obstacles ??= new ObstacleTuning();
        _hud ??= new HudTuning();
        _sound ??= new GameplaySoundTuning();

        _bike.Normalize();
        _player.Normalize();
        _goalSlowMotion.Normalize();
        _enemy.Normalize();
        _enemyAttacks.Normalize();
        _obstacles.Normalize();
        _hud.Normalize();
        _sound.Normalize();
    }

    static void RequirePositive(List<string> errors, string path, float value)
    {
        if (value <= 0f) errors.Add($"{path} must be greater than zero.");
    }

    static void RequireNonNegative(List<string> errors, string path, float value)
    {
        if (value < 0f) errors.Add($"{path} must not be negative.");
    }

    [Serializable]
    public sealed class GoalSlowMotionSettings
    {
        [SerializeField, InspectorName("有効"), Tooltip("ゴール確定時のスローモーションを有効化する。")]
        bool _isEnabled = true;
        [SerializeField, Range(0.05f, 1f), InspectorName("Time Scale"), Tooltip("クリア演出中の最小Time.timeScale。")]
        float _timeScale = 0.25f;
        [SerializeField, Min(0f), InspectorName("継続時間 (実秒)"), Tooltip("スローモーション全体の実時間。")]
        float _durationSeconds = 0.9f;
        [SerializeField, InspectorName("強度カーブ"), Tooltip("0～1の正規化時間に対するスローモーション強度。0は通常速度、1は指定Time Scale。")]
        AnimationCurve _intensityCurve = CreateDefaultIntensityCurve();

        public bool IsEnabled => _isEnabled;
        public float TimeScale => _timeScale;
        public float DurationSeconds => _durationSeconds;
        public AnimationCurve IntensityCurve => _intensityCurve;

        internal void Normalize()
        {
            _timeScale = Mathf.Clamp(_timeScale, 0.05f, 1f);
            _durationSeconds = Mathf.Max(0f, _durationSeconds);
            _intensityCurve ??= CreateDefaultIntensityCurve();
        }

        internal void Validate(List<string> errors)
        {
            if (_timeScale < 0.05f || _timeScale > 1f)
            {
                errors.Add("Goal Slow Motion/TimeScale must be between 0.05 and 1.");
            }

            RequirePositive(errors, "Goal Slow Motion/DurationSeconds", _durationSeconds);
            if (_intensityCurve == null || _intensityCurve.length < 2)
            {
                errors.Add("Goal Slow Motion/IntensityCurve requires at least two keys.");
                return;
            }

            Keyframe firstKey = _intensityCurve.keys[0];
            Keyframe lastKey = _intensityCurve.keys[_intensityCurve.length - 1];
            if (firstKey.time > 0f || lastKey.time < 1f)
            {
                errors.Add("Goal Slow Motion/IntensityCurve must cover normalized time 0 to 1.");
            }
        }

        static AnimationCurve CreateDefaultIntensityCurve()
        {
            return new AnimationCurve(
                new Keyframe(0f, 0f),
                new Keyframe(0.12f, 1f),
                new Keyframe(0.7f, 1f),
                new Keyframe(1f, 0f));
        }
    }

    [Serializable]
    public sealed class BikeTuning
    {
        [SerializeField] BikeMovementTuning _movement = new BikeMovementTuning();
        [SerializeField] BikeBoostTuning _boost = new BikeBoostTuning();
        [SerializeField] BikeRiderTuning _rider = new BikeRiderTuning();
        [SerializeField] BikeDustTuning _dust = new BikeDustTuning();
        [SerializeField] BikeExhaustSettings _exhaust = new BikeExhaustSettings();

        public BikeMovementTuning Movement => _movement;
        public BikeBoostTuning Boost => _boost;
        public BikeRiderTuning Rider => _rider;
        public BikeDustTuning Dust => _dust;
        public BikeExhaustSettings Exhaust => _exhaust;

        internal void Normalize()
        {
            _movement ??= new BikeMovementTuning();
            _boost ??= new BikeBoostTuning();
            _rider ??= new BikeRiderTuning();
            _dust ??= new BikeDustTuning();
            _exhaust ??= new BikeExhaustSettings();
            _movement.Normalize();
            _boost.Normalize();
            _rider.Normalize();
            _dust.Normalize();
            _exhaust.Normalize();
        }

        internal void Validate(List<string> errors)
        {
            if (_movement == null) errors.Add("Bike/Movement is missing."); else _movement.Validate(errors);
            if (_boost == null) errors.Add("Bike/Boost is missing."); else _boost.Validate(errors);
            if (_rider == null) errors.Add("Bike/Rider is missing."); else _rider.Validate(errors);
            if (_dust == null) errors.Add("Bike/Dust is missing."); else _dust.Validate(errors);
            if (_exhaust == null) errors.Add("Bike/Exhaust is missing."); else _exhaust.Validate(errors);
        }
    }

    [Serializable]
    public sealed class BikeMovementTuning
    {
        [Header("前進")]
        [SerializeField, Min(0f), InspectorName("最高速度 (km/h)"), Tooltip("バイクの最高速度。")]
        float _maxSpeedKmh = 645f;
        [SerializeField, Min(0f), InspectorName("最大モータートルク倍率"), Tooltip("速度差に掛けるモータートルク係数。")]
        float _maxMotorTorque = 1f;
        [SerializeField, Min(0f), InspectorName("初期ブースト目標速度 (km/h)"), Tooltip("ゲーム開始時の自動加速が完了する速度。")]
        float _initialBoostTargetSpeedKmh = 80f;
        [SerializeField, Min(0f), InspectorName("初期ブースト加速度 (m/s²)"), Tooltip("初期ブースト中に加える加速度。")]
        float _initialBoostAcceleration = 20f;

        [Header("左右移動")]
        [SerializeField, Min(0.01f), InspectorName("最大左右移動速度 (m/s)"), Tooltip("A/D入力で目標にする横速度。")]
        float _maxLateralSpeed = 10f;
        [SerializeField, Min(0.01f), InspectorName("左右加速度 (m/s²)"), Tooltip("横方向へ加速する上限。")]
        float _lateralAcceleration = 18f;
        [SerializeField, Min(0.01f), InspectorName("左右減速度 (m/s²)"), Tooltip("横方向の速度を戻す上限。")]
        float _lateralDeceleration = 24f;
        [SerializeField, Min(0.01f), InspectorName("左右ジャーク (m/s³)"), Tooltip("横加速度の変化上限。")]
        float _lateralJerk = 80f;
        [SerializeField, Min(0.01f), InspectorName("左右応答時間 (秒)"), Tooltip("目標横速度へ追従する時間。")]
        float _lateralResponseTime = 0.2f;
        [SerializeField, Range(0f, 1f), InspectorName("入力デッドゾーン"), Tooltip("無視する入力の大きさ。")]
        float _inputDeadzone = 0.1f;
        [SerializeField, Min(0f), InspectorName("進行方向復元力"), Tooltip("コース前方へ向きを戻す力。")]
        float _headingCorrection = 12f;
        [SerializeField, Min(0f), InspectorName("進行方向減衰"), Tooltip("Yaw回転を減衰する力。")]
        float _headingDamping = 6f;
        [SerializeField, Min(0f), InspectorName("空中ピッチ復元力"), Tooltip("空中で姿勢を戻す力。")]
        float _airbornePitchSpring = 10f;
        [SerializeField, Min(0f), InspectorName("空中ピッチ減衰"), Tooltip("空中のピッチ回転を減衰する力。")]
        float _airbornePitchDamping = 5f;

        [Header("見た目")]
        [SerializeField, Range(0f, 45f), InspectorName("最大傾き角度 (deg)"), Tooltip("左右移動時の最大リーン角。")]
        float _maxLeanAngle = 18f;
        [SerializeField, Range(0f, 1f), InspectorName("入力由来の傾き比率"), Tooltip("入力と実加速度のリーン配分。")]
        float _steeringLeanBias = 0.75f;
        [SerializeField, Min(0.01f), InspectorName("見た目応答時間 (秒)"), Tooltip("車体の見た目が追従する時間。")]
        float _visualSmoothTime = 0.16f;
        [SerializeField, Range(0f, 15f), InspectorName("最大見た目Yaw角 (deg)"), Tooltip("物理旋回ではない見た目だけのYaw角。")]
        float _maxVisualYaw = 3f;
        [SerializeField, Range(0f, 10f), InspectorName("最大加速ピッチ角 (deg)"), Tooltip("加減速時の見た目ピッチ角。")]
        float _maxAccelerationPitch = 2f;
        [SerializeField, Range(0f, 15f), InspectorName("前輪見た目ステア角 (deg)"), Tooltip("前輪の見た目だけのステア角。")]
        float _maxFrontVisualSteer = 4f;
        [SerializeField, Range(0f, 0.05f), InspectorName("見た目サスペンション移動量 (m)"), Tooltip("車輪表示の最大上下移動。")]
        float _maxVisualSuspensionTravel = 0.01f;
        [SerializeField, Min(0.01f), InspectorName("サスペンション応答時間 (秒)"), Tooltip("車輪表示の上下追従時間。")]
        float _visualSuspensionSmoothTime = 0.06f;
        [SerializeField, Min(0f), InspectorName("リーン開始速度 (m/s)"), Tooltip("リーンを開始する前進速度。")]
        float _leanStartSpeed = 2f;
        [SerializeField, Min(0.01f), InspectorName("リーン最大速度 (m/s)"), Tooltip("最大リーン係数になる前進速度。")]
        float _leanFullSpeed = 22f;
        [SerializeField, Min(0f), InspectorName("ゴール中央寄せ強度"), Tooltip("ゴール後に道路中央へ寄せる強さ。")]
        float _goalAutoSteerPower = 0.5f;

        public float MaxSpeedKmh => _maxSpeedKmh;
        public float MaxMotorTorque => _maxMotorTorque;
        public float InitialBoostTargetSpeedKmh => _initialBoostTargetSpeedKmh;
        public float InitialBoostAcceleration => _initialBoostAcceleration;
        public float MaxLateralSpeed => _maxLateralSpeed;
        public float LateralAcceleration => _lateralAcceleration;
        public float LateralDeceleration => _lateralDeceleration;
        public float LateralJerk => _lateralJerk;
        public float LateralResponseTime => _lateralResponseTime;
        public float InputDeadzone => _inputDeadzone;
        public float HeadingCorrection => _headingCorrection;
        public float HeadingDamping => _headingDamping;
        public float AirbornePitchSpring => _airbornePitchSpring;
        public float AirbornePitchDamping => _airbornePitchDamping;
        public float MaxLeanAngle => _maxLeanAngle;
        public float SteeringLeanBias => _steeringLeanBias;
        public float VisualSmoothTime => _visualSmoothTime;
        public float MaxVisualYaw => _maxVisualYaw;
        public float MaxAccelerationPitch => _maxAccelerationPitch;
        public float MaxFrontVisualSteer => _maxFrontVisualSteer;
        public float MaxVisualSuspensionTravel => _maxVisualSuspensionTravel;
        public float VisualSuspensionSmoothTime => _visualSuspensionSmoothTime;
        public float LeanStartSpeed => _leanStartSpeed;
        public float LeanFullSpeed => _leanFullSpeed;
        public float GoalAutoSteerPower => _goalAutoSteerPower;

        internal void Normalize()
        {
            _maxSpeedKmh = Mathf.Max(0f, _maxSpeedKmh);
            _maxMotorTorque = Mathf.Max(0f, _maxMotorTorque);
            _initialBoostTargetSpeedKmh = Mathf.Clamp(_initialBoostTargetSpeedKmh, 0f, _maxSpeedKmh);
            _initialBoostAcceleration = Mathf.Max(0f, _initialBoostAcceleration);
            _maxLateralSpeed = Mathf.Max(0.01f, _maxLateralSpeed);
            _lateralAcceleration = Mathf.Max(0.01f, _lateralAcceleration);
            _lateralDeceleration = Mathf.Max(0.01f, _lateralDeceleration);
            _lateralJerk = Mathf.Max(0.01f, _lateralJerk);
            _lateralResponseTime = Mathf.Max(0.01f, _lateralResponseTime);
            _inputDeadzone = Mathf.Clamp01(_inputDeadzone);
            _visualSmoothTime = Mathf.Max(0.01f, _visualSmoothTime);
            _visualSuspensionSmoothTime = Mathf.Max(0.01f, _visualSuspensionSmoothTime);
            _leanStartSpeed = Mathf.Max(0f, _leanStartSpeed);
            _leanFullSpeed = Mathf.Max(_leanStartSpeed + 0.01f, _leanFullSpeed);
            _goalAutoSteerPower = Mathf.Max(0f, _goalAutoSteerPower);
        }

        internal void Validate(List<string> errors)
        {
            RequirePositive(errors, "Bike/Movement/MaxLateralSpeed", _maxLateralSpeed);
            RequirePositive(errors, "Bike/Movement/LateralResponseTime", _lateralResponseTime);
            if (_initialBoostTargetSpeedKmh > _maxSpeedKmh) errors.Add("Bike/Movement initial boost target exceeds max speed.");
            if (_leanFullSpeed <= _leanStartSpeed) errors.Add("Bike/Movement LeanFullSpeed must exceed LeanStartSpeed.");
        }
    }

    [Serializable]
    public sealed class BikeBoostTuning
    {
        [SerializeField, Min(1), InspectorName("最大スタック数"), Tooltip("保持できるブースト回数。")]
        int _maxStack = 3;
        [SerializeField, Min(0), InspectorName("開始スタック数"), Tooltip("ゲーム開始時のブースト回数。")]
        int _initialStack = 3;
        [SerializeField, Min(0f), InspectorName("ブースト加速度 (m/s²)"), Tooltip("ブースト中に加える加速度。")]
        float _power = 8f;
        [SerializeField, Min(0.01f), InspectorName("回復時間 (秒)"), Tooltip("1スタック回復する間隔。")]
        float _recoveryTime = 3f;
        [SerializeField, Min(0.01f), InspectorName("ブースト時間 (秒)"), Tooltip("加速が続く時間。")]
        float _duration = 0.7f;
        [SerializeField, Min(0f), InspectorName("無敵時間 (秒)"), Tooltip("ブースト開始後の無敵時間。")]
        float _invincibleDuration = 0.7f;

        public int MaxStack => _maxStack;
        public int InitialStack => _initialStack;
        public float Power => _power;
        public float RecoveryTime => _recoveryTime;
        public float Duration => _duration;
        public float InvincibleDuration => _invincibleDuration;

        internal void Normalize()
        {
            _maxStack = Mathf.Max(1, _maxStack);
            _initialStack = Mathf.Clamp(_initialStack, 0, _maxStack);
            _power = Mathf.Max(0f, _power);
            _recoveryTime = Mathf.Max(0.01f, _recoveryTime);
            _duration = Mathf.Max(0.01f, _duration);
            _invincibleDuration = Mathf.Max(0f, _invincibleDuration);
        }

        internal void Validate(List<string> errors)
        {
            if (_maxStack < 1) errors.Add("Bike/Boost/MaxStack must be at least one.");
            if (_initialStack < 0 || _initialStack > _maxStack) errors.Add("Bike/Boost/InitialStack is outside the stack range.");
            RequirePositive(errors, "Bike/Boost/RecoveryTime", _recoveryTime);
            RequirePositive(errors, "Bike/Boost/Duration", _duration);
        }
    }

    [Serializable]
    public sealed class BikeRiderTuning
    {
        [Header("IK")]
        [SerializeField, Min(0.01f), InspectorName("IKブレンド時間 (秒)"), Tooltip("ライダーIKを有効化する時間。")]
        float _ikBlendTime = 0.12f;
        [SerializeField, Range(0f, 1f), InspectorName("手位置ウェイト"), Tooltip("手IK位置の強さ。")]
        float _handPositionWeight = 1f;
        [SerializeField, Range(0f, 1f), InspectorName("手回転ウェイト"), Tooltip("手IK回転の強さ。")]
        float _handRotationWeight = 1f;
        [SerializeField, Range(0f, 1f), InspectorName("足位置ウェイト"), Tooltip("足IK位置の強さ。")]
        float _footPositionWeight = 1f;
        [SerializeField, Range(0f, 1f), InspectorName("足回転ウェイト"), Tooltip("足IK回転の強さ。")]
        float _footRotationWeight = 0.75f;

        [Header("姿勢")]
        [SerializeField, Range(0f, 1f), InspectorName("胴体カウンターリーン"), Tooltip("車体リーンに対する胴体補正。")]
        float _torsoCounterLean = 0.25f;
        [SerializeField, Min(0f), InspectorName("胴体最大リーン (deg)"), Tooltip("胴体補正の上限角度。")]
        float _maxTorsoLean = 5f;
        [SerializeField, Range(0f, 4f), InspectorName("胴体ピッチ倍率"), Tooltip("車体ピッチを胴体へ反映する倍率。")]
        float _torsoPitchMultiplier = 1f;
        [SerializeField, Min(0f), InspectorName("胴体最大ピッチ (deg)"), Tooltip("胴体ピッチの上限角度。")]
        float _maxTorsoPitch = 4f;
        [SerializeField, Range(0f, 1f), InspectorName("頭カウンターリーン"), Tooltip("車体リーンに対する頭の補正。")]
        float _headCounterLean = 0.35f;
        [SerializeField, Min(0f), InspectorName("頭最大リーン (deg)"), Tooltip("頭補正の上限角度。")]
        float _maxHeadLean = 6f;

        [Header("着地")]
        [SerializeField, Min(0f), InspectorName("着地圧縮量 / m/s"), Tooltip("着地速度から座面を沈める倍率。")]
        float _landingCompressionPerMps = 0.008f;
        [SerializeField, Min(0f), InspectorName("最大着地圧縮 (m)"), Tooltip("着地時の最大沈み込み。")]
        float _maxLandingCompression = 0.035f;
        [SerializeField, Min(0.01f), InspectorName("着地回復時間 (秒)"), Tooltip("沈み込みから戻る時間。")]
        float _landingRecoveryTime = 0.18f;

        public float IkBlendTime => _ikBlendTime;
        public float HandPositionWeight => _handPositionWeight;
        public float HandRotationWeight => _handRotationWeight;
        public float FootPositionWeight => _footPositionWeight;
        public float FootRotationWeight => _footRotationWeight;
        public float TorsoCounterLean => _torsoCounterLean;
        public float MaxTorsoLean => _maxTorsoLean;
        public float TorsoPitchMultiplier => _torsoPitchMultiplier;
        public float MaxTorsoPitch => _maxTorsoPitch;
        public float HeadCounterLean => _headCounterLean;
        public float MaxHeadLean => _maxHeadLean;
        public float LandingCompressionPerMps => _landingCompressionPerMps;
        public float MaxLandingCompression => _maxLandingCompression;
        public float LandingRecoveryTime => _landingRecoveryTime;

        internal void Normalize()
        {
            _ikBlendTime = Mathf.Max(0.01f, _ikBlendTime);
            _landingRecoveryTime = Mathf.Max(0.01f, _landingRecoveryTime);
        }

        internal void Validate(List<string> errors)
        {
            RequirePositive(errors, "Bike/Rider/IkBlendTime", _ikBlendTime);
            RequirePositive(errors, "Bike/Rider/LandingRecoveryTime", _landingRecoveryTime);
        }
    }

    [Serializable]
    public sealed class BikeDustTuning
    {
        [Header("速度")]
        [SerializeField, Min(0f), InspectorName("発生開始速度 (m/s)"), Tooltip("パーティクル発生を開始する速度。")]
        float _startSpeedMps = 1.5f;
        [SerializeField, Min(0.01f), InspectorName("最大強度速度 (m/s)"), Tooltip("最大発生強度になる速度。")]
        float _fullIntensitySpeedMps = 35f;
        [SerializeField, Min(0f), InspectorName("最小発生倍率"), Tooltip("低速時の発生量倍率。")]
        float _minimumEmissionMultiplier = 0.85f;
        [SerializeField, Min(0f), InspectorName("最大发生倍率"), Tooltip("高速時の発生量倍率。")]
        float _maximumEmissionMultiplier = 1.8f;

        [Header("見やすさ")]
        [SerializeField, Min(0.01f), InspectorName("エフェクトスケール"), Tooltip("生成するエフェクト全体の倍率。")]
        float _effectScale = 2f;
        [SerializeField, Min(0.01f), InspectorName("粒子サイズ倍率"), Tooltip("元prefabの粒子サイズ倍率。")]
        float _particleSizeMultiplier = 2f;
        [SerializeField, Min(0.01f), InspectorName("粒子寿命倍率"), Tooltip("元prefabの粒子寿命倍率。")]
        float _particleLifetimeMultiplier = 1.35f;

        [Header("自然なばらつき")]
        [SerializeField, InspectorName("低速密度範囲"), Tooltip("低速時の不規則な発生密度範囲。")]
        Vector2 _slowDensityMultiplierRange = new Vector2(0.65f, 1.35f);
        [SerializeField, Min(0f), InspectorName("低速密度周波数 (/m)"), Tooltip("低速時の密度変化周波数。")]
        float _slowDensityFrequencyPerMeter = 0.12f;
        [SerializeField, InspectorName("高速密度範囲"), Tooltip("高速時の不規則な発生密度範囲。")]
        Vector2 _fastDensityMultiplierRange = new Vector2(0.85f, 1.15f);
        [SerializeField, Min(0f), InspectorName("高速密度周波数 (/m)"), Tooltip("高速時の密度変化周波数。")]
        float _fastDensityFrequencyPerMeter = 0.45f;
        [SerializeField, Range(0f, 1f), InspectorName("最大スリップ加算"), Tooltip("スリップによる最大発生量加算。")]
        float _maximumSlipBoost = 0.25f;
        [SerializeField, Min(0f), InspectorName("スリップ感度"), Tooltip("横滑りを発生量へ反映する感度。")]
        float _slipSensitivity = 2f;

        [Header("配置")]
        [SerializeField, Min(0f), InspectorName("接地オフセット (m)"), Tooltip("接地点から上へずらす距離。")]
        float _contactOffset = 0.025f;
        [SerializeField, Min(0f), InspectorName("横揺らぎ (m)"), Tooltip("左右配置の揺らぎ。")]
        float _lateralJitter = 0.035f;
        [SerializeField, Min(0f), InspectorName("前後揺らぎ (m)"), Tooltip("前後配置の揺らぎ。")]
        float _longitudinalJitter = 0.025f;
        [SerializeField, Min(0f), InspectorName("配置ノイズ周波数 (/m)"), Tooltip("配置揺らぎの変化周波数。")]
        float _placementNoiseFrequencyPerMeter = 0.35f;
        [SerializeField, InspectorName("上方向ウェイト範囲"), Tooltip("放出方向の上向き成分範囲。")]
        Vector2 _upwardDirectionWeightRange = new Vector2(0.58f, 0.72f);
        [SerializeField, Min(0f), InspectorName("方向ノイズ周波数 (/m)"), Tooltip("放出方向の変化周波数。")]
        float _directionNoiseFrequencyPerMeter = 0.18f;

        public float StartSpeedMps => _startSpeedMps;
        public float FullIntensitySpeedMps => _fullIntensitySpeedMps;
        public float MinimumEmissionMultiplier => _minimumEmissionMultiplier;
        public float MaximumEmissionMultiplier => _maximumEmissionMultiplier;
        public float EffectScale => _effectScale;
        public float ParticleSizeMultiplier => _particleSizeMultiplier;
        public float ParticleLifetimeMultiplier => _particleLifetimeMultiplier;
        public Vector2 SlowDensityMultiplierRange => _slowDensityMultiplierRange;
        public float SlowDensityFrequencyPerMeter => _slowDensityFrequencyPerMeter;
        public Vector2 FastDensityMultiplierRange => _fastDensityMultiplierRange;
        public float FastDensityFrequencyPerMeter => _fastDensityFrequencyPerMeter;
        public float MaximumSlipBoost => _maximumSlipBoost;
        public float SlipSensitivity => _slipSensitivity;
        public float ContactOffset => _contactOffset;
        public float LateralJitter => _lateralJitter;
        public float LongitudinalJitter => _longitudinalJitter;
        public float PlacementNoiseFrequencyPerMeter => _placementNoiseFrequencyPerMeter;
        public Vector2 UpwardDirectionWeightRange => _upwardDirectionWeightRange;
        public float DirectionNoiseFrequencyPerMeter => _directionNoiseFrequencyPerMeter;

        internal void Normalize()
        {
            _startSpeedMps = Mathf.Max(0f, _startSpeedMps);
            _fullIntensitySpeedMps = Mathf.Max(_startSpeedMps + 0.01f, _fullIntensitySpeedMps);
            _minimumEmissionMultiplier = Mathf.Max(0f, _minimumEmissionMultiplier);
            _maximumEmissionMultiplier = Mathf.Max(_minimumEmissionMultiplier, _maximumEmissionMultiplier);
            _effectScale = Mathf.Max(0.01f, _effectScale);
            _particleSizeMultiplier = Mathf.Max(0.01f, _particleSizeMultiplier);
            _particleLifetimeMultiplier = Mathf.Max(0.01f, _particleLifetimeMultiplier);
        }

        internal void Validate(List<string> errors)
        {
            if (_fullIntensitySpeedMps <= _startSpeedMps) errors.Add("Bike/Dust FullIntensitySpeed must exceed StartSpeed.");
            if (_maximumEmissionMultiplier < _minimumEmissionMultiplier) errors.Add("Bike/Dust emission multiplier range is reversed.");
            RequirePositive(errors, "Bike/Dust/EffectScale", _effectScale);
        }
    }

    [Serializable]
    public sealed class BikeExhaustSettings
    {
        [Header("速度")]
        [SerializeField, Min(0f), InspectorName("発生開始速度 (m/s)"), Tooltip("マフラー火炎を表示し始める速度。")]
        float _startSpeedMps = 1.5f;
        [SerializeField, Min(0.01f), InspectorName("最大強度速度 (m/s)"), Tooltip("通常走行時の最大発生強度になる速度。")]
        float _fullIntensitySpeedMps = 35f;
        [SerializeField, Min(0f), InspectorName("最小発生倍率"), Tooltip("低速走行時の発生量倍率。")]
        float _minimumEmissionMultiplier = 0.65f;
        [SerializeField, Min(0f), InspectorName("最大发生倍率"), Tooltip("高速走行時の発生量倍率。")]
        float _maximumEmissionMultiplier = 1f;

        [Header("無敵ブースト")]
        [SerializeField, Min(0.01f), InspectorName("発生量倍率"), Tooltip("無敵中に通常走行の発生量へ掛ける倍率。")]
        float _invincibleEmissionMultiplier = 2f;
        [SerializeField, Min(0.01f), InspectorName("火炎の太さ倍率"), Tooltip("無敵中に火炎の横幅と高さへ掛ける倍率。")]
        float _invincibleThicknessMultiplier = 1.2f;
        [SerializeField, Min(0.01f), InspectorName("火炎の長さ倍率"), Tooltip("無敵中に火炎の進行方向の長さへ掛ける倍率。")]
        float _invincibleLengthMultiplier = 1.4f;
        [SerializeField, Min(0.01f), InspectorName("粒子速度倍率"), Tooltip("無敵中に元の粒子速度へ掛ける倍率。")]
        float _invincibleSpeedMultiplier = 1.25f;
        [SerializeField, Min(0.01f), InspectorName("再生速度倍率"), Tooltip("無敵中に元のシミュレーション速度へ掛ける倍率。")]
        float _invincibleSimulationSpeedMultiplier = 1.15f;

        public float StartSpeedMps => _startSpeedMps;
        public float FullIntensitySpeedMps => _fullIntensitySpeedMps;
        public float MinimumEmissionMultiplier => _minimumEmissionMultiplier;
        public float MaximumEmissionMultiplier => _maximumEmissionMultiplier;
        public float InvincibleEmissionMultiplier => _invincibleEmissionMultiplier;
        public float InvincibleThicknessMultiplier => _invincibleThicknessMultiplier;
        public float InvincibleLengthMultiplier => _invincibleLengthMultiplier;
        public float InvincibleSpeedMultiplier => _invincibleSpeedMultiplier;
        public float InvincibleSimulationSpeedMultiplier => _invincibleSimulationSpeedMultiplier;

        internal void Normalize()
        {
            _startSpeedMps = Mathf.Max(0f, _startSpeedMps);
            _fullIntensitySpeedMps = Mathf.Max(_startSpeedMps + 0.01f, _fullIntensitySpeedMps);
            _minimumEmissionMultiplier = Mathf.Max(0f, _minimumEmissionMultiplier);
            _maximumEmissionMultiplier = Mathf.Max(_minimumEmissionMultiplier, _maximumEmissionMultiplier);
            _invincibleEmissionMultiplier = Mathf.Max(0.01f, _invincibleEmissionMultiplier);
            _invincibleThicknessMultiplier = Mathf.Max(0.01f, _invincibleThicknessMultiplier);
            _invincibleLengthMultiplier = Mathf.Max(0.01f, _invincibleLengthMultiplier);
            _invincibleSpeedMultiplier = Mathf.Max(0.01f, _invincibleSpeedMultiplier);
            _invincibleSimulationSpeedMultiplier = Mathf.Max(0.01f, _invincibleSimulationSpeedMultiplier);
        }

        internal void Validate(List<string> errors)
        {
            if (_fullIntensitySpeedMps <= _startSpeedMps) errors.Add("Bike/Exhaust FullIntensitySpeed must exceed StartSpeed.");
            if (_maximumEmissionMultiplier < _minimumEmissionMultiplier) errors.Add("Bike/Exhaust emission multiplier range is reversed.");
            RequirePositive(errors, "Bike/Exhaust/InvincibleEmissionMultiplier", _invincibleEmissionMultiplier);
            RequirePositive(errors, "Bike/Exhaust/InvincibleThicknessMultiplier", _invincibleThicknessMultiplier);
            RequirePositive(errors, "Bike/Exhaust/InvincibleLengthMultiplier", _invincibleLengthMultiplier);
            RequirePositive(errors, "Bike/Exhaust/InvincibleSpeedMultiplier", _invincibleSpeedMultiplier);
            RequirePositive(errors, "Bike/Exhaust/InvincibleSimulationSpeedMultiplier", _invincibleSimulationSpeedMultiplier);
        }
    }

    [Serializable]
    public sealed class PlayerTuning
    {
        [SerializeField] PlayerShockwaveTuning _shockwave = new PlayerShockwaveTuning();
        [SerializeField] PlayerZeroSpeedTuning _zeroSpeed = new PlayerZeroSpeedTuning();
        [SerializeField] PlayerDeathTuning _death = new PlayerDeathTuning();

        public PlayerShockwaveTuning Shockwave => _shockwave;
        public PlayerZeroSpeedTuning ZeroSpeed => _zeroSpeed;
        public PlayerDeathTuning Death => _death;

        internal void Normalize()
        {
            _shockwave ??= new PlayerShockwaveTuning();
            _zeroSpeed ??= new PlayerZeroSpeedTuning();
            _death ??= new PlayerDeathTuning();
            _shockwave.Normalize();
            _zeroSpeed.Normalize();
            _death.Normalize();
        }

        internal void Validate(List<string> errors)
        {
            if (_shockwave == null) errors.Add("Player/Shockwave is missing."); else _shockwave.Validate(errors);
            if (_zeroSpeed == null) errors.Add("Player/ZeroSpeed is missing."); else _zeroSpeed.Validate(errors);
            if (_death == null) errors.Add("Player/Death is missing."); else _death.Validate(errors);
        }
    }

    [Serializable]
    public sealed class PlayerShockwaveTuning
    {
        [SerializeField, Min(0f), InspectorName("突破必要速度 (km/h)"), Tooltip("敵を突破できる最低速度。")]
        float _requiredSpeedKmh = 50f;
        [SerializeField, Min(0f), InspectorName("衝撃波最大速度 (km/h)"), Tooltip("衝撃波表示が最大になる速度。")]
        float _maxShockwaveSpeedKmh = 300f;
        public float RequiredSpeedKmh => _requiredSpeedKmh;
        public float MaxShockwaveSpeedKmh => _maxShockwaveSpeedKmh;
        internal void Normalize() { _requiredSpeedKmh = Mathf.Max(0f, _requiredSpeedKmh); _maxShockwaveSpeedKmh = Mathf.Max(_requiredSpeedKmh, _maxShockwaveSpeedKmh); }
        internal void Validate(List<string> errors) { if (_maxShockwaveSpeedKmh < _requiredSpeedKmh) errors.Add("Player/Shockwave max speed is below required speed."); }
    }

    [Serializable]
    public sealed class PlayerZeroSpeedTuning
    {
        [SerializeField, Min(0f), InspectorName("監視開始速度 (km/h)"), Tooltip("一度この速度を超えると停止監視を開始する。")]
        float _armedSpeedKmh = 1f;
        [SerializeField, Min(0f), InspectorName("ゲームオーバー速度 (km/h)"), Tooltip("この速度以下を停止として扱う。")]
        float _gameOverSpeedKmh = 10f;
        [SerializeField, Min(0f), InspectorName("停止継続時間 (秒)"), Tooltip("ゲームオーバーまで低速が続く時間。")]
        float _duration = 0.25f;
        public float ArmedSpeedKmh => _armedSpeedKmh;
        public float GameOverSpeedKmh => _gameOverSpeedKmh;
        public float Duration => _duration;
        internal void Normalize() { _armedSpeedKmh = Mathf.Max(0f, _armedSpeedKmh); _gameOverSpeedKmh = Mathf.Max(0f, _gameOverSpeedKmh); _duration = Mathf.Max(0f, _duration); }
        internal void Validate(List<string> errors) { RequireNonNegative(errors, "Player/ZeroSpeed/Duration", _duration); }
    }

    [Serializable]
    public sealed class PlayerDeathTuning
    {
        [Header("タイミング")]
        [SerializeField, Range(1f, 6f), InspectorName("シーケンス時間 (秒)"), Tooltip("ゲームオーバー遷移までの演出時間。")]
        float _sequenceDuration = 2.8f;
        [SerializeField, Min(0f), InspectorName("エフェクト寿命 (秒)"), Tooltip("爆発エフェクトを残す時間。")]
        float _effectLifetime = 2.6f;
        [Header("バイクとライダー")]
        [SerializeField, InspectorName("バイク速度変化"), Tooltip("死亡時にバイクへ加える速度変化。")]
        Vector3 _bikeVelocityChange = new Vector3(-5f, 8f, 7f);
        [SerializeField, InspectorName("バイク角速度"), Tooltip("死亡時にバイクへ設定する角速度。")]
        Vector3 _bikeAngularVelocity = new Vector3(8f, 2f, -6f);
        [SerializeField, InspectorName("車輪Colliderを無効化"), Tooltip("死亡演出中に車輪Colliderを無効化する。")]
        bool _disableWheelColliders = true;
        [Header("バイク分解")]
        [SerializeField, Min(0.1f), InspectorName("破片質量"), Tooltip("分解した各バイク部品のRigidbody質量。")]
        float _bikeBreakupPieceMass = 4f;
        [SerializeField, Min(0f), InspectorName("外向き速度"), Tooltip("爆発中心から外へ飛ばす速度。")]
        float _bikeBreakupOutwardSpeed = 7f;
        [SerializeField, Min(0f), InspectorName("上向き速度"), Tooltip("分解した部品へ加える上向き速度。")]
        float _bikeBreakupUpwardSpeed = 6f;
        [SerializeField, Min(0f), InspectorName("前向き速度"), Tooltip("分解した部品へ残す進行方向速度。")]
        float _bikeBreakupForwardSpeed = 4f;
        [SerializeField, Min(0f), InspectorName("破片角速度"), Tooltip("分解した部品の回転速度。")]
        float _bikeBreakupAngularSpeed = 11f;
        [Header("ライダー")]
        [SerializeField, InspectorName("ライダー速度変化"), Tooltip("死亡時にライダーへ加える速度変化。")]
        Vector3 _riderVelocityChange = new Vector3(0f, 14f, 12f);
        [SerializeField, InspectorName("ライダー角速度"), Tooltip("死亡時にライダーへ設定する角速度。")]
        Vector3 _riderAngularVelocity = new Vector3(6f, 4f, -3f);
        [SerializeField, Min(1f), InspectorName("ライダー総質量"), Tooltip("ランタイムRagdollの総質量。")]
        float _riderTotalMass = 65f;
        [SerializeField, Min(0.01f), InspectorName("Ragdoll基本半径"), Tooltip("Ragdoll Colliderの基本半径。")]
        float _ragdollBaseRadius = 0.08f;
        [SerializeField, Range(0.1f, 1f), InspectorName("Ragdoll長さ倍率"), Tooltip("Ragdoll Colliderの長さ倍率。")]
        float _ragdollColliderLengthScale = 0.65f;
        [Header("爆発とカメラ")]
        [SerializeField, Min(0.1f), InspectorName("爆発スケール"), Tooltip("爆発エフェクト全体の倍率。")]
        float _explosionScale = 4f;
        [SerializeField, Range(0.1f, 2f), InspectorName("爆発再生速度"), Tooltip("爆発ParticleSystemの再生速度。")]
        float _explosionPlaybackSpeed = 0.6f;
        [SerializeField, InspectorName("爆発ローカルオフセット"), Tooltip("バイク基準の爆発位置。")]
        Vector3 _explosionLocalOffset = new Vector3(0f, 0.35f, 0f);
        [SerializeField, Range(0f, 1f), InspectorName("衝突位置ウェイト"), Tooltip("爆発位置を衝突元へ寄せる割合。")]
        float _impactPositionWeight = 0.35f;
        [SerializeField, InspectorName("爆発コア補完"), Tooltip("爆発中心を補う追加Particleを生成する。")]
        bool _explosionCoreFillEnabled = true;
        [SerializeField, Min(0.1f), InspectorName("爆発コアスケール"), Tooltip("追加コアのサイズ倍率。")]
        float _explosionCoreFillScale = 1.1f;
        [SerializeField, Min(0.1f), InspectorName("爆発コア時間 (秒)"), Tooltip("追加コアの寿命。")]
        float _explosionCoreFillDuration = 1.35f;
        [FormerlySerializedAs("_cameraFocusOnRiderEnabled")]
        [SerializeField, InspectorName("バイクをカメラ追跡"), Tooltip("死亡中にカメラを分解したバイクへ向ける。")]
        bool _cameraFocusOnBikeEnabled = true;
        [SerializeField, InspectorName("カメラオフセット"), Tooltip("バイク基準のカメラ位置。")]
        Vector3 _cameraFollowOffset = new Vector3(0f, 2.1f, -5.5f);
        [SerializeField, Min(0f), InspectorName("カメラ追従速度"), Tooltip("死亡カメラの追従速度。")]
        float _cameraFollowSmooth = 12f;
        [SerializeField, Min(0f), InspectorName("カメラ振動時間 (秒)"), Tooltip("死亡時の振動時間。")]
        float _cameraShakeDuration = 0.45f;
        [SerializeField, Min(0f), InspectorName("カメラ振動強度"), Tooltip("死亡時の振動量。")]
        float _cameraShakeStrength = 0.18f;

        public float SequenceDuration => _sequenceDuration;
        public float EffectLifetime => _effectLifetime;
        public Vector3 BikeVelocityChange => _bikeVelocityChange;
        public Vector3 BikeAngularVelocity => _bikeAngularVelocity;
        public bool DisableWheelColliders => _disableWheelColliders;
        public float BikeBreakupPieceMass => _bikeBreakupPieceMass;
        public float BikeBreakupOutwardSpeed => _bikeBreakupOutwardSpeed;
        public float BikeBreakupUpwardSpeed => _bikeBreakupUpwardSpeed;
        public float BikeBreakupForwardSpeed => _bikeBreakupForwardSpeed;
        public float BikeBreakupAngularSpeed => _bikeBreakupAngularSpeed;
        public Vector3 RiderVelocityChange => _riderVelocityChange;
        public Vector3 RiderAngularVelocity => _riderAngularVelocity;
        public float RiderTotalMass => _riderTotalMass;
        public float RagdollBaseRadius => _ragdollBaseRadius;
        public float RagdollColliderLengthScale => _ragdollColliderLengthScale;
        public float ExplosionScale => _explosionScale;
        public float ExplosionPlaybackSpeed => _explosionPlaybackSpeed;
        public Vector3 ExplosionLocalOffset => _explosionLocalOffset;
        public float ImpactPositionWeight => _impactPositionWeight;
        public bool ExplosionCoreFillEnabled => _explosionCoreFillEnabled;
        public float ExplosionCoreFillScale => _explosionCoreFillScale;
        public float ExplosionCoreFillDuration => _explosionCoreFillDuration;
        public bool CameraFocusOnBikeEnabled => _cameraFocusOnBikeEnabled;
        public Vector3 CameraFollowOffset => _cameraFollowOffset;
        public float CameraFollowSmooth => _cameraFollowSmooth;
        public float CameraShakeDuration => _cameraShakeDuration;
        public float CameraShakeStrength => _cameraShakeStrength;

        internal void Normalize()
        {
            _sequenceDuration = Mathf.Clamp(_sequenceDuration, 1f, 6f);
            _effectLifetime = Mathf.Max(0f, _effectLifetime);
            _bikeBreakupPieceMass = Mathf.Max(0.1f, _bikeBreakupPieceMass);
            _bikeBreakupOutwardSpeed = Mathf.Max(0f, _bikeBreakupOutwardSpeed);
            _bikeBreakupUpwardSpeed = Mathf.Max(0f, _bikeBreakupUpwardSpeed);
            _bikeBreakupForwardSpeed = Mathf.Max(0f, _bikeBreakupForwardSpeed);
            _bikeBreakupAngularSpeed = Mathf.Max(0f, _bikeBreakupAngularSpeed);
            _riderTotalMass = Mathf.Max(1f, _riderTotalMass);
            _ragdollBaseRadius = Mathf.Max(0.01f, _ragdollBaseRadius);
            _ragdollColliderLengthScale = Mathf.Clamp(_ragdollColliderLengthScale, 0.1f, 1f);
        }
        internal void Validate(List<string> errors)
        {
            RequirePositive(errors, "Player/Death/SequenceDuration", _sequenceDuration);
            RequirePositive(errors, "Player/Death/BikeBreakupPieceMass", _bikeBreakupPieceMass);
            RequireNonNegative(errors, "Player/Death/BikeBreakupOutwardSpeed", _bikeBreakupOutwardSpeed);
            RequireNonNegative(errors, "Player/Death/BikeBreakupUpwardSpeed", _bikeBreakupUpwardSpeed);
            RequireNonNegative(errors, "Player/Death/BikeBreakupForwardSpeed", _bikeBreakupForwardSpeed);
            RequireNonNegative(errors, "Player/Death/BikeBreakupAngularSpeed", _bikeBreakupAngularSpeed);
        }
    }

    [Serializable]
    public sealed class HudTuning
    {
        [SerializeField] SpeedometerTuning _speedometer = new SpeedometerTuning();

        public SpeedometerTuning Speedometer => _speedometer;

        internal void Normalize()
        {
            _speedometer ??= new SpeedometerTuning();
            _speedometer.Normalize();
        }

        internal void Validate(List<string> errors)
        {
            if (_speedometer == null)
            {
                errors.Add("HUD/Speedometer is missing.");
            }
            else
            {
                _speedometer.Validate(errors);
            }
        }
    }

    [Serializable]
    public sealed class SpeedometerTuning
    {
        [Header("スピードメーター針揺れ")]
        [SerializeField, Min(1f), InspectorName("基準最高速度 (km/h)"), Tooltip("針の揺れ開始速度を計算するための表示上の最高速度。バイク物理の最高速度には影響しない。")]
        float _shakeReferenceMaximumSpeedKmh = 150f;
        [SerializeField, Range(0f, 1f), InspectorName("開始速度比率"), Tooltip("基準最高速度に対して、針の揺れを開始する速度の比率。")]
        float _shakeStartSpeedRatio = 0.7f;
        [SerializeField, Min(0f), InspectorName("振幅 (deg)"), Tooltip("針を基準角度から左右へ揺らす最大角度。")]
        float _shakeAmplitudeDegrees = 5f;
        [SerializeField, Min(0f), InspectorName("周波数 (Hz)"), Tooltip("1秒あたりの針揺れ往復回数。")]
        float _shakeFrequencyHz = 8f;

        [Header("スピードメーター表示色")]
        [SerializeField, Min(0f), InspectorName("青になる速度 (km/h)"), Tooltip("初期色の黒から変化し、この速度で青になる。")]
        float _blueSpeedKmh = 100f;
        [SerializeField, Min(0f), InspectorName("赤になる速度 (km/h)"), Tooltip("この速度以上ではメーターを赤で表示する。")]
        float _redSpeedKmh = 300f;
        [SerializeField, InspectorName("低速色 (青)"), Tooltip("低速域で外側の細い縁に表示する色。")]
        Color _blueColor = new Color(0.25f, 0.55f, 1f, 1f);
        [SerializeField, InspectorName("中間色 (黄)"), Tooltip("青と赤の中間速度で外側の細い縁に表示する色。")]
        Color _middleColor = new Color(1f, 0.85f, 0.1f, 1f);
        [SerializeField, InspectorName("高速色 (赤)"), Tooltip("高速域で外側の細い縁に表示する色。")]
        Color _redColor = new Color(1f, 0.25f, 0.25f, 1f);

        public float ShakeReferenceMaximumSpeedKmh => _shakeReferenceMaximumSpeedKmh;
        public float ShakeStartSpeedRatio => _shakeStartSpeedRatio;
        public float ShakeAmplitudeDegrees => _shakeAmplitudeDegrees;
        public float ShakeFrequencyHz => _shakeFrequencyHz;
        public float BlueSpeedKmh => _blueSpeedKmh;
        public float RedSpeedKmh => _redSpeedKmh;
        public Color BlueColor => _blueColor;
        public Color MiddleColor => _middleColor;
        public Color RedColor => _redColor;

        internal void Normalize()
        {
            _shakeReferenceMaximumSpeedKmh = Mathf.Max(1f, _shakeReferenceMaximumSpeedKmh);
            _shakeStartSpeedRatio = Mathf.Clamp01(_shakeStartSpeedRatio);
            _shakeAmplitudeDegrees = Mathf.Max(0f, _shakeAmplitudeDegrees);
            _shakeFrequencyHz = Mathf.Max(0f, _shakeFrequencyHz);
            _blueSpeedKmh = Mathf.Max(0.01f, _blueSpeedKmh);
            _redSpeedKmh = Mathf.Max(_blueSpeedKmh + 0.01f, _redSpeedKmh);
        }

        internal void Validate(List<string> errors)
        {
            RequirePositive(errors, "HUD/Speedometer/ShakeReferenceMaximumSpeedKmh", _shakeReferenceMaximumSpeedKmh);
            if (_shakeStartSpeedRatio <= 0f || _shakeStartSpeedRatio > 1f)
            {
                errors.Add("HUD/Speedometer/ShakeStartSpeedRatio must be greater than zero and at most one.");
            }
            RequirePositive(errors, "HUD/Speedometer/ShakeAmplitudeDegrees", _shakeAmplitudeDegrees);
            RequirePositive(errors, "HUD/Speedometer/ShakeFrequencyHz", _shakeFrequencyHz);
            RequirePositive(errors, "HUD/Speedometer/BlueSpeedKmh", _blueSpeedKmh);
            if (_redSpeedKmh <= _blueSpeedKmh)
            {
                errors.Add("HUD/Speedometer/RedSpeedKmh must be greater than BlueSpeedKmh.");
            }
        }
    }

    [Serializable]
    public sealed class EnemyTuning
    {
        [SerializeField] EnemyProximityTuning _proximity = new EnemyProximityTuning();
        [SerializeField] EnemyBreakthroughTuning _breakthrough = new EnemyBreakthroughTuning();
        [SerializeField] EnemyHitStopTuning _hitStop = new EnemyHitStopTuning();
        [SerializeField] EnemyKnockbackTuning _knockback = new EnemyKnockbackTuning();
        public EnemyProximityTuning Proximity => _proximity;
        public EnemyBreakthroughTuning Breakthrough => _breakthrough;
        public EnemyHitStopTuning HitStop => _hitStop;
        public EnemyKnockbackTuning Knockback => _knockback;
        internal void Normalize() { _proximity ??= new EnemyProximityTuning(); _breakthrough ??= new EnemyBreakthroughTuning(); _hitStop ??= new EnemyHitStopTuning(); _knockback ??= new EnemyKnockbackTuning(); _proximity.Normalize(); _breakthrough.Normalize(); _hitStop.Normalize(); _knockback.Normalize(); }
        internal void Validate(List<string> errors) { if (_proximity == null) errors.Add("Enemy/Proximity is missing."); else _proximity.Validate(errors); if (_breakthrough == null) errors.Add("Enemy/Breakthrough is missing."); else _breakthrough.Validate(errors); if (_hitStop == null) errors.Add("Enemy/HitStop is missing."); else _hitStop.Validate(errors); if (_knockback == null) errors.Add("Enemy/Knockback is missing."); else _knockback.Validate(errors); }
    }

    [Serializable]
    public sealed class EnemyProximityTuning
    {
        [SerializeField, Min(0.01f), InspectorName("更新間隔 (秒)"), Tooltip("ターゲット更新または消失後に、次の敵を再検索するまでの間隔。")]
        float _updateInterval = 3f;
        [SerializeField, Min(0.1f), InspectorName("検知距離 (m)"), Tooltip("プレイヤー前方の敵を物理検索する距離。")]
        float _detectionDistance = 2500f;
        [SerializeField, Min(0.1f), InspectorName("検知半幅 (m)"), Tooltip("プレイヤーを中心にした敵検知ボックスの左右半幅。")]
        float _detectionHalfWidth = 17f;
        [SerializeField, Min(0.1f), InspectorName("検知半高 (m)"), Tooltip("プレイヤーを中心にした敵検知ボックスの上下半高。")]
        float _detectionHalfHeight = 5f;
        [SerializeField, Min(0f), InspectorName("注意距離 (m)"), Tooltip("敵センサーが注意表示になる距離。")]
        float _cautionDistance = 200f;
        [SerializeField, Min(0f), InspectorName("危険距離 (m)"), Tooltip("敵センサーが危険表示になる距離。")]
        float _dangerDistance = 80f;
        public float UpdateInterval => _updateInterval;
        public float DetectionDistance => _detectionDistance;
        public float DetectionHalfWidth => _detectionHalfWidth;
        public float DetectionHalfHeight => _detectionHalfHeight;
        public float CautionDistance => _cautionDistance;
        public float DangerDistance => _dangerDistance;
        internal void Normalize() { _updateInterval = Mathf.Max(0.01f, _updateInterval); _detectionDistance = Mathf.Max(0.1f, _detectionDistance); _detectionHalfWidth = Mathf.Max(0.1f, _detectionHalfWidth); _detectionHalfHeight = Mathf.Max(0.1f, _detectionHalfHeight); _cautionDistance = Mathf.Max(0f, _cautionDistance); _dangerDistance = Mathf.Clamp(_dangerDistance, 0f, _cautionDistance); }
        internal void Validate(List<string> errors) { if (_dangerDistance > _cautionDistance) errors.Add("Enemy/Proximity danger distance exceeds caution distance."); if (_cautionDistance > _detectionDistance) errors.Add("Enemy/Proximity detection distance is shorter than caution distance."); }
    }

    [Serializable]
    public sealed class EnemyBreakthroughTuning
    {
        [SerializeField, Min(0f), InspectorName("再接触待機 (秒)"), Tooltip("同じ敵との連続接触を無視する時間。")]
        float _repeatContactDelay = 0.1f;
        public float RepeatContactDelay => _repeatContactDelay;
        internal void Normalize() { _repeatContactDelay = Mathf.Max(0f, _repeatContactDelay); }
        internal void Validate(List<string> errors) { RequireNonNegative(errors, "Enemy/Breakthrough/RepeatContactDelay", _repeatContactDelay); }
    }

    [Serializable]
    public sealed class EnemyHitStopTuning
    {
        [SerializeField, InspectorName("有効"), Tooltip("敵への先行ヒットストップを有効化する。")]
        bool _enabled = true;
        [SerializeField, Min(0f), InspectorName("最大継続時間 (秒)"), Tooltip("最高速度時のヒットストップ時間。")]
        float _maxDurationSeconds = 0.2778f;
        [SerializeField, Min(0f), InspectorName("発動距離 (m)"), Tooltip("敵との距離がこの値未満になると一度だけ発動する。")]
        float _triggerDistanceMeters = 10f;
        [SerializeField, Min(0f), InspectorName("ヒットストップ閾値スピード (km/h)"), Tooltip("速度でヒットストップの強度を決定する。")]
        float _lowSpeed    = 0f;
        [SerializeField, Min(0f), InspectorName("ヒットストップ閾値スピード (km/h)"), Tooltip("速度でヒットストップの強度を決定する。")]
        float _middleSpeed = 200f;
        [SerializeField, Min(0f), InspectorName("ヒットストップ閾値スピード (km/h)"), Tooltip("速度でヒットストップの強度を決定する。")]
        float _highSpeed   = 300f;
        [SerializeField, Range(0f, 1f), InspectorName("Time Scale"), Tooltip("ヒットストップの強度でTimeScaleを決定する。")]
        float _lowTimeScale = 0.5f;
        [SerializeField, Range(0f, 1f), InspectorName("Time Scale"), Tooltip("ヒットストップの強度でTimeScaleを決定する。")]
        float _middleTimeScale = 0.7f;
        [SerializeField, Range(0f, 1f), InspectorName("Time Scale"), Tooltip("ヒットストップの強度でTimeScaleを決定する。")]
        float _highTimeScale = 1.0f;
        [SerializeField, Min(0f), InspectorName("カメラを揺らす強度"), Tooltip("ヒットストップ時のカメラの揺れの強さ。")]
        float _cameraShakePow = 1f;
        public bool Enabled => _enabled;
        public float MaxDurationSeconds => _maxDurationSeconds;
        public float TriggerDistanceMeters => _triggerDistanceMeters;
        public float LowSpeed    => _lowSpeed;
        public float MiddleSpeed => _middleSpeed;
        public float HighSpeed   => _highSpeed;
        public float LowTimeScale => _lowTimeScale;
        public float MiddleTimeScale => _middleTimeScale;
        public float HighTimeScale => _highTimeScale;
        public float CameraShakePow => _cameraShakePow;
        internal void Normalize()
        {
            _maxDurationSeconds = Mathf.Max(0f, _maxDurationSeconds);
            _triggerDistanceMeters = Mathf.Max(0f, _triggerDistanceMeters);
            _lowSpeed    = Mathf.Max(0f, _lowSpeed);
            _middleSpeed = Mathf.Max(0f, _middleSpeed);
            _highSpeed   = Mathf.Max(0f, _highSpeed);
            _lowTimeScale = Mathf.Max(0f, _lowTimeScale);
            _middleTimeScale = Mathf.Max(0f, _middleTimeScale);
            _highTimeScale = Mathf.Max(0f, _highTimeScale);
        }

        internal void Validate(List<string> errors)
        {
            RequireNonNegative(errors, "Enemy/HitStop/MaxDurationSeconds", _maxDurationSeconds);
            RequireNonNegative(errors, "Enemy/HitStop/TriggerDistanceMeters", _triggerDistanceMeters);
            RequireNonNegative(errors, "Enemy/HitStop/LowSpeed", _lowSpeed);
            RequireNonNegative(errors, "Enemy/HitStop/MiddleSpeed", _middleSpeed);
            RequireNonNegative(errors, "Enemy/HitStop/HighSpeed", _highSpeed);
            RequireNonNegative(errors, "Enemy/HitStop/LowSpeed", _lowTimeScale);
            RequireNonNegative(errors, "Enemy/HitStop/MiddleSpeed", _middleTimeScale);
            RequireNonNegative(errors, "Enemy/HitStop/HighSpeed", _highTimeScale);
        }
    }

    [Serializable]
    public sealed class EnemyKnockbackTuning
    {
        [Header("Ragdoll")]
        [SerializeField, Min(1f), InspectorName("総質量"), Tooltip("敵Ragdoll全体の質量。")]
        float _ragdollTotalMass = 35f;
        [SerializeField, Min(0.01f), InspectorName("基本半径"), Tooltip("Ragdoll Colliderの基本半径。")]
        float _ragdollBaseRadius = 0.055f;
        [SerializeField, Range(0.1f, 1f), InspectorName("Collider長さ倍率"), Tooltip("Ragdoll Colliderの長さ倍率。")]
        float _ragdollColliderLengthScale = 0.6f;
        [SerializeField, Range(0f, 1f), InspectorName("継承速度倍率"), Tooltip("プレイヤー速度を敵へ引き継ぐ割合。")]
        float _inheritedVelocityScale = 0.55f;
        [SerializeField, Min(0f), InspectorName("水平Impulse / m/s"), Tooltip("衝突速度から水平Impulseを作る倍率。")]
        float _horizontalImpulsePerMps = 0.32f;
        [SerializeField, Min(0f), InspectorName("上方向Impulse"), Tooltip("敵を上へ飛ばすImpulse。")]
        float _upwardImpulse = 10.5f;
        [SerializeField, Min(0f), InspectorName("横方向Impulse"), Tooltip("左右へ散らす最大Impulse。")]
        float _sideImpulse = 2.25f;
        [SerializeField, Min(0f), InspectorName("回転Impulse"), Tooltip("Ragdollの回転強度。")]
        float _torqueImpulse = 6f;
        [SerializeField, Min(0f), InspectorName("破棄時間 (秒)"), Tooltip("吹き飛んだ敵を破棄するまでの時間。")]
        float _cleanupDelay = 10f;
        [Header("スローモーション")]
        [SerializeField, InspectorName("有効"), Tooltip("敵突破時のスローモーションを有効化する。")]
        bool _enableSlowMotion = true;
        [SerializeField, Range(0.05f, 1f), InspectorName("Time Scale"), Tooltip("スローモーション中のTime.timeScale。")]
        float _slowMotionTimeScale = 0.35f;
        [SerializeField, Min(0f), InspectorName("継続時間 (秒)"), Tooltip("スローモーションの実時間。")]
        float _slowMotionDuration = 2f;
        [SerializeField, Min(0f), InspectorName("Fade In (秒)"), Tooltip("スローモーションへ入る時間。")]
        float _slowMotionFadeIn = 0.05f;
        [SerializeField, Min(0f), InspectorName("Fade Out (秒)"), Tooltip("通常速度へ戻る時間。")]
        float _slowMotionFadeOut = 0.25f;
        [SerializeField, Min(0f), InspectorName("吹き飛ばし遅延 (秒)"), Tooltip("スローモーション開始からImpulseまでの実時間。")]
        float _knockbackDelay = 0.08f;

        public float RagdollTotalMass => _ragdollTotalMass;
        public float RagdollBaseRadius => _ragdollBaseRadius;
        public float RagdollColliderLengthScale => _ragdollColliderLengthScale;
        public float InheritedVelocityScale => _inheritedVelocityScale;
        public float HorizontalImpulsePerMps => _horizontalImpulsePerMps;
        public float UpwardImpulse => _upwardImpulse;
        public float SideImpulse => _sideImpulse;
        public float TorqueImpulse => _torqueImpulse;
        public float CleanupDelay => _cleanupDelay;
        public bool EnableSlowMotion => _enableSlowMotion;
        public float SlowMotionTimeScale => _slowMotionTimeScale;
        public float SlowMotionDuration => _slowMotionDuration;
        public float SlowMotionFadeIn => _slowMotionFadeIn;
        public float SlowMotionFadeOut => _slowMotionFadeOut;
        public float KnockbackDelay => _knockbackDelay;
        internal void Normalize() { _ragdollTotalMass = Mathf.Max(1f, _ragdollTotalMass); _ragdollBaseRadius = Mathf.Max(0.01f, _ragdollBaseRadius); _ragdollColliderLengthScale = Mathf.Clamp(_ragdollColliderLengthScale, 0.1f, 1f); _slowMotionTimeScale = Mathf.Clamp(_slowMotionTimeScale, 0.05f, 1f); }
        internal void Validate(List<string> errors) { RequirePositive(errors, "Enemy/Knockback/RagdollTotalMass", _ragdollTotalMass); RequirePositive(errors, "Enemy/Knockback/RagdollBaseRadius", _ragdollBaseRadius); }
    }

    [Serializable]
    public sealed class EnemyAttackTuning
    {
        [SerializeField] EnemyBulletAttackTuning _bulletAttack = new EnemyBulletAttackTuning();
        [SerializeField] ProjectileTuning _projectile = new ProjectileTuning();
        [SerializeField] HomingTuning _homing = new HomingTuning();
        [SerializeField] EnemyMeteoAttackTuning _meteoAttack = new EnemyMeteoAttackTuning();
        [SerializeField] MeteoTuning _meteo = new MeteoTuning();
        public EnemyBulletAttackTuning BulletAttack => _bulletAttack;
        public ProjectileTuning Projectile => _projectile;
        public HomingTuning Homing => _homing;
        public EnemyMeteoAttackTuning MeteoAttack => _meteoAttack;
        public MeteoTuning Meteo => _meteo;
        internal void Normalize() { _bulletAttack ??= new EnemyBulletAttackTuning(); _projectile ??= new ProjectileTuning(); _homing ??= new HomingTuning(); _meteoAttack ??= new EnemyMeteoAttackTuning(); _meteo ??= new MeteoTuning(); _bulletAttack.Normalize(); _projectile.Normalize(); _homing.Normalize(); _meteoAttack.Normalize(); _meteo.Normalize(); }
        internal void Validate(List<string> errors) { if (_bulletAttack == null) errors.Add("EnemyAttacks/BulletAttack is missing."); else _bulletAttack.Validate(errors); if (_projectile == null) errors.Add("EnemyAttacks/Projectile is missing."); else _projectile.Validate(errors); if (_homing == null) errors.Add("EnemyAttacks/Homing is missing."); else _homing.Validate(errors); if (_meteoAttack == null) errors.Add("EnemyAttacks/MeteoAttack is missing."); else _meteoAttack.Validate(errors); if (_meteo == null) errors.Add("EnemyAttacks/Meteo is missing."); else _meteo.Validate(errors); }
    }

    [Serializable]
    public sealed class EnemyBulletAttackTuning
    {
        [SerializeField, Min(0f), InspectorName("最小攻撃距離 (m)"), Tooltip("通常射撃を開始する最小距離。")]
        float _minAttackDistance = 40f;
        [SerializeField, Min(0f), InspectorName("最大攻撃距離 (m)"), Tooltip("通常射撃を行う最大距離。")]
        float _maxAttackDistance = 3000f;
        [SerializeField, Min(0.01f), InspectorName("最小間隔 (秒)"), Tooltip("射撃間隔の最小値。")]
        float _minInterval = 0.1f;
        [SerializeField, Min(0.01f), InspectorName("最大間隔 (秒)"), Tooltip("射撃間隔の最大値。")]
        float _maxInterval = 15f;
        [SerializeField, InspectorName("距離→間隔カーブ"), Tooltip("距離を0～1の射撃間隔へ変換するカーブ。")]
        AnimationCurve _intervalCurve = new AnimationCurve(new Keyframe(10f, 0.012390137f), new Keyframe(100f, 1.0136642f));
        [SerializeField, Min(0f), InspectorName("敵到達予測時間 (秒)"), Tooltip("遠距離攻撃へ切り替える到達予測時間。")]
        float _enemyReachTime = 80f;
        [SerializeField, Min(0f), InspectorName("弾着予測時間 (秒)"), Tooltip("遠距離弾の前方予測時間。")]
        float _bulletReachTime = 5f;
        [SerializeField, Min(2), InspectorName("抽選範囲"), Tooltip("1フレームごとの射撃抽選範囲。既存確率を維持する。")]
        int _randomRollRange = 80;
        public float MinAttackDistance => _minAttackDistance;
        public float MaxAttackDistance => _maxAttackDistance;
        public float MinInterval => _minInterval;
        public float MaxInterval => _maxInterval;
        public AnimationCurve IntervalCurve { get => _intervalCurve; set => _intervalCurve = value ?? new AnimationCurve(); }
        public float EnemyReachTime => _enemyReachTime;
        public float BulletReachTime => _bulletReachTime;
        public int RandomRollRange => _randomRollRange;
        internal void Normalize() { _minAttackDistance = Mathf.Max(0f, _minAttackDistance); _maxAttackDistance = Mathf.Max(_minAttackDistance, _maxAttackDistance); _minInterval = Mathf.Max(0.01f, _minInterval); _maxInterval = Mathf.Max(_minInterval, _maxInterval); _intervalCurve ??= new AnimationCurve(); _randomRollRange = Mathf.Max(2, _randomRollRange); }
        internal void Validate(List<string> errors) { if (_maxAttackDistance < _minAttackDistance) errors.Add("EnemyAttacks/BulletAttack distance range is reversed."); if (_maxInterval < _minInterval) errors.Add("EnemyAttacks/BulletAttack interval range is reversed."); }
    }

    [Serializable]
    public sealed class ProjectileTuning
    {
        [SerializeField, Min(0f), InspectorName("弾速度"), Tooltip("通常弾と追尾弾の前進速度。")]
        float _speed = 20f;
        [SerializeField, Min(0.01f), InspectorName("弾寿命 (秒)"), Tooltip("弾を自動破棄する時間。")]
        float _lifetime = 30f;
        [SerializeField, InspectorName("割合減速"), Tooltip("固定値ではなく現在速度の割合で減速する。")]
        bool _useRatio = true;
        [SerializeField, Min(0f), InspectorName("固定減速 (km/h)"), Tooltip("割合減速を使わない場合の減速量。")]
        float _slowdownSpeedKmh;
        [SerializeField, Range(0f, 100f), InspectorName("減速割合 (%)"), Tooltip("命中時に失う前進速度の割合。")]
        float _slowdownRatio = 15f;
        [SerializeField, Range(0f, 50f), InspectorName("絶対ダメージ (km/h)"), Tooltip("割合減速に追加する固定減速量。")]
        float _absoluteDamageKmh = 5f;
        public float Speed => _speed;
        public float Lifetime => _lifetime;
        public bool UseRatio => _useRatio;
        public float SlowdownSpeedKmh => _slowdownSpeedKmh;
        public float SlowdownRatio => _slowdownRatio;
        public float AbsoluteDamageKmh => _absoluteDamageKmh;
        internal void Normalize() { _speed = Mathf.Max(0f, _speed); _lifetime = Mathf.Max(0.01f, _lifetime); _slowdownSpeedKmh = Mathf.Max(0f, _slowdownSpeedKmh); _slowdownRatio = Mathf.Clamp(_slowdownRatio, 0f, 100f); _absoluteDamageKmh = Mathf.Clamp(_absoluteDamageKmh, 0f, 50f); }
        internal void Validate(List<string> errors) { RequirePositive(errors, "EnemyAttacks/Projectile/Lifetime", _lifetime); }
    }

    [Serializable]
    public sealed class HomingTuning
    {
        [SerializeField, Min(0f), InspectorName("追尾時間しきい値 (秒)"), Tooltip("到達予測時間がこの値より長い間だけ追尾する。")]
        float _homingTime = 1f;
        [SerializeField, Range(0.01f, 1f), InspectorName("追尾率"), Tooltip("横方向の追尾応答率。ゼロは禁止。")]
        float _homingRate = 1f;
        public float HomingTime => _homingTime;
        public float HomingRate => _homingRate;
        internal void Normalize() { _homingTime = Mathf.Max(0f, _homingTime); _homingRate = Mathf.Clamp(_homingRate, 0.01f, 1f); }
        internal void Validate(List<string> errors) { RequirePositive(errors, "EnemyAttacks/Homing/HomingRate", _homingRate); }
    }

    [Serializable]
    public sealed class EnemyMeteoAttackTuning
    {
        [SerializeField, Min(0.01f), InspectorName("生成間隔 (秒)"), Tooltip("Meteoを生成する間隔。")]
        float _interval = 1000f;
        public float Interval => _interval;
        internal void Normalize() { _interval = Mathf.Max(0.01f, _interval); }
        internal void Validate(List<string> errors) { RequirePositive(errors, "EnemyAttacks/MeteoAttack/Interval", _interval); }
    }

    [Serializable]
    public sealed class MeteoTuning
    {
        [SerializeField, Min(0f), InspectorName("落下加速度"), Tooltip("Meteoへ下向きに加える力。")]
        float _fallSpeed = 5f;
        [SerializeField, InspectorName("割合減速"), Tooltip("固定値ではなく現在速度の割合で減速する。")]
        bool _useRatio = true;
        [SerializeField, Min(0f), InspectorName("固定減速 (km/h)"), Tooltip("割合減速を使わない場合の減速量。")]
        float _slowdownSpeedKmh;
        [SerializeField, Range(0f, 100f), InspectorName("減速割合 (%)"), Tooltip("命中時に失う前進速度の割合。")]
        float _slowdownRatio = 70f;
        public float FallSpeed => _fallSpeed;
        public bool UseRatio => _useRatio;
        public float SlowdownSpeedKmh => _slowdownSpeedKmh;
        public float SlowdownRatio => _slowdownRatio;
        internal void Normalize() { _fallSpeed = Mathf.Max(0f, _fallSpeed); _slowdownSpeedKmh = Mathf.Max(0f, _slowdownSpeedKmh); _slowdownRatio = Mathf.Clamp(_slowdownRatio, 0f, 100f); }
        internal void Validate(List<string> errors) { RequireNonNegative(errors, "EnemyAttacks/Meteo/FallSpeed", _fallSpeed); }
    }

    [Serializable]
    public sealed class ObstacleTuning
    {
        [SerializeField] OilTuning _oil = new OilTuning();
        [SerializeField] RockTuning _rock = new RockTuning();
        [SerializeField] RockShockwaveTuning _rockShockwave = new RockShockwaveTuning();
        [SerializeField] RockSpawnerTuning _rockSpawner = new RockSpawnerTuning();
        public OilTuning Oil => _oil;
        public RockTuning Rock => _rock;
        public RockShockwaveTuning RockShockwave => _rockShockwave;
        public RockSpawnerTuning RockSpawner => _rockSpawner;
        internal void Normalize() { _oil ??= new OilTuning(); _rock ??= new RockTuning(); _rockShockwave ??= new RockShockwaveTuning(); _rockSpawner ??= new RockSpawnerTuning(); _oil.Normalize(); _rock.Normalize(); _rockShockwave.Normalize(); _rockSpawner.Normalize(); }
        internal void Validate(List<string> errors) { if (_oil == null) errors.Add("Obstacles/Oil is missing."); else _oil.Validate(errors); if (_rock == null) errors.Add("Obstacles/Rock is missing."); else _rock.Validate(errors); if (_rockShockwave == null) errors.Add("Obstacles/RockShockwave is missing."); else _rockShockwave.Validate(errors); if (_rockSpawner == null) errors.Add("Obstacles/RockSpawner is missing."); else _rockSpawner.Validate(errors); }
    }

    [Serializable]
    public sealed class OilTuning
    {
        [SerializeField, Min(0f), InspectorName("最高速度 (km/h)"), Tooltip("オイル上で減速する目標速度。")]
        float _maxSpeedKmh = 40f;
        [SerializeField, Min(0f), InspectorName("減速度 (km/h/s)"), Tooltip("オイル上で1秒あたりに失う速度。")]
        float _slowdownKmhPerSecond = 120f;
        public float MaxSpeedKmh => _maxSpeedKmh;
        public float SlowdownKmhPerSecond => _slowdownKmhPerSecond;
        internal void Normalize() { _maxSpeedKmh = Mathf.Max(0f, _maxSpeedKmh); _slowdownKmhPerSecond = Mathf.Max(0f, _slowdownKmhPerSecond); }
        internal void Validate(List<string> errors) { RequireNonNegative(errors, "Obstacles/Oil/Slowdown", _slowdownKmhPerSecond); }
    }

    [Serializable]
    public sealed class RockTuning
    {
        [SerializeField, InspectorName("横方向Impulse"), Tooltip("生成時に岩へ加える横方向Impulse。")]
        float _launchForce = -15f;
        [SerializeField, InspectorName("割合減速"), Tooltip("固定値ではなく現在速度の割合で減速する。")]
        bool _useRatio = true;
        [SerializeField, Min(0f), InspectorName("固定減速 (km/h)"), Tooltip("割合減速を使わない場合の減速量。")]
        float _slowdownSpeedKmh;
        [SerializeField, Range(0f, 100f), InspectorName("減速割合 (%)"), Tooltip("岩との衝突で失う前進速度の割合。")]
        float _slowdownRatio = 70f;
        public float LaunchForce => _launchForce;
        public bool UseRatio => _useRatio;
        public float SlowdownSpeedKmh => _slowdownSpeedKmh;
        public float SlowdownRatio => _slowdownRatio;
        internal void Normalize() { _slowdownSpeedKmh = Mathf.Max(0f, _slowdownSpeedKmh); _slowdownRatio = Mathf.Clamp(_slowdownRatio, 0f, 100f); }
        internal void Validate(List<string> errors) { }
    }

    [Serializable]
    public sealed class RockShockwaveTuning
    {
        [SerializeField, Min(0f), InspectorName("成長速度"), Tooltip("FixedUpdateごとのスケール増加量。")]
        float _growthSpeed = 0.5f;
        [SerializeField, InspectorName("割合減速"), Tooltip("固定値ではなく現在速度の割合で減速する。")]
        bool _useRatio = true;
        [SerializeField, Min(0f), InspectorName("固定減速 (km/h)"), Tooltip("割合減速を使わない場合の減速量。")]
        float _slowdownSpeedKmh;
        [SerializeField, Range(0f, 100f), InspectorName("減速割合 (%)"), Tooltip("衝撃波との接触で失う前進速度の割合。")]
        float _slowdownRatio = 30f;
        public float GrowthSpeed => _growthSpeed;
        public bool UseRatio => _useRatio;
        public float SlowdownSpeedKmh => _slowdownSpeedKmh;
        public float SlowdownRatio => _slowdownRatio;
        internal void Normalize() { _growthSpeed = Mathf.Max(0f, _growthSpeed); _slowdownSpeedKmh = Mathf.Max(0f, _slowdownSpeedKmh); _slowdownRatio = Mathf.Clamp(_slowdownRatio, 0f, 100f); }
        internal void Validate(List<string> errors) { RequireNonNegative(errors, "Obstacles/RockShockwave/GrowthSpeed", _growthSpeed); }
    }

    [Serializable]
    public sealed class RockSpawnerTuning
    {
        [SerializeField, Min(0.01f), InspectorName("生成間隔 (秒)"), Tooltip("岩を繰り返し生成する間隔。")]
        float _interval = 3f;
        [SerializeField, Min(0f), InspectorName("開始遅延 (秒)"), Tooltip("最初の岩を生成するまでの時間。")]
        float _delay;
        [SerializeField, Min(0f), InspectorName("生成開始距離 (m)"), Tooltip("プレイヤーがこの距離以内に入ると生成する。")]
        float _activationDistance = 1000f;
        public float Interval => _interval;
        public float Delay => _delay;
        public float ActivationDistance => _activationDistance;
        internal void Normalize() { _interval = Mathf.Max(0.01f, _interval); _delay = Mathf.Max(0f, _delay); _activationDistance = Mathf.Max(0f, _activationDistance); }
        internal void Validate(List<string> errors) { RequirePositive(errors, "Obstacles/RockSpawner/Interval", _interval); }
    }
}

public static class GameplayTuningProvider
{
    static GameplayTuning _cached;
    static bool _hasLoggedMissingAsset;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetCache()
    {
        _cached = null;
        _hasLoggedMissingAsset = false;
    }

    public static bool TryGet(out GameplayTuning tuning)
    {
        if (_cached == null)
        {
            _cached = Resources.Load<GameplayTuning>(GameplayTuning.RESOURCE_PATH);
        }

        tuning = _cached;
        if (tuning != null)
        {
            return true;
        }

        if (!_hasLoggedMissingAsset)
        {
            Debug.LogError($"Gameplay tuning is missing at Resources/{GameplayTuning.RESOURCE_PATH}.asset. Gameplay components that require it will be disabled.");
            _hasLoggedMissingAsset = true;
        }

        return false;
    }
}
