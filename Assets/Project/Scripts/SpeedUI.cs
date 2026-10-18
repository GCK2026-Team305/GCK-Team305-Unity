using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.UI;

[DisallowMultipleComponent]
public sealed class SpeedUI : MonoBehaviour
{
    const float KILOMETERS_PER_HOUR_PER_METER_PER_SECOND = 3.6f;

    [Header("Designer meter")]
    [SerializeField] Image _meterBaseImage;
    [SerializeField] RectTransform _needleRectTransform;
    [FormerlySerializedAs("_speedValueText")]
    [SerializeField] Text _speedReadoutText;
    [SerializeField, Min(1)] int _speedUnitFontSize = 22;
    [SerializeField, Min(1f)] float _dialMaximumSpeedKmh = 500f;
    [SerializeField, Min(1f)] float _middleCalibrationSpeedKmh = 100f;
    [SerializeField] float _zeroSpeedAngle = 86.5f;
    [SerializeField] float _middleSpeedAngle = 18.3f;
    [SerializeField] float _maximumSpeedAngle = -130.4f;
    [SerializeField, Min(0f)] float _needleSmoothTime = 0.08f;

    // -------------------------------------------------------------------------
    // エンジン蒸かし演出用の設定パラメータ
    // -------------------------------------------------------------------------
    [Header("Engine Revving Presentation")]
    [Tooltip("停車・アイドリング時のベース演出強度（0.0で完全無効）")]
    [SerializeField, Range(0f, 1f)]
    private float _idleRevvingIntensity = 0.0f;
    [Tooltip("最高速度到達時の最大演出強度（0.0〜1.0）")]
    [SerializeField, Range(0f, 1f)]
    private float _maximumRevvingIntensity = 1.0f;
    [Tooltip("演出が本格的に立ち上がり始める速度 (km/h)")]
    [SerializeField, Min(0f)]
    private float _revvingStartSpeedKmh = 200.0f;
    [Tooltip("演出が最大強度に到達する速度 (km/h)")]
    [SerializeField, Min(0f)]
    private float _revvingFullSpeedKmh = 400.0f;
    [Tooltip("速度（開始速度〜最大速度）に対する演出強度の立ち上がりカーブ")]
    [SerializeField]
    private AnimationCurve _revvingIntensityCurve = AnimationCurve.Linear(0f, 0f, 1f, 1f);
    // シェーダープロパティ名（マジックナンバー・文字列のハードコードを防止）
    private const string REVVING_INTENSITY_PROPERTY_NAME = "_RevvingIntensity";
    // 文字列比較のオーバーヘッドを避けるためのプロパティIDキャッシュ
    private static readonly int REVVING_INTENSITY_PROPERTY_ID = Shader.PropertyToID(REVVING_INTENSITY_PROPERTY_NAME);
    // プロジェクト内の元アセット破壊・他UIへの影響を防ぐ個別マテリアルインスタンス
    private Material _meterDisplayMaterial;

    GameplayTuning.SpeedometerTuning _tuning;
    BikeController _bikeController;
    PlayerShockwaveState _shockwaveState;
    float _displayedSpeedKmh;
    float _displayedSpeedVelocity;
    int _displayedRoundedSpeedKmh = int.MinValue;
    bool _isDisplayInitialized;

    public void SetController(BikeController bikeController)
    {
        _bikeController = bikeController;
        if (_shockwaveState == null && _bikeController != null)
        {
            _shockwaveState = _bikeController.GetComponent<PlayerShockwaveState>();
        }

        Refresh(true);
    }

    public void SetShockwaveState(PlayerShockwaveState playerShockwaveState)
    {
        _shockwaveState = playerShockwaveState;
        Refresh(true);
    }

    public void ApplyLayout(float width, float height)
    {
        RectTransform rectTransform = transform as RectTransform;
        if (rectTransform != null && width > 0f && height > 0f)
        {
            rectTransform.sizeDelta = new Vector2(width, height);
        }
    }

    void Awake()
    {
        if (_meterBaseImage == null || _needleRectTransform == null || _speedReadoutText == null)
        {
            Debug.LogError("SpeedUI: the designer meter references are incomplete.", this);
            enabled = false;
            return;
        }

        if (!GameplayTuningProvider.TryGet(out GameplayTuning gameplayTuning) ||
            gameplayTuning.Hud == null ||
            gameplayTuning.Hud.Speedometer == null)
        {
            Debug.LogError("SpeedUI: gameplay tuning has no HUD/Speedometer section.", this);
            enabled = false;
            return;
        }

        _tuning = gameplayTuning.Hud.Speedometer;

        Font hudFont = JapaneseHudFont.GetOrCreate();
        if (hudFont != null)
        {
            _speedReadoutText.font = hudFont;
        }

        _speedReadoutText.supportRichText = true;

        // メーター専用のマテリアルインスタンスを生成して割り当て
        InitializeMeterMaterial();

        Refresh(true);
    }

