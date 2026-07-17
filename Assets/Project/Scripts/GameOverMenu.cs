using EditorAttributes;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Serialization;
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

    void Awake()
    {
        EnsureEventSystem();
        CreateMenuFromPrefab();
    }

    void Start()
    {
        SelectInitialButton();
    }

    void OnDestroy()
    {
        if (_menuView == null || !_menuView.IsConfigured)
        {
            return;
        }

        _menuView.RestartButton.onClick.RemoveListener(Restart);
        _menuView.QuitButton.onClick.RemoveListener(Quit);
    }

    public void Restart()
    {
        PauseManager.ResetPauseState();

        // ミカより：リスタート先は通常プレイ用のGameシーン
        SceneManager.LoadScene(_restartSceneName);
    }

    public void Quit()
    {
        PauseManager.ResetPauseState();

        // ミカより：ゲームオーバー画面からタイトルへ戻す
        SceneManager.LoadScene(_titleSceneName);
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
