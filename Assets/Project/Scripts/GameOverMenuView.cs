using UnityEngine;
using UnityEngine.UI;

[DisallowMultipleComponent]
public sealed class GameOverMenuView : MonoBehaviour
{
    public const string RESOURCE_PATH = "UI/game_over_menu";

    [SerializeField] Button _restartButton;
    [SerializeField] Button _stageSelectButton;
    [SerializeField] Button _quitButton;

    public Button RestartButton => _restartButton;
    public Button StageSelectButton => _stageSelectButton;
    public Button QuitButton => _quitButton;

    public bool IsConfigured =>
        _restartButton != null &&
        _stageSelectButton != null &&
        _quitButton != null;

    void OnValidate()
    {
        Button[] buttons = GetComponentsInChildren<Button>(true);
        for (int i = 0; i < buttons.Length; i++)
        {
            Button button = buttons[i];
            switch (button.name)
            {
                case "RestartButton":
                    _restartButton = button;
                    break;
                case "StageSelectButton":
                    _stageSelectButton = button;
                    break;
                case "QuitButton":
                    _quitButton = button;
                    break;
            }
        }
    }
}
