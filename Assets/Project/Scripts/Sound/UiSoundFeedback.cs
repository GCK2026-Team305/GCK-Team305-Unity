using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

[DisallowMultipleComponent]
[RequireComponent(typeof(Button))]
public sealed class UiSoundFeedback : MonoBehaviour,
    ISelectHandler,
    IPointerEnterHandler,
    ISubmitHandler,
    IPointerClickHandler
{
    public void OnSelect(BaseEventData eventData)
    {
        SoundManager.Instance?.NotifyUiSelection(gameObject);
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        SoundManager.Instance?.NotifyUiSelection(gameObject);
    }

    public void OnSubmit(BaseEventData eventData)
    {
        SoundManager.Instance?.NotifyUiDecision(gameObject);
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (eventData.button == PointerEventData.InputButton.Left)
        {
            SoundManager.Instance?.NotifyUiDecision(gameObject);
        }
    }
}