    void Update()
    {
        ResolveReferences();
        Refresh(false);
    }

    void ResolveReferences()
    {
        if (_bikeController == null)
        {
            _bikeController = FindFirstObjectByType<BikeController>();
        }

        if (_shockwaveState == null && _bikeController != null)
        {
            _shockwaveState = _bikeController.GetComponent<PlayerShockwaveState>();
        }

        if (_shockwaveState == null)
        {
            _shockwaveState = FindFirstObjectByType<PlayerShockwaveState>();
        }
    }

    void Refresh(bool isForced)
    {
        if (_meterBaseImage == null || _needleRectTransform == null || _speedReadoutText == null)
        {
            return;
        }

        float targetSpeedKmh = Mathf.Max(0f, GetCurrentSpeedKmh());
        if (!_isDisplayInitialized || isForced || _needleSmoothTime <= 0f)
        {
            _displayedSpeedKmh = targetSpeedKmh;
            _displayedSpeedVelocity = 0f;
            _isDisplayInitialized = true;
        }
        else
        {
            _displayedSpeedKmh = Mathf.SmoothDamp(
                _displayedSpeedKmh,
                targetSpeedKmh,
                ref _displayedSpeedVelocity,
                _needleSmoothTime,
                Mathf.Infinity,
                Time.unscaledDeltaTime
            );
        }

        int roundedSpeedKmh = Mathf.RoundToInt(_displayedSpeedKmh);
        if (isForced || roundedSpeedKmh != _displayedRoundedSpeedKmh)
        {
            _displayedRoundedSpeedKmh = roundedSpeedKmh;
            _speedReadoutText.text = FormatSpeedReadout(roundedSpeedKmh);
        }

        _meterBaseImage.color = ResolveMeterColor(_displayedSpeedKmh);

        float needleAngle = ResolveNeedleAngle(_displayedSpeedKmh);
        needleAngle += ResolveNeedleShakeOffset(
            targetSpeedKmh,
            Time.unscaledTime
        );
        _needleRectTransform.localRotation = Quaternion.Euler(
            0f,
            0f,
            needleAngle
        );

        // 速度に応じた蒸かし演出の強度をシェーダーへ反映
        UpdateRevvingPresentation(_displayedSpeedKmh);
    }

    float ResolveNeedleAngle(float speedKmh)
    {
        float clampedSpeed = Mathf.Clamp(speedKmh, 0f, _dialMaximumSpeedKmh);
        if (clampedSpeed <= _middleCalibrationSpeedKmh)
        {
            float firstSegment = Mathf.InverseLerp(0f, _middleCalibrationSpeedKmh, clampedSpeed);
            return Mathf.Lerp(_zeroSpeedAngle, _middleSpeedAngle, firstSegment);
        }

        float secondSegment = Mathf.InverseLerp(
            _middleCalibrationSpeedKmh,
            _dialMaximumSpeedKmh,
            clampedSpeed
        );
        return Mathf.Lerp(_middleSpeedAngle, _maximumSpeedAngle, secondSegment);
    }

    float ResolveNeedleShakeOffset(
        float currentSpeedKmh,
        float unscaledTime
    )
    {
        if (_tuning == null)
        {
            return 0f;
        }

        float maximumSpeedKmh = _tuning.ShakeReferenceMaximumSpeedKmh;
        float shakeStartSpeedKmh = maximumSpeedKmh * _tuning.ShakeStartSpeedRatio;
        if (maximumSpeedKmh <= 0f ||
            currentSpeedKmh < shakeStartSpeedKmh ||
            _tuning.ShakeAmplitudeDegrees <= 0f ||
            _tuning.ShakeFrequencyHz <= 0f)
        {
            return 0f;
        }

        float shakeProgress = Mathf.InverseLerp(
            shakeStartSpeedKmh,
            maximumSpeedKmh,
            currentSpeedKmh
        );
        float shakeStrength = shakeProgress * shakeProgress;
        float cycle = Mathf.Repeat(unscaledTime * _tuning.ShakeFrequencyHz, 1f);
        return Mathf.Sin(cycle * Mathf.PI * 2f) *
            _tuning.ShakeAmplitudeDegrees *
            shakeStrength;
    }

