using System.Collections;
using UnityEngine;
using static HitStopController;

public sealed class GameplaySlowMotion : MonoBehaviour
{
    struct SlowMotionRequest
    {
        public float TargetTimeScale;
        public float Duration;
        public float FadeIn;
        public float FadeOut;
    }

    static GameplaySlowMotion instance;
    static Coroutine slowMotionRoutine;
    static Coroutine hitStopRoutine;
    static int slowMotionToken;
    static int hitStopToken;
    static float defaultFixedDeltaTime = 0.02f;
    static bool isHitStopActive;
    static bool hasPendingSlowMotion;
    static SlowMotionRequest pendingSlowMotion;

    public static bool IsHitStopActive => isHitStopActive;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics()
    {
        instance = null;
        slowMotionRoutine = null;
        hitStopRoutine = null;
        slowMotionToken = 0;
        hitStopToken = 0;
        defaultFixedDeltaTime = Time.fixedDeltaTime;
        isHitStopActive = false;
        hasPendingSlowMotion = false;
        pendingSlowMotion = default;
    }

    public static void Play(float targetTimeScale, float duration, float fadeIn, float fadeOut)
    {
        if (PauseManager.IsPaused)
        {
            return;
        }

        SlowMotionRequest request = new SlowMotionRequest
        {
            TargetTimeScale = Mathf.Clamp(targetTimeScale, 0.05f, 1f),
            Duration = Mathf.Max(0f, duration),
            FadeIn = Mathf.Max(0f, fadeIn),
            FadeOut = Mathf.Max(0f, fadeOut)
        };

        if (isHitStopActive)
        {
            pendingSlowMotion = request;
            hasPendingSlowMotion = true;
            return;
        }

        GameplaySlowMotion runner = EnsureInstance();
        if (runner != null)
        {
            StartSlowMotion(runner, request);
        }
    }

    public static void PlayHitStop(float durationSeconds, float timeScale)
    {
        if (PauseManager.IsPaused || durationSeconds <= 0f)
        {
            return;
        }

        GameplaySlowMotion runner = EnsureInstance();
        if (runner == null)
        {
            return;
        }

        CancelSlowMotion(runner);

        hitStopToken++;
        if (hitStopRoutine != null)
        {
            runner.StopCoroutine(hitStopRoutine);
        }

        isHitStopActive = true;
        SetTimeScale(timeScale);
        
        hitStopRoutine = runner.StartCoroutine(runner.PlayHitStopRoutine(
            hitStopToken,
            Mathf.Max(0f, durationSeconds),timeScale));
    }

    public static void ResetTimeScale()
    {
        slowMotionToken++;
        hitStopToken++;

        if (instance != null)
        {
            if (slowMotionRoutine != null)
            {
                instance.StopCoroutine(slowMotionRoutine);
            }

            if (hitStopRoutine != null)
            {
                instance.StopCoroutine(hitStopRoutine);
            }
        }

        slowMotionRoutine = null;
        hitStopRoutine = null;
        isHitStopActive = false;
        hasPendingSlowMotion = false;
        pendingSlowMotion = default;
        RestoreNormalTimeScale();
    }

    static GameplaySlowMotion EnsureInstance()
    {
        if (instance != null)
        {
            return instance;
        }

        GameObject runnerObject = new GameObject("GameplaySlowMotion", typeof(GameplaySlowMotion));
        instance = runnerObject.GetComponent<GameplaySlowMotion>();
        return instance;
    }

    static void StartSlowMotion(GameplaySlowMotion runner, SlowMotionRequest request)
    {
        CancelSlowMotion(runner);
        slowMotionToken++;
        slowMotionRoutine = runner.StartCoroutine(runner.PlaySlowMotionRoutine(slowMotionToken, request));
    }

    static void CancelSlowMotion(GameplaySlowMotion runner)
    {
        slowMotionToken++;
        if (slowMotionRoutine != null)
        {
            runner.StopCoroutine(slowMotionRoutine);
            slowMotionRoutine = null;
        }
    }

