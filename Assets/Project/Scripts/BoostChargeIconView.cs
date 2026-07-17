using UnityEngine;
using UnityEngine.UI;

[DisallowMultipleComponent]
public sealed class BoostChargeIconView : MonoBehaviour
{
    [SerializeField] Image _activeFillImage;

    public bool IsFilled => _activeFillImage != null && _activeFillImage.gameObject.activeSelf;

    public void SetFilled(bool isFilled)
    {
        if (_activeFillImage != null)
        {
            _activeFillImage.gameObject.SetActive(isFilled);
        }
    }

    void Awake()
    {
        if (_activeFillImage == null)
        {
            Debug.LogError("BoostChargeIconView: active fill image is missing.", this);
        }
    }
}
