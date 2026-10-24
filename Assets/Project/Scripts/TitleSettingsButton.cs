using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

[RequireComponent(typeof(Button), typeof(SettingsMenuInput))]
public sealed class TitleSettingsButton : MonoBehaviour
{
    [SerializeField] CanvasGroup _titleGroup;
    [SerializeField] Button _startButton;

    void OnEnable() => GetComponent<Button>().onClick.AddListener(Open);
    void OnDisable() => GetComponent<Button>().onClick.RemoveListener(Open);
    void Start() => EventSystem.current?.SetSelectedGameObject(_startButton.gameObject);
    public void Open() => SettingsMenuView.Open(_titleGroup, gameObject, hideOwner: false);
}
