using System.Collections;
using UnityEngine;
using UnityEngine.Serialization;

public class SandSmokeFade : MonoBehaviour
{
    [SerializeField, FormerlySerializedAs("canvasGroup")]
    private CanvasGroup _canvasGroup;

    [SerializeField, Min(0.01f), FormerlySerializedAs("defaultDuration")]
    private float _defaultDuration = 1.0f;

    [SerializeField, FormerlySerializedAs("useUnscaledTime")]
    private bool _useUnscaledTime = true;

    private Coroutine _fadeCoroutine;

    private void Awake()
    {
        if (_canvasGroup == null)
        {
            _canvasGroup = GetComponent<CanvasGroup>();
        }

        SetAlphaImmediate(0f);
    }

    public void FadeIn()
    {
        SoundManager.Instance?.PlaySe(SoundCueType.UiMiss);
        StartFade(1f, _defaultDuration);
    }

    public void FadeOut()
    {
        SetAlphaImmediate(1f);
        StartFade(0f, _defaultDuration);
    }

    public void FadeIn(float duration)
    {
        SoundManager.Instance?.PlaySe(SoundCueType.UiMiss);
        StartFade(1f, duration);
    }

    public void FadeOut(float duration)
    {
        SetAlphaImmediate(1f);
        StartFade(0f, duration);
    }

    public void SetAlphaImmediate(float alpha)
    {
        if (_fadeCoroutine != null)
        {
            StopCoroutine(_fadeCoroutine);
            _fadeCoroutine = null;
        }

        ApplyAlpha(Mathf.Clamp01(alpha));
    }

    private void StartFade(float targetAlpha, float duration)
    {
        if (_canvasGroup == null)
        {
            Debug.LogError("CanvasGroupが設定されていません。", this);
            return;
        }

        if (_fadeCoroutine != null)
        {
            StopCoroutine(_fadeCoroutine);
        }

        _fadeCoroutine = StartCoroutine(
            FadeRoutine(targetAlpha, Mathf.Max(0.01f, duration))
        );
    }

    private IEnumerator FadeRoutine(float targetAlpha, float duration)
    {
        float startAlpha = _canvasGroup.alpha;
        float elapsedTime = 0f;

        while (elapsedTime < duration)
        {
            elapsedTime += _useUnscaledTime
                ? Time.unscaledDeltaTime
                : Time.deltaTime;

            float progress = Mathf.Clamp01(elapsedTime / duration);
            float alpha = Mathf.Lerp(startAlpha, targetAlpha, progress);

            ApplyAlpha(alpha);

            yield return null;
        }

        ApplyAlpha(targetAlpha);
        _fadeCoroutine = null;
    }

    private void ApplyAlpha(float alpha)
    {
        _canvasGroup.alpha = alpha;

        bool isVisible = alpha > 0.01f;
        _canvasGroup.blocksRaycasts = isVisible;
        _canvasGroup.interactable = false;
    }
}
