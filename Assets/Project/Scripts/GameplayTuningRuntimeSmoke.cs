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
            float expectedFixedDeltaTime = Time.fixedDeltaTime;

            try
            {
                RuntimeState state = ValidateRuntimeState();
                state.HitStop.Play(0.05f);
                Require(Mathf.Approximately(Time.timeScale, 0f), "HitStop did not set Time.timeScale to zero.");
                Require(GameplaySlowMotion.IsHitStopActive, "GameplaySlowMotion did not enter HitStop state.");

                GameplaySlowMotion.Play(0.5f, 0.12f, 0f, 0f);
            }
            catch (Exception exception)
            {
                Fail(exception);
                yield break;
            }

            yield return new WaitForSecondsRealtime(0.08f);

            try
            {
                Require(!GameplaySlowMotion.IsHitStopActive, "HitStop did not finish after its realtime duration.");
                Require(Mathf.Approximately(Time.timeScale, 0.5f), "Slow-motion requested during HitStop did not start afterwards.");
            }
            catch (Exception exception)
            {
                Fail(exception);
                yield break;
            }

            yield return new WaitForSecondsRealtime(0.15f);

            try
            {
                Require(Mathf.Approximately(Time.timeScale, 1f), "Time.timeScale was not restored after HitStop and slow-motion.");
                Require(Mathf.Approximately(Time.fixedDeltaTime, expectedFixedDeltaTime), "Time.fixedDeltaTime was not restored after HitStop and slow-motion.");
                Debug.Log("GAMEPLAY_TUNING_RUNTIME_SMOKE: PASS");
                ExitEditor(0);
            }
            catch (Exception exception)
            {
                Fail(exception);
            }
        }

        readonly struct RuntimeState
        {
            public RuntimeState(HitStopController hitStop)
            {
                HitStop = hitStop;
            }

            public HitStopController HitStop { get; }
        }

        static RuntimeState ValidateRuntimeState()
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
            GameObject gameManager = GameObject.Find("GameManager");
            HitStopController hitStop = gameManager != null
                ? gameManager.GetComponent<HitStopController>()
                : null;
            GameObject enemyPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Project/Prefabs/Enemy.prefab");
            PreHit preHit = enemyPrefab != null ? enemyPrefab.GetComponent<PreHit>() : null;

            Require(bike != null, "Game scene has no BikeController.");
            Require(boost != null, "Game scene has no BikeBoostStack.");
            Require(shockwave != null, "Game scene has no PlayerShockwaveState.");
            Require(death != null, "Game scene has no PlayerDeathPresentationController.");
            Require(proximity != null, "Runtime HUD has no EnemyProximitySensor.");
            Require(hitStop != null, "GameManager has no HitStopController.");
            Require(preHit != null, "Enemy prefab has no PreHit component.");
            Require(bike.GetComponent<BikeWheelDustController>() != null, "Rear-wheel dust bootstrap did not attach its controller.");

            Require(Mathf.Approximately(bike.MaxSpeed, tuning.Bike.Movement.MaxSpeedKmh), "Bike max speed does not come from gameplay tuning.");
            Require(boost.MaxBoostStack == tuning.Bike.Boost.MaxStack, "Boost stack count does not come from gameplay tuning.");
            Require(Mathf.Approximately(shockwave.RequiredSpeedKmh, tuning.Player.Shockwave.RequiredSpeedKmh), "Shockwave threshold does not come from gameplay tuning.");
            Require(Mathf.Approximately(proximity.CautionDistance, tuning.Enemy.Proximity.CautionDistance), "Enemy caution distance does not come from gameplay tuning.");
            Require(Mathf.Approximately(proximity.DangerDistance, tuning.Enemy.Proximity.DangerDistance), "Enemy danger distance does not come from gameplay tuning.");
            Require(tuning.Enemy.HitStop.Enabled, "Enemy HitStop tuning is disabled.");
            Require(Mathf.Approximately(tuning.Enemy.HitStop.MaxDurationSeconds, 0.2778f), "Enemy HitStop duration was not migrated to gameplay tuning.");
            Require(Mathf.Approximately(tuning.Enemy.HitStop.TriggerDistanceMeters, 10f), "Enemy HitStop distance was not migrated to gameplay tuning.");

            return new RuntimeState(hitStop);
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

        static void Fail(Exception exception)
        {
            GameplaySlowMotion.ResetTimeScale();
            Debug.LogException(exception);
            ExitEditor(1);
        }
    }
}
#endif
