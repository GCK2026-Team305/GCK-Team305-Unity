using UnityEngine;
using UnityEngine.InputSystem;

public class UIControlManager : MonoBehaviour
{
    public static UIControlManager Instance { get; private set; }
    public InputAction ConfirmAction => _iaConfirm.action;
    public InputAction CancelAction => _iaCancel.action;
    [SerializeField] private InputActionProperty _iaConfirm;
    [SerializeField] private InputActionProperty _iaCancel;
    [SerializeField] private InputActionProperty _iaMenu;
    [SerializeField] private InputActionProperty _iaSelect;
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);
    }

    private void OnEnable()
    {
        _iaConfirm.action?.Enable();
        _iaCancel.action?.Enable();
        _iaMenu.action?.Enable();
        _iaSelect.action?.Enable();
    }
    private void OnDisable()
    {
        _iaConfirm.action?.Disable();
        _iaCancel.action?.Disable();
        _iaMenu.action?.Disable();
        _iaSelect.action?.Disable();
    }

    #region Input Methods

    /// <summary> Confirmボタンが押された瞬間か </summary>
    public bool IsConfirmTriggered() => _iaConfirm.action != null && _iaConfirm.action.WasPressedThisFrame();

    /// <summary> Cancelボタンが押された瞬間か </summary>
    public bool IsCancelTriggered() => _iaCancel.action != null && _iaCancel.action.WasPressedThisFrame();

    /// <summary> Menuボタンが押された瞬間か </summary>
    public bool IsMenuTriggered() => _iaMenu.action != null && _iaMenu.action.WasPressedThisFrame();

    /// <summary> Select（移動・選択方向など）の値を取得 </summary>
    public Vector2 GetSelectVector() => _iaSelect.action != null ? _iaSelect.action.ReadValue<Vector2>() : Vector2.zero;

    /// <summary> Select（移動・選択方向など）のX値を取得 </summary>
    public float GetSelectHorizontal() => _iaSelect.action != null ? _iaSelect.action.ReadValue<Vector2>().x : 0f;

    /// <summary> Select（移動・選択方向など）のY値を取得 </summary>
    public float GetSelectVertial() => _iaSelect.action != null ? _iaSelect.action.ReadValue<Vector2>().y : 0f;

    #endregion
}
