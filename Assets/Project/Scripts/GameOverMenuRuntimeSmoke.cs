#if UNITY_EDITOR
using System;
using System.Collections;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
using UnityEngine.InputSystem.UI;
#endif
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public static class GameOverMenuRuntimeSmoke
{
    const string COMMAND_LINE_FLAG = "-gameOverMenuRuntimeSmoke";
    const string GAME_OVER_SCENE_PATH = "Assets/Project/Scenes/GameOver.unity";
    const string GAME_OVER_SCENE_NAME = "GameOver";
    const string GAME_SCENE_NAME = "Game";
    const string RESULT_SCENE_NAME = "ResultScene";
    const string STAGE_SELECT_SCENE_NAME = "StageSelectScene";
    const string TITLE_SCENE_NAME = "TitleScene";
    const float SCENE_LOAD_TIMEOUT = 20f;

    static bool _isRunning;

    public static void RunFromCommandLine()
    {
        EditorSceneManager.OpenScene(GAME_OVER_SCENE_PATH, OpenSceneMode.Single);
        EditorApplication.EnterPlaymode();
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics()
    {
        _isRunning = false;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void StartWhenRequested()
    {
        if (_isRunning || Array.IndexOf(Environment.GetCommandLineArgs(), COMMAND_LINE_FLAG) < 0)
        {
            return;
        }

        _isRunning = true;
        GameObject hostObject = new GameObject("GameOverMenuRuntimeSmoke");
        UnityEngine.Object.DontDestroyOnLoad(hostObject);
        hostObject.AddComponent<Runner>();
    }

    sealed class Runner : MonoBehaviour
    {
        bool _isTrackingSceneLoads;
        int _trackedSingleSceneLoadCount;
        string _lastTrackedSceneName;

        void OnEnable()
        {
            SceneManager.sceneLoaded += HandleSceneLoaded;
        }

        void OnDisable()
        {
            SceneManager.sceneLoaded -= HandleSceneLoaded;
        }

        IEnumerator Start()
        {
            yield return null;
            yield return null;

            try
            {
                GameOverMenuView menuView = ValidateMenuState("initial load");
                GameOverMenu menu = GetMenuController("initial load");
                BeginSceneLoadTracking();
                SubmitRestart(menuView);
                menu.Restart();
                menu.OpenStageSelect();
                menu.Quit();
            }
            catch (Exception exception)
            {
                Fail(exception);
                yield break;
            }

            yield return WaitForScene(GAME_SCENE_NAME);
            try
            {
                ValidateTrackedSceneLoad(GAME_SCENE_NAME, "Restart");
            }
            catch (Exception exception)
            {
                Fail(exception);
                yield break;
            }

            yield return null;
            yield return null;

            try
            {
                StartResultGuardScenario();
            }
            catch (Exception exception)
            {
                Fail(exception);
                yield break;
            }

            yield return WaitForSceneLoaded(RESULT_SCENE_NAME);
            yield return null;
            yield return null;

            try
            {
                ValidateResultGuardScenario();
                SceneManager.LoadScene(GAME_SCENE_NAME);
            }
            catch (Exception exception)
            {
                Fail(exception);
                yield break;
            }

            yield return WaitForScene(GAME_SCENE_NAME);
            yield return null;
            yield return null;

            try
            {
                ValidateGameplayInputReset();
                StartDeathPresentation();
                ValidateGameOverWins();
            }
            catch (Exception exception)
            {
                Fail(exception);
                yield break;
            }

            yield return WaitForScene(GAME_OVER_SCENE_NAME);
            yield return null;
            yield return null;

            try
            {
                Require(IsExpectedSceneActive(GAME_OVER_SCENE_NAME), "Game Over scene did not reopen.");
                Require(
                    SoundManager.Instance != null &&
                    SoundManager.Instance.ActiveBgmCue == SoundCueType.BgmGameOver,
                    "Game Over BGM did not continue into the Game Over scene."
                );
                GameOverMenuView reopenedMenuView = ValidateMenuState("reopened scene");
                GameOverMenu reopenedMenu = GetMenuController("reopened scene");
                BeginSceneLoadTracking();
                SubmitStageSelect(reopenedMenuView);
                reopenedMenu.OpenStageSelect();
                reopenedMenu.Quit();
                reopenedMenu.Restart();
            }
            catch (Exception exception)
            {
                Fail(exception);
                yield break;
            }

            yield return WaitForScene(STAGE_SELECT_SCENE_NAME);
            try
            {
                ValidateTrackedSceneLoad(STAGE_SELECT_SCENE_NAME, "Stage Select");
                SceneManager.LoadScene(GAME_OVER_SCENE_NAME);
            }
            catch (Exception exception)
            {
                Fail(exception);
                yield break;
            }

            yield return WaitForScene(GAME_OVER_SCENE_NAME);
            yield return null;
            yield return null;

            try
            {
                GameOverMenuView finalMenuView = ValidateMenuState("second reopened scene");
                GameOverMenu finalMenu = GetMenuController("second reopened scene");
                BeginSceneLoadTracking();
                SubmitQuit(finalMenuView);
                finalMenu.Quit();
                finalMenu.Restart();
                finalMenu.OpenStageSelect();
            }
            catch (Exception exception)
            {
                Fail(exception);
                yield break;
            }

            yield return WaitForScene(TITLE_SCENE_NAME);
            try
            {
                ValidateTrackedSceneLoad(TITLE_SCENE_NAME, "Quit");
                Debug.Log("GAME_OVER_MENU_RUNTIME_SMOKE: PASS");
                ExitEditor(0);
            }
            catch (Exception exception)
            {
                Fail(exception);
            }
        }

        void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (!_isTrackingSceneLoads || mode != LoadSceneMode.Single)
            {
                return;
            }

            _trackedSingleSceneLoadCount++;
            _lastTrackedSceneName = scene.name;
        }

        void BeginSceneLoadTracking()
        {
            _trackedSingleSceneLoadCount = 0;
            _lastTrackedSceneName = null;
            _isTrackingSceneLoads = true;
        }

        void ValidateTrackedSceneLoad(string expectedSceneName, string actionName)
        {
            _isTrackingSceneLoads = false;
            Require(
                IsExpectedSceneActive(expectedSceneName),
                $"{actionName} did not load the {expectedSceneName} scene."
            );
            Require(
                _trackedSingleSceneLoadCount == 1 && _lastTrackedSceneName == expectedSceneName,
                $"{actionName} loaded {_trackedSingleSceneLoadCount} single scenes; " +
                $"last destination was {_lastTrackedSceneName ?? "<none>"}."
            );
        }

        static IEnumerator WaitForScene(string sceneName)
        {
            float elapsed = 0f;
            while (!IsExpectedSceneActive(sceneName) && elapsed < SCENE_LOAD_TIMEOUT)
            {
                elapsed += Time.unscaledDeltaTime;
                yield return null;
            }
        }

        static IEnumerator WaitForSceneLoaded(string sceneName)
        {
            float elapsed = 0f;
            while (!IsSceneLoaded(sceneName) && elapsed < SCENE_LOAD_TIMEOUT)
            {
                elapsed += Time.unscaledDeltaTime;
                yield return null;
            }
        }

        static bool IsExpectedSceneActive(string sceneName)
        {
            return SceneManager.GetActiveScene().name == sceneName;
        }

        static bool IsSceneLoaded(string sceneName)
        {
            Scene scene = SceneManager.GetSceneByName(sceneName);
            return scene.IsValid() && scene.isLoaded;
        }

        static GameOverMenuView ValidateMenuState(string context)
        {
            GameOverMenuView[] menuViews = UnityEngine.Object.FindObjectsByType<GameOverMenuView>(
                FindObjectsInactive.Include,
                FindObjectsSortMode.None
            );
            Require(menuViews.Length == 1, $"Game Over {context} created {menuViews.Length} menu views.");

            GameOverMenuView menuView = menuViews[0];
            Require(menuView.IsConfigured, $"Game Over {context} has incomplete button bindings.");
            Require(EventSystem.current != null, $"Game Over {context} has no EventSystem.");
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
            Require(
                EventSystem.current.GetComponent<InputSystemUIInputModule>() != null,
                $"Game Over {context} has no InputSystemUIInputModule."
            );
#else
            Require(
                EventSystem.current.GetComponent<StandaloneInputModule>() != null,
                $"Game Over {context} has no StandaloneInputModule."
            );
#endif
            Require(
                EventSystem.current.currentSelectedGameObject == menuView.RestartButton.gameObject,
                $"Game Over {context} did not select Restart initially."
            );
            Require(menuView.RestartButton.interactable, $"Game Over {context} Restart is not interactable.");
            Require(menuView.StageSelectButton.interactable, $"Game Over {context} Stage Select is not interactable.");
            Require(menuView.QuitButton.interactable, $"Game Over {context} Quit is not interactable.");
            Require(
                menuView.RestartButton.GetComponent<CommonButtonStateController>() != null &&
                menuView.StageSelectButton.GetComponent<CommonButtonStateController>() != null &&
                menuView.QuitButton.GetComponent<CommonButtonStateController>() != null,
                $"Game Over {context} is missing common button-state controllers."
            );

            Navigation restartNavigation = menuView.RestartButton.navigation;
            Navigation stageSelectNavigation = menuView.StageSelectButton.navigation;
            Navigation quitNavigation = menuView.QuitButton.navigation;
            Require(
                restartNavigation.mode == Navigation.Mode.Explicit &&
                restartNavigation.selectOnUp == menuView.QuitButton &&
                restartNavigation.selectOnDown == menuView.StageSelectButton,
                $"Game Over {context} Restart navigation is invalid."
            );
            Require(
                stageSelectNavigation.mode == Navigation.Mode.Explicit &&
                stageSelectNavigation.selectOnUp == menuView.RestartButton &&
                stageSelectNavigation.selectOnDown == menuView.QuitButton,
                $"Game Over {context} Stage Select navigation is invalid."
            );
            Require(
                quitNavigation.mode == Navigation.Mode.Explicit &&
                quitNavigation.selectOnUp == menuView.StageSelectButton &&
                quitNavigation.selectOnDown == menuView.RestartButton,
                $"Game Over {context} Quit navigation is invalid."
            );

            MoveSelection(menuView.RestartButton.gameObject, MoveDirection.Down);
            Require(
                EventSystem.current.currentSelectedGameObject == menuView.StageSelectButton.gameObject,
                $"Game Over {context} controller Down did not select Stage Select."
            );
            MoveSelection(menuView.StageSelectButton.gameObject, MoveDirection.Down);
            Require(
                EventSystem.current.currentSelectedGameObject == menuView.QuitButton.gameObject,
                $"Game Over {context} second controller Down did not select Quit."
            );
            MoveSelection(menuView.QuitButton.gameObject, MoveDirection.Down);
            Require(
                EventSystem.current.currentSelectedGameObject == menuView.RestartButton.gameObject,
                $"Game Over {context} controller Down did not wrap to Restart."
            );

            ValidateSprite("GameTitle", context);
            ValidateSprite("OverTitle", context);
            Require(Mathf.Approximately(Time.timeScale, 1f), $"Game Over {context} left Time.timeScale paused.");
            Require(!AudioListener.pause, $"Game Over {context} left AudioListener paused.");
            return menuView;
        }

        static void MoveSelection(GameObject selectedObject, MoveDirection moveDirection)
        {
            AxisEventData moveEventData = new AxisEventData(EventSystem.current)
            {
                moveDir = moveDirection
            };
            ExecuteEvents.Execute(selectedObject, moveEventData, ExecuteEvents.moveHandler);
        }

        static void SubmitRestart(GameOverMenuView menuView)
        {
            BaseEventData submitEventData = new BaseEventData(EventSystem.current);
            ExecuteEvents.Execute(
                menuView.RestartButton.gameObject,
                submitEventData,
                ExecuteEvents.submitHandler
            );
        }

        static void SubmitStageSelect(GameOverMenuView menuView)
        {
            BaseEventData submitEventData = new BaseEventData(EventSystem.current);
            ExecuteEvents.Execute(
                menuView.StageSelectButton.gameObject,
                submitEventData,
                ExecuteEvents.submitHandler
            );
        }

        static void SubmitQuit(GameOverMenuView menuView)
        {
            BaseEventData submitEventData = new BaseEventData(EventSystem.current);
            ExecuteEvents.Execute(
                menuView.QuitButton.gameObject,
                submitEventData,
                ExecuteEvents.submitHandler
            );
        }

        static GameOverMenu GetMenuController(string context)
        {
            GameOverMenu menu = UnityEngine.Object.FindFirstObjectByType<GameOverMenu>(
                FindObjectsInactive.Include
            );
            Require(menu != null, $"Game Over {context} has no menu controller.");
            return menu;
        }

        static void StartResultGuardScenario()
        {
            GameManager gameManager = GameManager.Instance;
            BikeController bikeController = UnityEngine.Object.FindFirstObjectByType<BikeController>(
                FindObjectsInactive.Include
            );
            BikeBoostStack bikeBoostStack = bikeController != null
                ? bikeController.GetComponent<BikeBoostStack>()
                : null;

            Require(gameManager != null, "Game scene has no GameManager for the Result guard scenario.");
            Require(bikeController != null, "Game scene has no BikeController for the Result guard scenario.");
            Require(bikeBoostStack != null, "Game scene has no BikeBoostStack for the input lock scenario.");
            Require(gameManager.TryBeginResult(), "Result outcome could not be committed from an in-progress game.");

            bikeController.OnGoalReached();
            Require(bikeController.IsGoalReached, "BikeController did not enter the goal state.");
            Require(bikeBoostStack.IsInputLocked, "Boost input stayed enabled after the goal was reached.");
            gameManager.TransitionToResult();
        }

        static void ValidateResultGuardScenario()
        {
            PlayerZeroSpeedGameOver zeroSpeedGameOver =
                UnityEngine.Object.FindFirstObjectByType<PlayerZeroSpeedGameOver>(
                    FindObjectsInactive.Include
                );
            PlayerDeathPresentationController deathPresentationController =
                UnityEngine.Object.FindFirstObjectByType<PlayerDeathPresentationController>(
                    FindObjectsInactive.Include
                );
            BikeController bikeController = UnityEngine.Object.FindFirstObjectByType<BikeController>(
                FindObjectsInactive.Include
            );

            Require(IsSceneLoaded(RESULT_SCENE_NAME), "Result scene was not loaded additively.");
            Require(!IsSceneLoaded(GAME_OVER_SCENE_NAME), "Game Over scene loaded after Result was committed.");
            Require(zeroSpeedGameOver != null, "Game scene has no PlayerZeroSpeedGameOver.");
            Require(!zeroSpeedGameOver.enabled, "PlayerZeroSpeedGameOver stayed enabled after Result was committed.");
            Require(
                deathPresentationController != null,
                "Game scene has no PlayerDeathPresentationController for the Result guard scenario."
            );
            Require(bikeController != null, "Game scene has no BikeController for the Result guard scenario.");
            Require(
                !deathPresentationController.TryPlay(
                    DeathCauseType.ZeroSpeed,
                    GAME_OVER_SCENE_NAME,
                    bikeController.transform.position
                ),
                "Death presentation started after Result was committed."
            );
            Require(
                !GameOverSceneLoader.TryLoad(GAME_OVER_SCENE_NAME),
                "GameOverSceneLoader accepted a late load after Result was committed."
            );
            Require(
                GameObject.Find("DeathPresentationCanvas") == null,
                "Death presentation UI appeared after Result was committed."
            );
        }

        static void ValidateGameplayInputReset()
        {
            BikeController bikeController = UnityEngine.Object.FindFirstObjectByType<BikeController>(
                FindObjectsInactive.Include
            );
            BikeBoostStack bikeBoostStack = bikeController != null
                ? bikeController.GetComponent<BikeBoostStack>()
                : null;

            Require(bikeController != null, "Reloaded Game scene has no BikeController.");
            Require(bikeBoostStack != null, "Reloaded Game scene has no BikeBoostStack.");
            Require(!bikeController.IsGoalReached, "Steering input lock survived the Game scene reload.");
            Require(!bikeBoostStack.IsInputLocked, "Boost input lock survived the Game scene reload.");
        }

        static void StartDeathPresentation()
        {
            PlayerDeathPresentationController deathPresentationController =
                UnityEngine.Object.FindFirstObjectByType<PlayerDeathPresentationController>(
                    FindObjectsInactive.Include
                );
            BikeController bikeController = UnityEngine.Object.FindFirstObjectByType<BikeController>(
                FindObjectsInactive.Include
            );
            Require(
                deathPresentationController != null,
                "Game scene has no PlayerDeathPresentationController."
            );
            Require(bikeController != null, "Game scene has no BikeController.");
            Require(
                deathPresentationController.HasGameOverSprites,
                "Death presentation lost one or both Game Over sprite bindings."
            );
            Require(
                deathPresentationController.TryPlay(
                    DeathCauseType.ZeroSpeed,
                    GAME_OVER_SCENE_NAME,
                    bikeController.transform.position
                ),
                "Death presentation refused to start the Game Over sequence."
            );
            Require(
                SoundManager.Instance != null &&
                SoundManager.Instance.ActiveBgmCue == SoundCueType.BgmGameOver,
                "Game Over BGM did not start with the death presentation."
            );
        }

        static void ValidateGameOverWins()
        {
            GameManager gameManager = GameManager.Instance;
            Require(gameManager != null, "Game scene has no GameManager after the Result guard reset.");
            Require(!gameManager.TryBeginResult(), "Result outcome replaced an already committed Game Over.");

            gameManager.TransitionToResult();
            Require(!IsSceneLoaded(RESULT_SCENE_NAME), "Result scene loaded after Game Over won the outcome race.");
        }

        static void ValidateSprite(string objectName, string context)
        {
            GameObject imageObject = GameObject.Find(objectName);
            Image image = imageObject != null ? imageObject.GetComponent<Image>() : null;
            Require(
                image != null && image.sprite != null && image.material != null,
                $"Game Over {context} has a missing {objectName} sprite or material."
            );
        }

        static void Require(bool isConditionMet, string message)
        {
            if (!isConditionMet)
            {
                throw new InvalidOperationException(message);
            }
        }

        static void Fail(Exception exception)
        {
            Debug.LogException(exception);
            ExitEditor(1);
        }

        static void ExitEditor(int exitCode)
        {
            EditorApplication.Exit(exitCode);
        }
    }
}
#endif
