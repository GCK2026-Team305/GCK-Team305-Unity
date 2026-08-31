using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
#endif

#if UNITY_EDITOR
public static class GameplayTuningRuntimeSmoke
{
    const string COMMAND_LINE_FLAG = "-gameplayTuningRuntimeSmoke";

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
        if (Array.IndexOf(Environment.GetCommandLineArgs(), COMMAND_LINE_FLAG) < 0)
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
                GameplaySlowMotion.ResetTimeScale();
                ValidateEnemyGroupSlowMotionState();

                AnimationCurve testCurve = AnimationCurve.Constant(0f, 1f, 1f);
                GameplaySlowMotion.Play(0.5f, 0.5f, 0f, 0f);
                Require(
                    GameplaySlowMotion.TryPlayGoalClear(0.4f, 2f, testCurve),
                    "Goal clear slow-motion request was rejected.");
                Require(GameplaySlowMotion.IsGoalClearActive, "Goal clear slow motion did not become active.");

                GameplaySlowMotion.Play(0.2f, 0.5f, 0f, 0f);
                GameplaySlowMotion.PlayHitStop(0.1f, 0f);
            }
            catch (Exception exception)
            {
                Fail(exception);
                yield break;
            }

            yield return new WaitForSecondsRealtime(0.04f);

            try
            {
                Require(GameplaySlowMotion.IsGoalClearActive, "Enemy slow motion or HitStop interrupted goal clear slow motion.");
                Require(Mathf.Approximately(Time.timeScale, 0.4f), "Goal clear slow motion lost its configured Time.timeScale.");

                GameplaySlowMotion.ResetTimeScale();
                Require(!GameplaySlowMotion.IsGoalClearActive, "Goal clear slow motion stayed active after skip/reset.");
                Require(Mathf.Approximately(Time.timeScale, 1f), "Goal clear skip/reset did not restore Time.timeScale.");
                Require(Mathf.Approximately(Time.fixedDeltaTime, expectedFixedDeltaTime), "Goal clear skip/reset did not restore Time.fixedDeltaTime.");

                Require(
                    GameplaySlowMotion.TryPlayGoalClear(0.4f, 2f, AnimationCurve.Constant(0f, 1f, 1f)),
                    "Goal clear slow-motion request was rejected before transition reset.");
                PauseManager.ResetPauseState();
                Require(!GameplaySlowMotion.IsGoalClearActive, "Scene transition reset left goal clear slow motion active.");
                Require(Mathf.Approximately(Time.timeScale, 1f), "Scene transition reset did not restore Time.timeScale.");
                Require(Mathf.Approximately(Time.fixedDeltaTime, expectedFixedDeltaTime), "Scene transition reset did not restore Time.fixedDeltaTime.");

                Require(
                    GameplaySlowMotion.TryPlayGoalClear(0.4f, 0.06f, AnimationCurve.Constant(0f, 1f, 1f)),
                    "Goal clear slow-motion request was rejected before the completion check.");
            }
            catch (Exception exception)
            {
                Fail(exception);
                yield break;
            }

            yield return new WaitForSecondsRealtime(0.2f);
            yield return null;

            try
            {
                Require(!GameplaySlowMotion.IsGoalClearActive, "Goal clear slow motion did not finish after its realtime duration.");
                Require(Mathf.Approximately(Time.timeScale, 1f), "Goal clear completion did not restore Time.timeScale.");
                Require(Mathf.Approximately(Time.fixedDeltaTime, expectedFixedDeltaTime), "Goal clear completion did not restore Time.fixedDeltaTime.");
                Debug.Log("ISSUE_148_214_RUNTIME_SMOKE: PASS");
            }
            catch (Exception exception)
            {
                Fail(exception);
                yield break;
            }

            RuntimeState state;
            try
            {
                state = ValidateRuntimeState();
            }
            catch (Exception exception)
            {
                Fail(exception);
                yield break;
            }

            if (state.IsHitStopEnabled)
            {
                try
                {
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
            }
            else
            {
                Debug.Log("GAMEPLAY_TUNING_RUNTIME_SMOKE: HitStop overlap checks skipped because Enemy/HitStop is disabled in gameplay tuning.");
            }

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
            public RuntimeState(HitStopController hitStop, bool isHitStopEnabled)
            {
                HitStop = hitStop;
                IsHitStopEnabled = isHitStopEnabled;
            }

            public HitStopController HitStop { get; }
            public bool IsHitStopEnabled { get; }
        }

        static void ValidateEnemyGroupSlowMotionState()
        {
            GameObject firstGroup = new GameObject("EnemyGroupSlowMotionStateSmoke1");
            GameObject secondGroup = new GameObject("EnemyGroupSlowMotionStateSmoke2");

            try
            {
                EnemyGroupSlowMotionState firstState =
                    firstGroup.AddComponent<EnemyGroupSlowMotionState>();
                EnemyGroupSlowMotionState secondState =
                    secondGroup.AddComponent<EnemyGroupSlowMotionState>();

                Require(firstState.TryBeginSlowMotion(), "The first enemy in a group could not start slow motion.");
                Require(!firstState.TryBeginSlowMotion(), "A second enemy in the same group restarted slow motion.");
                Require(secondState.TryBeginSlowMotion(), "A separate enemy group did not receive an independent slow-motion state.");
            }
            finally
            {
                UnityEngine.Object.Destroy(firstGroup);
                UnityEngine.Object.Destroy(secondGroup);
            }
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
            BikeExhaustFlameController exhaust = UnityEngine.Object.FindFirstObjectByType<BikeExhaustFlameController>(
                FindObjectsInactive.Include
            );
            PlayerShockwaveState shockwave = UnityEngine.Object.FindFirstObjectByType<PlayerShockwaveState>(
                FindObjectsInactive.Include
            );
            PlayerDeathPresentationController death = UnityEngine.Object.FindFirstObjectByType<PlayerDeathPresentationController>(
                FindObjectsInactive.Include
            );
            BikeBreakApartPresentation bikeBreakApart = UnityEngine.Object.FindFirstObjectByType<BikeBreakApartPresentation>(
                FindObjectsInactive.Include
            );
            EnemyProximitySensor proximity = UnityEngine.Object.FindFirstObjectByType<EnemyProximitySensor>(
                FindObjectsInactive.Include
            );
            GameObject gameManager = GameObject.Find("GameManager");
            GameObject lowerNitroMarker = GameObject.Find("NitroEffect");
            GameObject upperNitroMarker = GameObject.Find("NitroEffect.1");
            Transform bikeVisualRoot = bike != null ? bike.transform.Find("Mesh") : null;
            HitStopController hitStop = gameManager != null
                ? gameManager.GetComponent<HitStopController>()
                : null;
            GameObject enemyPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Project/Prefabs/Enemy.prefab");
            PreHit preHit = enemyPrefab != null ? enemyPrefab.GetComponent<PreHit>() : null;

            Require(bike != null, "Game scene has no BikeController.");
            Require(boost != null, "Game scene has no BikeBoostStack.");
            Require(exhaust != null, "Game scene has no BikeExhaustFlameController.");
            Require(shockwave != null, "Game scene has no PlayerShockwaveState.");
            Require(death != null, "Game scene has no PlayerDeathPresentationController.");
            Require(bikeBreakApart != null, "Game scene has no BikeBreakApartPresentation.");
            Require(bikeBreakApart.SourcePieceCount >= 2, "Bike breakup source has fewer than two active mesh parts.");
            Require(death.HasGameOverSprites, "Death presentation is missing one or both Game Over sprites.");
            Require(proximity != null, "Runtime HUD has no EnemyProximitySensor.");
            Require(hitStop != null, "GameManager has no HitStopController.");
            Require(preHit != null, "Enemy prefab has no PreHit component.");
            Require(tuning.GoalSlowMotion != null, "Gameplay tuning has no Goal Slow Motion settings.");
            Require(tuning.GoalSlowMotion.IsEnabled, "Goal clear slow motion is disabled in gameplay tuning.");
            Require(tuning.GoalSlowMotion.DurationSeconds > 0f, "Goal clear slow-motion duration must be positive.");
            Require(
                tuning.GoalSlowMotion.IntensityCurve != null &&
                tuning.GoalSlowMotion.IntensityCurve.length >= 2,
                "Goal clear slow-motion intensity curve is missing.");
            Require(bike.GetComponent<BikeWheelDustController>() != null, "Rear-wheel dust bootstrap did not attach its controller.");
            Require(exhaust.EffectRootCount == 2, "Bike exhaust flame must bind exactly two effect roots.");
            Require(exhaust.ParticleSystemCount >= 2, "Bike exhaust flame effects contain fewer than two ParticleSystems.");
            Require(!exhaust.IsEmitting, "Bike exhaust flame is emitting before the game starts.");
            Require(bikeVisualRoot != null, "Bike visual root 'Mesh' is missing.");
            ValidateNitroMarker(lowerNitroMarker, bike, bikeVisualRoot, "lower");
            ValidateNitroMarker(upperNitroMarker, bike, bikeVisualRoot, "upper");
            ValidateNitroLeanInheritance(lowerNitroMarker, upperNitroMarker, bikeVisualRoot);

            Require(Mathf.Approximately(bike.MaxSpeed, tuning.Bike.Movement.MaxSpeedKmh), "Bike max speed does not come from gameplay tuning.");
            Require(boost.MaxBoostStack == tuning.Bike.Boost.MaxStack, "Boost stack count does not come from gameplay tuning.");
            Require(Mathf.Approximately(tuning.Bike.Exhaust.StartSpeedMps, 1.5f), "Bike exhaust start speed was not migrated to gameplay tuning.");
            Require(Mathf.Approximately(tuning.Bike.Exhaust.FullIntensitySpeedMps, 35f), "Bike exhaust full-intensity speed was not migrated to gameplay tuning.");
            Require(Mathf.Approximately(tuning.Bike.Exhaust.InvincibleEmissionMultiplier, 2f), "Bike exhaust invincible emission multiplier was not migrated to gameplay tuning.");
            Require(Mathf.Approximately(tuning.Bike.Exhaust.InvincibleThicknessMultiplier, 1.2f), "Bike exhaust invincible thickness multiplier was not migrated to gameplay tuning.");
            Require(Mathf.Approximately(tuning.Bike.Exhaust.InvincibleLengthMultiplier, 1.4f), "Bike exhaust invincible length multiplier was not migrated to gameplay tuning.");
            Require(Mathf.Approximately(shockwave.RequiredSpeedKmh, tuning.Player.Shockwave.RequiredSpeedKmh), "Shockwave threshold does not come from gameplay tuning.");
            Require(Mathf.Approximately(proximity.CautionDistance, tuning.Enemy.Proximity.CautionDistance), "Enemy caution distance does not come from gameplay tuning.");
            Require(Mathf.Approximately(proximity.DangerDistance, tuning.Enemy.Proximity.DangerDistance), "Enemy danger distance does not come from gameplay tuning.");
            ValidateBikeBreakup(bike, bikeBreakApart, tuning.Player.Death);
            ValidateDeathGameOverUi(death, bike);
            return new RuntimeState(hitStop, tuning.Enemy.HitStop.Enabled);
        }

        static void ValidateBikeBreakup(
            BikeController bike,
            BikeBreakApartPresentation bikeBreakApart,
            GameplayTuning.PlayerDeathTuning deathTuning)
        {
            bike.enabled = false;
            Rigidbody sourceBody = bike.GetComponent<Rigidbody>();
            Transform focusTarget = bikeBreakApart.BreakApart(sourceBody, deathTuning);

            Require(bikeBreakApart.IsBroken, "Bike breakup did not enter the broken state.");
            Require(bikeBreakApart.DetachedPieceCount >= 2, "Bike breakup detached fewer than two pieces.");
            Require(focusTarget != null && focusTarget == bikeBreakApart.FocusTarget, "Bike breakup did not return its camera focus target.");
            Require(focusTarget.parent == null, "Bike breakup camera target is still parented to the intact bike.");
            Require(focusTarget.GetComponent<Rigidbody>() != null, "Bike breakup camera target has no independent Rigidbody.");
            Collider sourceCollider = sourceBody != null ? sourceBody.GetComponent<Collider>() : null;
            Require(sourceCollider == null || !sourceCollider.enabled, "Bike breakup left the intact bike collider enabled around detached pieces.");
        }

        static void ValidateDeathGameOverUi(PlayerDeathPresentationController death, BikeController bike)
        {
            Require(
                death.TryPlay(DeathCauseType.ZeroSpeed, "GameOver", bike.transform.position),
                "Death presentation refused to start its Game Over sequence.");

            GameObject gameWordObject = GameObject.Find("GameOverGame");
            GameObject overWordObject = GameObject.Find("GameOverOver");
            Image gameWord = gameWordObject != null ? gameWordObject.GetComponent<Image>() : null;
            Image overWord = overWordObject != null ? overWordObject.GetComponent<Image>() : null;

            Require(gameWord != null && gameWord.sprite != null, "Death presentation did not create the Game word sprite.");
            Require(overWord != null && overWord.sprite != null, "Death presentation did not create the Over word sprite.");
            Require(GameObject.Find("GameOverFallbackText") == null, "Death presentation unexpectedly used its text fallback.");
            Require(GameObject.Find("DeathReasonText") == null, "Legacy death-reason text is still present.");
        }

        static void ValidateNitroMarker(GameObject marker, BikeController bike, Transform bikeVisualRoot, string label)
        {
            Require(marker != null, $"Bike exhaust {label} NitroEffect marker is missing.");

            Renderer markerRenderer = marker.GetComponent<Renderer>();
            Collider markerCollider = marker.GetComponent<Collider>();
            ParticleSystem particleSystem = marker.GetComponentInChildren<ParticleSystem>(true);

            Require(markerRenderer != null && !markerRenderer.enabled, $"Bike exhaust {label} marker renderer must be disabled.");
            Require(markerCollider != null && !markerCollider.enabled, $"Bike exhaust {label} marker collider must be disabled.");
            Require(marker.transform.parent == bikeVisualRoot, $"Bike exhaust {label} marker does not inherit the bike visual lean.");
            Require(particleSystem != null, $"Bike exhaust {label} marker has no child ParticleSystem.");
            Require(particleSystem.transform.parent == marker.transform, $"Bike exhaust {label} ParticleSystem is not attached directly to its marker.");
            Require(particleSystem.main.scalingMode == ParticleSystemScalingMode.Hierarchy, $"Bike exhaust {label} ParticleSystem does not inherit its marker size.");
            Require(particleSystem.main.simulationSpace == ParticleSystemSimulationSpace.Local, $"Bike exhaust {label} particles do not follow the leaning visual root.");
            Require(Vector3.Dot(particleSystem.transform.forward, -bike.transform.forward) > 0.99f, $"Bike exhaust {label} ParticleSystem is not aimed behind the bike.");
        }

        static void ValidateNitroLeanInheritance(GameObject lowerMarker, GameObject upperMarker, Transform bikeVisualRoot)
        {
            const float TEST_LEAN_DEGREES = 10f;
            Quaternion originalRotation = bikeVisualRoot.localRotation;
            Vector3 lowerPositionBeforeLean = lowerMarker.transform.position;
            Vector3 upperPositionBeforeLean = upperMarker.transform.position;
            Transform lowerEffect = lowerMarker.GetComponentInChildren<ParticleSystem>(true).transform;
            Vector3 lowerEffectUpBeforeLean = lowerEffect.up;

            try
            {
                bikeVisualRoot.localRotation = originalRotation * Quaternion.Euler(0f, 0f, TEST_LEAN_DEGREES);

                Require((lowerMarker.transform.position - lowerPositionBeforeLean).sqrMagnitude > 0.0001f, "Bike exhaust lower marker did not move with visual lean.");
                Require((upperMarker.transform.position - upperPositionBeforeLean).sqrMagnitude > 0.0001f, "Bike exhaust upper marker did not move with visual lean.");
                Require(Vector3.Angle(lowerEffectUpBeforeLean, lowerEffect.up) > TEST_LEAN_DEGREES * 0.9f, "Bike exhaust particles did not rotate with visual lean.");
            }
            finally
            {
                bikeVisualRoot.localRotation = originalRotation;
            }
        }

        static void Require(bool isConditionMet, string message)
        {
            if (!isConditionMet)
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
