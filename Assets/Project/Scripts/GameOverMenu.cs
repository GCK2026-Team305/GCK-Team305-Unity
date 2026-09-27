using EditorAttributes;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Serialization;
using UnityEngine.UI;

#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
using UnityEngine.InputSystem.UI;
#endif
using UnityEngine.SceneManagement;

public class GameOverMenu : MonoBehaviour
{
    [FormerlySerializedAs("restartSceneName")]
    [SerializeField, SceneDropdown] string _restartSceneName = "Game";
    [SerializeField, SceneDropdown] string _titleSceneName = "TitleScene";
    GameOverMenuView _menuView;
    bool _isTransitioning;

    void Awake()
    {
        // EnsureEventSystem();
        CreateMenuFromPrefab();
    }

    void Start()
    {
        SelectInitialButton();
    }

    void Update()
    {
        if (UIControlManager.Instance.IsConfirmTriggered())
        {
            var selObj = EventSystem.current?.currentSelectedGameObject;
            var btn = selObj?.GetComponent<Button>();
            if (btn != null)
                btn.onClick.Invoke();
        }
    }

    void OnDestroy()
    {
        if (_menuView == null || !_menuView.IsConfigured)
        {
            return;
        }

        _menuView.RestartButton.onClick.RemoveListener(Restart);
        _menuView.TitleButton.onClick.RemoveListener(OpenTitle);
        _menuView.QuitButton.onClick.RemoveListener(Quit);
    }

    public void Restart()
    {
        // ミカより：リスタート先は通常プレイ用のGameシーン
        TryLoadScene(_restartSceneName);
    }

    public void OpenTitle()
    {
        TryLoadScene(_titleSceneName);
    }

    public void Quit()
    {
        if (_isTransitioning) return;
        _isTransitioning = true;
        PauseManager.ResetPauseState();
        Application.Quit();
    }

    void TryLoadScene(string sceneName)
    {
        if (_isTransitioning)
        {
            return;
        }

        if (string.IsNullOrEmpty(sceneName))
        {
            Debug.LogError("GameOverMenu: target scene name is empty.", this);
            return;
        }

        _isTransitioning = true;
        PauseManager.ResetPauseState();
        SceneManager.LoadScene(sceneName);
    }

    void CreateMenuFromPrefab()
    {
        GameOverMenuView menuPrefab = Resources.Load<GameOverMenuView>(GameOverMenuView.RESOURCE_PATH);
        if (menuPrefab == null)
        {
            Debug.LogError(
                $"GameOverMenu: missing Resources/{GameOverMenuView.RESOURCE_PATH}.prefab.",
                this
            );
            return;
        }

        _menuView = Instantiate(menuPrefab, transform, false);
        _menuView.name = "GameOverCanvas";
        if (!_menuView.IsConfigured)
        {
            Debug.LogError(
                "GameOverMenu: the menu prefab is missing required Button references.",
                _menuView
            );
            return;
        }

        _menuView.RestartButton.onClick.AddListener(Restart);
        _menuView.TitleButton.onClick.AddListener(OpenTitle);
        _menuView.QuitButton.onClick.AddListener(Quit);
        SoundManager.Instance?.RegisterUiRoot(_menuView.gameObject);
    }

    void SelectInitialButton()
    {
        if (EventSystem.current == null || _menuView == null || !_menuView.IsConfigured)
        {
            return;
        }

        EventSystem.current.SetSelectedGameObject(null);
        EventSystem.current.SetSelectedGameObject(_menuView.RestartButton.gameObject);
    }

    static void EnsureEventSystem()
    {
        if (FindFirstObjectByType<EventSystem>() != null)
        {
            return;
        }

        GameObject eventSystemObject = new GameObject("EventSystem", typeof(EventSystem));
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
        eventSystemObject.AddComponent<InputSystemUIInputModule>();
#else
        eventSystemObject.AddComponent<StandaloneInputModule>();
#endif
    }
}
