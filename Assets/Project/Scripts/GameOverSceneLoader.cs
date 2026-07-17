using UnityEngine;
using UnityEngine.SceneManagement;

public static class GameOverSceneLoader
{
    static bool isLoading;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics()
    {
        isLoading = false;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void RegisterSceneLoaded()
    {
        SceneManager.sceneLoaded -= HandleSceneLoaded;
        SceneManager.sceneLoaded += HandleSceneLoaded;
    }

    static void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        isLoading = false;
    }

    public static bool TryLoad(string sceneName)
    {
        if (isLoading || string.IsNullOrEmpty(sceneName))
        {
            return false;
        }

        if (GameManager.Instance != null && !GameManager.Instance.TryBeginGameOver())
        {
            return false;
        }

        // ミカより：同時発火でもScene読み込みは一回に寄せる
        isLoading = true;
        PauseManager.ResetPauseState();
        SceneManager.LoadScene(sceneName);
        return true;
    }
}