    IEnumerator PlayHitStopRoutine(int token, float durationSeconds, float timeScale)
    {
        float elapsed = 0f;
        while (token == hitStopToken && elapsed < durationSeconds)
        {
            if (PauseManager.IsPaused)
            {
                CancelForObservedPause();
                yield break;
            }

            SetTimeScale(timeScale);
            elapsed += Time.unscaledDeltaTime;
            yield return null;
        }

        if (token != hitStopToken)
        {
            yield break;
        }

        hitStopRoutine = null;
        isHitStopActive = false;

        if (PauseManager.IsPaused)
        {
            CancelForObservedPause();
            yield break;
        }

        if (hasPendingSlowMotion)
        {
            SlowMotionRequest request = pendingSlowMotion;
            hasPendingSlowMotion = false;
            pendingSlowMotion = default;
            StartSlowMotion(this, request);
            yield break;
        }

        RestoreNormalTimeScale();
    }

    IEnumerator PlaySlowMotionRoutine(int token, SlowMotionRequest request)
    {
        float fadeIn = request.FadeIn;
        float fadeOut = request.FadeOut;
        float totalFade = fadeIn + fadeOut;
        if (totalFade > request.Duration && totalFade > 0f)
        {
            float scale = request.Duration / totalFade;
            fadeIn *= scale;
            fadeOut *= scale;
        }

        float startScale = Mathf.Approximately(Time.timeScale, 0f) ? 1f : Time.timeScale;
        yield return LerpScale(token, startScale, request.TargetTimeScale, fadeIn);
        if (!CanContinueSlowMotion(token))
        {
            yield break;
        }

        float holdDuration = Mathf.Max(0f, request.Duration - fadeIn - fadeOut);
        float holdElapsed = 0f;
        while (CanContinueSlowMotion(token) && holdElapsed < holdDuration)
        {
            holdElapsed += Time.unscaledDeltaTime;
            SetTimeScale(request.TargetTimeScale);
            yield return null;
        }

        if (!CanContinueSlowMotion(token))
        {
            yield break;
        }

        yield return LerpScale(token, request.TargetTimeScale, 1f, fadeOut);
        if (!CanContinueSlowMotion(token))
        {
            yield break;
        }

        slowMotionRoutine = null;
        RestoreNormalTimeScale();
    }

    IEnumerator LerpScale(int token, float from, float to, float duration)
    {
        if (duration <= 0f)
        {
            SetTimeScale(to);
            yield break;
        }

        float elapsed = 0f;
        while (CanContinueSlowMotion(token) && elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float progress = Mathf.Clamp01(elapsed / duration);
            SetTimeScale(Mathf.Lerp(from, to, progress));
            yield return null;
        }
    }

    static bool CanContinueSlowMotion(int token)
    {
        if (PauseManager.IsPaused)
        {
            CancelForObservedPause();
            return false;
        }

        return token == slowMotionToken && !isHitStopActive;
    }

    static void CancelForObservedPause()
    {
        slowMotionToken++;
        hitStopToken++;
        slowMotionRoutine = null;
        hitStopRoutine = null;
        isHitStopActive = false;
        hasPendingSlowMotion = false;
        pendingSlowMotion = default;
        Time.timeScale = 0f;
        Time.fixedDeltaTime = defaultFixedDeltaTime;
    }

    static void SetTimeScale(float scale)
    {
        Time.timeScale = scale;
        Time.fixedDeltaTime = scale <= 0f
            ? defaultFixedDeltaTime
            : defaultFixedDeltaTime * Mathf.Max(0.05f, scale);
    }

    static void RestoreNormalTimeScale()
    {
        Time.timeScale = 1f;
        Time.fixedDeltaTime = defaultFixedDeltaTime;
    }

    void OnDestroy()
    {
        if (instance != this)
        {
            return;
        }

        slowMotionToken++;
        hitStopToken++;
        instance = null;
        slowMotionRoutine = null;
        hitStopRoutine = null;
        isHitStopActive = false;
        hasPendingSlowMotion = false;
        pendingSlowMotion = default;

        if (!PauseManager.IsPaused)
        {
            RestoreNormalTimeScale();
        }
    }
}
