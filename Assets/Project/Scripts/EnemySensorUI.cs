using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.UI;

[DisallowMultipleComponent]
public sealed class EnemySensorUI : MonoBehaviour
{
    static readonly Color _safeTextColor = new Color(0.2f, 0.95f, 0.9f, 1f);
    static readonly Color _dangerTextColor = new Color(1f, 0.25f, 0.95f, 1f);

    [Header("Data")]
    [FormerlySerializedAs("sensor")]
    [SerializeField] EnemyProximitySensor _enemyProximitySensor;
    [SerializeField] PlayerShockwaveState _shockwaveState;
    [SerializeField, Min(1f)] float _displayMaximumDistance = 1500f;

    [Header("Designer layers")]
    [SerializeField] Image _safeFrameImage;
    [SerializeField] Image _emergencyFrameImage;
    [SerializeField] Image _safeGaugeImage;
    [SerializeField] Image _emergencyGaugeImage;
    [SerializeField] Image _safeArrowImage;
    [SerializeField] Image _emergencyArrowImage;
    [SerializeField] Image _alertImage;

    [Header("Dynamic values")]
    [SerializeField] Text _distanceLabelText;
    [SerializeField] Text _requiredSpeedLabelText;
    [SerializeField] Text _breakStatusLabelText;
    [SerializeField] Text _distanceText;
    [SerializeField] Text _requiredSpeedText;
    [SerializeField] Text _breakStatusText;

    [Header("Danger audio")]
    [FormerlySerializedAs("dangerAudioClip")]
    [SerializeField] AudioClip _dangerAudioClip;
    [SerializeField, Min(0.1f)] float _dangerAudioCooldown = 1f;

    AudioSource _dangerAudioSource;
    EnemyProximityLevel _displayedLevel = (EnemyProximityLevel)(-1);
    int _displayedDistance = int.MinValue;
    int _displayedRequiredSpeed = int.MinValue;
    bool _hasDisplayedTarget;
    bool _canDisplayedTargetBreak;
    float _lastDangerAudioTime = -999f;

    public void SetSensor(EnemyProximitySensor proximitySensor)
    {
        _enemyProximitySensor = proximitySensor;
        UpdateVisuals(true);
    }

    public void SetShockwaveState(PlayerShockwaveState playerShockwaveState)
    {
        _shockwaveState = playerShockwaveState;
        UpdateVisuals(true);
    }

    public void SetDangerAudioClip(AudioClip audioClip)
    {
        _dangerAudioClip = audioClip;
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
        if (!HasRequiredReferences())
        {
            Debug.LogError("EnemySensorUI: the designer distance-panel references are incomplete.", this);
            enabled = false;
            return;
        }

        Font japaneseFont = JapaneseHudFont.GetOrCreate();
        if (japaneseFont != null)
        {
            _distanceLabelText.font = japaneseFont;
            _requiredSpeedLabelText.font = japaneseFont;
            _breakStatusLabelText.font = japaneseFont;
            _distanceText.font = japaneseFont;
            _requiredSpeedText.font = japaneseFont;
            _breakStatusText.font = japaneseFont;
        }

        UpdateVisuals(true);
    }

    void Update()
    {
        ResolveReferences();
        UpdateVisuals(false);
    }

    bool HasRequiredReferences()
    {
        return _safeFrameImage != null &&
            _emergencyFrameImage != null &&
            _safeGaugeImage != null &&
            _emergencyGaugeImage != null &&
            _safeArrowImage != null &&
            _emergencyArrowImage != null &&
            _alertImage != null &&
            _distanceLabelText != null &&
            _requiredSpeedLabelText != null &&
            _breakStatusLabelText != null &&
            _distanceText != null &&
            _requiredSpeedText != null &&
            _breakStatusText != null;
    }

    void ResolveReferences()
    {
        if (_enemyProximitySensor == null)
        {
            _enemyProximitySensor = GetComponentInParent<EnemyProximitySensor>();
        }

        if (_enemyProximitySensor == null)
        {
            _enemyProximitySensor = FindFirstObjectByType<EnemyProximitySensor>();
        }

        if (_shockwaveState == null)
        {
            _shockwaveState = FindFirstObjectByType<PlayerShockwaveState>();
        }
    }

