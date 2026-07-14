using System.Collections;
using UnityEngine;

[DisallowMultipleComponent]
public sealed class GameplayHudView : MonoBehaviour
{
    public const string RESOURCE_PATH = "UI/gameplay_hud";

    const float FADE_IN_DURATION = 0.35f;
    const float FADE_OUT_DURATION = 0.20f;

    [SerializeField] CanvasGroup _canvasGroup;
    [SerializeField] SpeedUI _speedUI;
    [SerializeField] EnemySensorUI _enemySensorUI;
    [SerializeField] BoostGaugeUI _boostGaugeUI;
    [SerializeField] EnemyProximitySensor _enemyProximitySensor;

    public bool IsConfigured =>
        _canvasGroup != null &&
        _speedUI != null &&
        _enemySensorUI != null &&
        _boostGaugeUI != null &&
        _enemyProximitySensor != null;

    Coroutine _visibilityRoutine;

    void Awake()
    {
        ResolveCanvasGroup();
        SetVisibilityImmediate(0f);
    }

    public void Show()
    {
        StartVisibilityFade(1f, FADE_IN_DURATION);
    }

    public void Hide()
    {
        StartVisibilityFade(0f, FADE_OUT_DURATION);
    }

    public void Bind(
        BikeController bikeController,
        PlayerShockwaveState shockwaveState,
        BikeBoostStack boostStack,
        Transform playerTransform
    )
    {
        if (!IsConfigured)
        {
            Debug.LogError("GameplayHudView: required prefab references are missing.", this);
            return;
        }

        _enemyProximitySensor.SetPlayer(playerTransform);
        _speedUI.SetController(bikeController);
        _speedUI.SetShockwaveState(shockwaveState);
        _enemySensorUI.SetSensor(_enemyProximitySensor);
        _enemySensorUI.SetShockwaveState(shockwaveState);
        _boostGaugeUI.SetBoostStack(boostStack);
    }

    void StartVisibilityFade(float targetAlpha, float duration)
    {
        ResolveCanvasGroup();
        if (_canvasGroup == null)
        {
            return;
        }

        if (_visibilityRoutine != null)
        {
            StopCoroutine(_visibilityRoutine);
        }

        _visibilityRoutine = StartCoroutine(FadeVisibility(targetAlpha, duration));
    }

    IEnumerator FadeVisibility(float targetAlpha, float duration)
    {
        float startAlpha = _canvasGroup.alpha;
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float progress = Mathf.Clamp01(elapsed / duration);
            float easedProgress = 1f - Mathf.Pow(1f - progress, 3f);
            _canvasGroup.alpha = Mathf.LerpUnclamped(startAlpha, targetAlpha, easedProgress);
            yield return null;
        }

        _canvasGroup.alpha = targetAlpha;
        _visibilityRoutine = null;
    }

    void SetVisibilityImmediate(float alpha)
    {
        if (_canvasGroup == null)
        {
            return;
        }

        _canvasGroup.alpha = alpha;
        _canvasGroup.interactable = false;
        _canvasGroup.blocksRaycasts = false;
    }

    void ResolveCanvasGroup()
    {
        if (_canvasGroup == null)
        {
            _canvasGroup = GetComponent<CanvasGroup>();
        }
    }

    void OnValidate()
    {
        ResolveCanvasGroup();

        if (_speedUI == null)
        {
            _speedUI = GetComponentInChildren<SpeedUI>(true);
        }

        if (_enemySensorUI == null)
        {
            _enemySensorUI = GetComponentInChildren<EnemySensorUI>(true);
        }

        if (_boostGaugeUI == null)
        {
            _boostGaugeUI = GetComponentInChildren<BoostGaugeUI>(true);
        }

        if (_enemyProximitySensor == null)
        {
            _enemyProximitySensor = GetComponent<EnemyProximitySensor>();
        }
    }
}