    Color ResolveMeterColor(float speedKmh)
    {
        if (_tuning == null)
        {
            return Color.white;
        }

        if (speedKmh <= _tuning.BlueSpeedKmh)
        {
            float blueProgress = Mathf.InverseLerp(0f, _tuning.BlueSpeedKmh, speedKmh);
            return Color.Lerp(Color.black, _tuning.BlueColor, blueProgress);
        }

        float colorProgress = Mathf.InverseLerp(
            _tuning.BlueSpeedKmh,
            _tuning.RedSpeedKmh,
            speedKmh
        );
        if (colorProgress <= 0.5f)
        {
            return Color.Lerp(_tuning.BlueColor, _tuning.MiddleColor, colorProgress * 2f);
        }

        return Color.Lerp(
            _tuning.MiddleColor,
            _tuning.RedColor,
            (colorProgress - 0.5f) * 2f
        );
    }

    string FormatSpeedReadout(int roundedSpeedKmh)
    {
        return $"{roundedSpeedKmh}<size={_speedUnitFontSize}> km/h</size>";
    }

    float GetCurrentSpeedKmh()
    {
        if (_shockwaveState != null)
        {
            return _shockwaveState.CurrentSpeedKmh;
        }

        float speedMps = _bikeController != null ? _bikeController.CurrentSpeedMps : 0f;
        return speedMps * KILOMETERS_PER_HOUR_PER_METER_PER_SECOND;
    }

    void OnValidate()
    {
        _dialMaximumSpeedKmh = Mathf.Max(1f, _dialMaximumSpeedKmh);
        _middleCalibrationSpeedKmh = Mathf.Clamp(
            _middleCalibrationSpeedKmh,
            1f,
            _dialMaximumSpeedKmh
        );
        _needleSmoothTime = Mathf.Max(0f, _needleSmoothTime);
        _speedUnitFontSize = Mathf.Max(1, _speedUnitFontSize);
    }

    /// <summary>
    /// メーター専用のマテリアルインスタンスを生成し、共有アセットの上書きを防ぎます。
    /// </summary>
    private void InitializeMeterMaterial()
    {
        // Imageコンポーネントとそのマテリアルが存在する場合のみインスタンス化
        if (_meterBaseImage != null && _meterBaseImage.material != null)
        {
            _meterDisplayMaterial = new Material(_meterBaseImage.material);
            _meterBaseImage.material = _meterDisplayMaterial;
        }
    }
    /// <summary>
    /// 現在の速度に基づいて蒸かし演出の強度（0.0〜1.0）を計算し、シェーダーに設定します。
    /// </summary>
    /// <param name="currentSpeedKmh">現在の表示時速 (km/h)</param>
    private void UpdateRevvingPresentation(float currentSpeedKmh)
    {
        if (_meterDisplayMaterial == null)
        {
            return;
        }
        // 開始速度未満の場合はアイドリング強度（初期値0.0）をそのまま適用
        if (currentSpeedKmh < _revvingStartSpeedKmh)
        {
            _meterDisplayMaterial.SetFloat(REVVING_INTENSITY_PROPERTY_ID, _idleRevvingIntensity);
            return;
        }
        // 開始速度から最大速度までの進捗度（0.0〜1.0）を安全に正規化
        float speedRange = Mathf.Max(0.01f, _revvingFullSpeedKmh - _revvingStartSpeedKmh);
        float normalizedProgress = Mathf.Clamp01((currentSpeedKmh - _revvingStartSpeedKmh) / speedRange);
        // プランナーが設定したアニメーションカーブを通して演出係数を評価
        float curveEvaluatedFactor = _revvingIntensityCurve != null
            ? _revvingIntensityCurve.Evaluate(normalizedProgress)
            : normalizedProgress;
        // アイドリング強度から最大強度へ線形補間
        float currentRevvingIntensity = Mathf.Lerp(
            _idleRevvingIntensity,
            _maximumRevvingIntensity,
            curveEvaluatedFactor
        );
        // シェーダーのプロパティへ反映
        _meterDisplayMaterial.SetFloat(REVVING_INTENSITY_PROPERTY_ID, currentRevvingIntensity);
    }

    /// <summary>
    /// 動的生成したマテリアルインスタンスを破棄し、メモリリークを防止します。
    /// </summary>
    private void OnDestroy()
    {
        if (_meterDisplayMaterial != null)
        {
            Destroy(_meterDisplayMaterial);
            _meterDisplayMaterial = null;
        }
    }
}
