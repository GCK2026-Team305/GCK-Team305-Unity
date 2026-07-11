using UnityEngine;
using UnityEngine.SceneManagement;

public sealed class CombatHudRuntime : MonoBehaviour
{
    static bool _hasMissingPrefabBeenLogged;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void RegisterSceneLoaded()
    {
        _hasMissingPrefabBeenLogged = false;
        SceneManager.sceneLoaded -= HandleSceneLoaded;
        SceneManager.sceneLoaded += HandleSceneLoaded;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void CreateAfterFirstSceneLoad()
    {
        EnsureHud();
    }

    static void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        EnsureHud();
    }

    static void EnsureHud()
    {
        BikeController bikeController = FindFirstObjectByType<BikeController>();
        PlayerShockwaveState shockwaveState = FindFirstObjectByType<PlayerShockwaveState>();
        BikeBoostStack boostStack = FindFirstObjectByType<BikeBoostStack>();
        Transform playerTransform = ResolvePlayerTransform(bikeController, shockwaveState);
        if (playerTransform == null)
        {
            return;
        }

        GameplayHudView gameplayHudView = FindFirstObjectByType<GameplayHudView>(
            FindObjectsInactive.Include
        );
        if (gameplayHudView == null)
        {
            GameplayHudView gameplayHudPrefab = Resources.Load<GameplayHudView>(
                GameplayHudView.RESOURCE_PATH
            );
            if (gameplayHudPrefab == null)
            {
                if (!_hasMissingPrefabBeenLogged)
                {
                    Debug.LogError(
                        $"CombatHudRuntime: missing Resources/{GameplayHudView.RESOURCE_PATH}.prefab. " +
                        "The gameplay HUD cannot be created."
                    );
                    _hasMissingPrefabBeenLogged = true;
                }

                return;
            }

            gameplayHudView = Instantiate(gameplayHudPrefab);
            gameplayHudView.name = "GameplayHud";
        }

        DisableLegacyBoostUi();
        gameplayHudView.Bind(bikeController, shockwaveState, boostStack, playerTransform);
    }

    static Transform ResolvePlayerTransform(
        BikeController bikeController,
        PlayerShockwaveState shockwaveState
    )
    {
        if (shockwaveState != null)
        {
            return shockwaveState.transform;
        }

        return bikeController != null ? bikeController.transform : null;
    }

    static void DisableLegacyBoostUi()
    {
        BoostUIManager[] legacyManagers = FindObjectsByType<BoostUIManager>(
            FindObjectsInactive.Include,
            FindObjectsSortMode.None
        );

        for (int i = 0; i < legacyManagers.Length; i++)
        {
            BoostUIManager manager = legacyManagers[i];
            if (manager != null && manager.gameObject.activeSelf)
            {
                manager.gameObject.SetActive(false);
            }
        }
    }
}
