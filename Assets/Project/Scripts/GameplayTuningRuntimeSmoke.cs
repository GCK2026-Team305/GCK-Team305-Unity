using System;
using System.Collections;
using UnityEngine;

#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
#endif

#if UNITY_EDITOR
public static class GameplayTuningRuntimeSmoke
{
    const string CommandLineFlag = "-gameplayTuningRuntimeSmoke";

#if UNITY_EDITOR
    public static void RunFromCommandLine()
    {
        EditorSceneManager.OpenScene("Assets/Project/Scenes/Game.unity", OpenSceneMode.Single);
        EditorApplication.EnterPlaymode();
    }
#endif

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void StartWhenRequested()
    {
        if (Array.IndexOf(Environment.GetCommandLineArgs(), CommandLineFlag) < 0)
        {
            return;
        }

        GameObject host = new GameObject("GameplayTuningRuntimeSmoke");
        UnityEngine.Object.DontDestroyOnLoad(host);
        host.AddComponent<Runner>();
    }

    sealed class Runner : MonoBehaviour
    {
        IEnumerator Start()
        {
            yield return null;
            yield return null;

            try
            {
                ValidateRuntimeState();
                Debug.Log("GAMEPLAY_TUNING_RUNTIME_SMOKE: PASS");
                ExitEditor(0);
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
                ExitEditor(1);
            }
        }

        static void ValidateRuntimeState()
        {
            if (!GameplayTuningProvider.TryGet(out GameplayTuning tuning))
            {
                throw new InvalidOperationException("Gameplay tuning could not be loaded at runtime.");
            }

            BikeController bike = UnityEngine.Object.FindFirstObjectByType<BikeController>(
                FindObjectsInactive.Include
            );
            BikeBoostStack boost = UnityEngine.Object.FindFirstObjectByType<BikeBoostStack>(
                FindObjectsInactive.Include
            );
            PlayerShockwaveState shockwave = UnityEngine.Object.FindFirstObjectByType<PlayerShockwaveState>(
                FindObjectsInactive.Include
            );
            PlayerDeathPresentationController death = UnityEngine.Object.FindFirstObjectByType<PlayerDeathPresentationController>(
                FindObjectsInactive.Include
            );
            EnemyProximitySensor proximity = UnityEngine.Object.FindFirstObjectByType<EnemyProximitySensor>(
                FindObjectsInactive.Include
            );

            Require(bike != null, "Game scene has no BikeController.");
            Require(boost != null, "Game scene has no BikeBoostStack.");
            Require(shockwave != null, "Game scene has no PlayerShockwaveState.");
            Require(death != null, "Game scene has no PlayerDeathPresentationController.");
            Require(proximity != null, "Runtime HUD has no EnemyProximitySensor.");
            Require(bike.GetComponent<BikeWheelDustController>() != null, "Rear-wheel dust bootstrap did not attach its controller.");

            Require(Mathf.Approximately(bike.MaxSpeed, tuning.Bike.Movement.MaxSpeedKmh), "Bike max speed does not come from gameplay tuning.");
            Require(boost.MaxBoostStack == tuning.Bike.Boost.MaxStack, "Boost stack count does not come from gameplay tuning.");
            Require(Mathf.Approximately(shockwave.RequiredSpeedKmh, tuning.Player.Shockwave.RequiredSpeedKmh), "Shockwave threshold does not come from gameplay tuning.");
            Require(Mathf.Approximately(proximity.CautionDistance, tuning.Enemy.Proximity.CautionDistance), "Enemy caution distance does not come from gameplay tuning.");
            Require(Mathf.Approximately(proximity.DangerDistance, tuning.Enemy.Proximity.DangerDistance), "Enemy danger distance does not come from gameplay tuning.");
        }

        static void Require(bool condition, string message)
        {
            if (!condition)
            {
                throw new InvalidOperationException(message);
            }
        }

        static void ExitEditor(int exitCode)
        {
#if UNITY_EDITOR
            EditorApplication.Exit(exitCode);
#else
            Application.Quit(exitCode);
#endif
        }
    }
}
#endif
