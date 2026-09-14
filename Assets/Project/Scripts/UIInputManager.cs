using EditorAttributes;
using UnityEngine;
using UnityEngine.Events;

public class UIInputManager : MonoBehaviour
{

  [SerializeField] UnityEvent _onConfirmEvent;
  [SerializeField] UnityEvent _onCancelEvent;
  [SerializeField] UnityEvent _onMenuEvent;
  [SerializeField] UnityEvent _onHorizontalSelectEvent;
  [SerializeField] UnityEvent _onVerticalSelectEvent;
  private bool _wasHorizontalActive;
  private bool _wasVerticalActive;
  private void Update()
  {
    if (UIControlManager.Instance == null) return;

    // ボタン入力の検知（押した瞬間）
    if (UIControlManager.Instance.IsConfirmTriggered())
    {
      Debug.Log("UIIM: Trigger Command \"Confirm\"");
      _onConfirmEvent?.Invoke();
    }

    if (UIControlManager.Instance.IsCancelTriggered())
    {
      Debug.Log("UIIM: Trigger Command \"Cancel\"");
      _onCancelEvent?.Invoke();
    }

    if (UIControlManager.Instance.IsMenuTriggered())
    {
      Debug.Log("UIIM: Trigger Command \"Menu\"");
      _onMenuEvent?.Invoke();
    }

    // 方向入力（Vector2）の検知と発火（リピート防止付き）
    HandleVectorInput();
  }

  private void HandleVectorInput()
  {
    Vector2 selectVec = UIControlManager.Instance.GetSelectVector();

    // 左右入力の判定
    bool isHorizontal = Mathf.Abs(selectVec.x) > 0.5f;
    if (isHorizontal && !_wasHorizontalActive)
    {
      Debug.Log("UIIM: Trigger Command \"Navigation X\" (" + selectVec.x + ")");
      _onHorizontalSelectEvent?.Invoke();
    }
    _wasHorizontalActive = isHorizontal;

    // 上下入力の判定
    bool isVertical = Mathf.Abs(selectVec.y) > 0.5f;
    if (isVertical && !_wasVerticalActive)
    {
      Debug.Log("UIIM: Trigger Command \"Navigation Y\" (" + selectVec.y + ")");
      _onVerticalSelectEvent?.Invoke();
    }
    _wasVerticalActive = isVertical;
  }
}