    void UpdateVisuals(bool isForced)
    {
        if (!HasRequiredReferences())
        {
            return;
        }

        EnemyProximityLevel level = _enemyProximitySensor != null
            ? _enemyProximitySensor.CurrentLevel
            : EnemyProximityLevel.None;
        bool hasTarget = _enemyProximitySensor != null && _enemyProximitySensor.HasTarget;
        int roundedDistance = hasTarget
            ? Mathf.Max(0, Mathf.RoundToInt(_enemyProximitySensor.CurrentDistanceMeters))
            : -1;
        int requiredSpeed = _shockwaveState != null
            ? Mathf.Max(0, Mathf.RoundToInt(_shockwaveState.RequiredSpeedKmh))
            : 0;
        bool canBreak = _shockwaveState != null && _shockwaveState.CanBreakThroughEnemies;

        bool hasValuesChanged = isForced ||
            level != _displayedLevel ||
            hasTarget != _hasDisplayedTarget ||
            roundedDistance != _displayedDistance ||
            requiredSpeed != _displayedRequiredSpeed ||
            canBreak != _canDisplayedTargetBreak;

        if (hasValuesChanged)
        {
            _displayedLevel = level;
            _hasDisplayedTarget = hasTarget;
            _displayedDistance = roundedDistance;
            _displayedRequiredSpeed = requiredSpeed;
            _canDisplayedTargetBreak = canBreak;

            _distanceText.text = hasTarget ? $"{roundedDistance} m" : "--- m";
            _requiredSpeedText.text = $"{requiredSpeed} km/h";
            _breakStatusText.text = canBreak ? "破壊可能" : "破壊不可";
        }

        bool isCaution = level == EnemyProximityLevel.Caution;
        bool isDanger = level == EnemyProximityLevel.Danger;
        _safeFrameImage.gameObject.SetActive(!isDanger);
        _emergencyFrameImage.gameObject.SetActive(isDanger);
        _safeGaugeImage.gameObject.SetActive(!isDanger);
        _emergencyGaugeImage.gameObject.SetActive(isDanger);
        _safeArrowImage.gameObject.SetActive(!isDanger);
        _emergencyArrowImage.gameObject.SetActive(isDanger);

        float fill = hasTarget
            ? 1f - Mathf.Clamp01(
                _enemyProximitySensor.CurrentDistanceMeters / _displayMaximumDistance
            )
            : 0f;
        _safeGaugeImage.fillAmount = fill;
        _emergencyGaugeImage.fillAmount = fill;
        PositionArrow(_safeArrowImage.rectTransform, fill);
        PositionArrow(_emergencyArrowImage.rectTransform, fill);

        _distanceText.color = isDanger ? _dangerTextColor : _safeTextColor;
        _requiredSpeedText.color = isDanger ? _dangerTextColor : _safeTextColor;
        _breakStatusText.color = canBreak ? _safeTextColor : _dangerTextColor;

        bool isAlertVisible = isCaution || isDanger;
        float alertAlpha = isDanger
            ? Mathf.Lerp(0.45f, 1f, (Mathf.Sin(Time.unscaledTime * 8f) + 1f) * 0.5f)
            : 0.72f;
        _alertImage.gameObject.SetActive(isAlertVisible);
        if (isAlertVisible)
        {
            Color alertColor = _alertImage.color;
            alertColor.a = alertAlpha;
            _alertImage.color = alertColor;
        }

        TryPlayDangerAudio(level);
    }

    static void PositionArrow(RectTransform arrowRectTransform, float fill)
    {
        float position = Mathf.Lerp(0.02f, 0.98f, Mathf.Clamp01(fill));
        arrowRectTransform.anchorMin = new Vector2(position, 0.5f);
        arrowRectTransform.anchorMax = new Vector2(position, 0.5f);
        arrowRectTransform.anchoredPosition = Vector2.zero;
    }

    void TryPlayDangerAudio(EnemyProximityLevel level)
    {
        if (level != EnemyProximityLevel.Danger || _dangerAudioClip == null)
        {
            return;
        }

        if (Time.unscaledTime - _lastDangerAudioTime < _dangerAudioCooldown)
        {
            return;
        }

        if (_dangerAudioSource == null)
        {
            _dangerAudioSource = gameObject.AddComponent<AudioSource>();
            _dangerAudioSource.playOnAwake = false;
            _dangerAudioSource.loop = false;
            _dangerAudioSource.spatialBlend = 0f;
        }

        _dangerAudioSource.PlayOneShot(_dangerAudioClip);
        _lastDangerAudioTime = Time.unscaledTime;
    }

    void OnValidate()
    {
        _displayMaximumDistance = Mathf.Max(1f, _displayMaximumDistance);
        _dangerAudioCooldown = Mathf.Max(0.1f, _dangerAudioCooldown);
    }
}
