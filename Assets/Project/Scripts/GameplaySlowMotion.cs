using System.Collections;
using UnityEngine;

public class GameplaySlowMotion : MonoBehaviour
{
    static GameplaySlowMotion instance;
    static Coroutine activeRoutine;
    static int playToken;
    static float defaultFixedDeltaTime = 0.02f;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics()
    {
        instance = null;
        activeRoutine = null;
        playToken = 0;
        defaultFixedDeltaTime = Time.fixedDeltaTime;
    }

    public static void Play(float targetTimeScale, float duration, float fadeIn, float fadeOut)
    {
        if (PauseManager.IsPaused)
        {
            return;
        }

        GameplaySlowMotion runner = EnsureInstance();
        if (runner == null)
        {
            return;
        }

        if (activeRoutine != null)
        {
            runner.StopCoroutine(activeRoutine);
        }

        playToken++;
        activeRoutine = runner.StartCoroutine(runner.PlayRoutine(
            playToken,
            Mathf.Clamp(targetTimeScale, 0.05f, 1f),
            Mathf.Max(0f, duration),
            Mathf.Max(0f, fadeIn),
            Mathf.Max(0f, fadeOut)));
    }

    public static void ResetTimeScale()
    {
        playToken++;

        if (instance != null && activeRoutine != null)
        {
            instance.StopCoroutine(activeRoutine);
            activeRoutine = null;
        }

        Time.timeScale = 1f;
        Time.fixedDeltaTime = defaultFixedDeltaTime;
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

    IEnumerator PlayRoutine(int token, float targetTimeScale, float duration, float fadeIn, float fadeOut)
    {
        float totalFade = fadeIn + fadeOut;
        if (totalFade > duration && totalFade > 0f)
        {
            float scale = duration / totalFade;
            fadeIn *= scale;
            fadeOut *= scale;
        }

        float startScale = Mathf.Approximately(Time.timeScale, 0f) ? 1f : Time.timeScale;
        yield return LerpScale(token, startScale, targetTimeScale, fadeIn);

        float holdDuration = Mathf.Max(0f, duration - fadeIn - fadeOut);
        float holdElapsed = 0f;
        while (token == playToken && holdElapsed < holdDuration)
        {
            if (PauseManager.IsPaused)
            {
                ResetTimeScale();
                yield break;
            }

            holdElapsed += Time.unscaledDeltaTime;
            SetTimeScale(targetTimeScale);
            yield return null;
        }

        yield return LerpScale(token, targetTimeScale, 1f, fadeOut);

        if (token == playToken)
        {
            activeRoutine = null;
            Time.timeScale = 1f;
            Time.fixedDeltaTime = defaultFixedDeltaTime;
        }
    }

    IEnumerator LerpScale(int token, float from, float to, float duration)
    {
        if (duration <= 0f)
        {
            SetTimeScale(to);
            yield break;
        }

        float elapsed = 0f;
        while (token == playToken && elapsed < duration)
        {
            if (PauseManager.IsPaused)
            {
                ResetTimeScale();
                yield break;
            }

            elapsed += Time.unscaledDeltaTime;
            float progress = Mathf.Clamp01(elapsed / duration);
            SetTimeScale(Mathf.Lerp(from, to, progress));
            yield return null;
        }
    }

    static void SetTimeScale(float scale)
    {
        Time.timeScale = scale;
        Time.fixedDeltaTime = defaultFixedDeltaTime * Mathf.Max(0.05f, scale);
    }
}
