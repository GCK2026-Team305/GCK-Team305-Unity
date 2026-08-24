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
}
