using UnityEngine;
using UnityEngine.UI;

[DisallowMultipleComponent]
public sealed class PauseMenuView : MonoBehaviour
{
    public const string RESOURCE_PATH = "UI/pause_menu";

    [SerializeField] CanvasGroup _canvasGroup;
    [SerializeField] Button _resumeButton;
    [SerializeField] Button _retryButton;
    [SerializeField] Button _optionButton;
    [SerializeField] Button _returnToTitleButton;

    public CanvasGroup CanvasGroup => _canvasGroup;
    public Button ResumeButton => _resumeButton;
    public Button RetryButton => _retryButton;
    public Button OptionButton => _optionButton;
    public Button ReturnToTitleButton => _returnToTitleButton;

    public bool IsConfigured =>
        _canvasGroup != null &&
        _resumeButton != null &&
        _retryButton != null &&
        _optionButton != null &&
        _returnToTitleButton != null;

    void OnValidate()
    {
        if (_canvasGroup == null)
        {
            _canvasGroup = GetComponent<CanvasGroup>();
        }

        Button[] buttons = GetComponentsInChildren<Button>(true);
        for (int i = 0; i < buttons.Length; i++)
        {
            Button button = buttons[i];
            switch (button.name)
            {
                case "ResumeButton":
                    _resumeButton = button;
                    break;
                case "RetryButton":
                    _retryButton = button;
                    break;
                case "OptionButton":
                    _optionButton = button;
                    break;
                case "ReturnToTitleButton":
                    _returnToTitleButton = button;
                    break;
            }
        }
    }
}
