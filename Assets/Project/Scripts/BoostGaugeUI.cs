using System.Collections.Generic;
using UnityEngine;

[DisallowMultipleComponent]
public sealed class BoostGaugeUI : MonoBehaviour
{
    [SerializeField] BikeBoostStack _boostStack;
    [SerializeField] RectTransform _chargeContainerRectTransform;
    [SerializeField] BoostChargeIconView _chargeTemplateView;

    readonly List<BoostChargeIconView> _chargeViews = new List<BoostChargeIconView>();
    bool _isSubscribed;

    public void SetBoostStack(BikeBoostStack stack)
    {
        Unsubscribe();
        _boostStack = stack;
        EnsureChargeCount(_boostStack != null ? Mathf.Max(0, _boostStack.MaxBoostStack) : 0);
        Subscribe();
        Refresh();
    }

    void Awake()
    {
        if (_chargeContainerRectTransform == null || _chargeTemplateView == null)
        {
            Debug.LogError("BoostGaugeUI: charge container or template is missing.", this);
            enabled = false;
            return;
        }

        _chargeTemplateView.gameObject.SetActive(false);
    }

    void OnEnable()
    {
        Subscribe();
        Refresh();
    }

    void OnDisable()
    {
        Unsubscribe();
    }

    void Subscribe()
    {
        if (_isSubscribed || _boostStack == null || !isActiveAndEnabled)
        {
            return;
        }

        _boostStack.OnBoostStackChanged += HandleBoostStackChanged;
        _isSubscribed = true;
    }

    void Unsubscribe()
    {
        if (!_isSubscribed)
        {
            return;
        }

        if (_boostStack != null)
        {
            _boostStack.OnBoostStackChanged -= HandleBoostStackChanged;
        }

        _isSubscribed = false;
    }

    void HandleBoostStackChanged(int currentStack)
    {
        Refresh(currentStack);
    }

    void EnsureChargeCount(int requiredCount)
    {
        if (_chargeContainerRectTransform == null || _chargeTemplateView == null)
        {
            return;
        }

        if (_chargeViews.Count == requiredCount)
        {
            return;
        }

        for (int i = _chargeViews.Count - 1; i >= 0; i--)
        {
            BoostChargeIconView chargeView = _chargeViews[i];
            if (chargeView == null)
            {
                continue;
            }

            if (Application.isPlaying)
            {
                Destroy(chargeView.gameObject);
            }
            else
            {
                DestroyImmediate(chargeView.gameObject);
            }
        }

        _chargeViews.Clear();
        for (int i = 0; i < requiredCount; i++)
        {
            BoostChargeIconView chargeView = Instantiate(
                _chargeTemplateView,
                _chargeContainerRectTransform
            );
            chargeView.name = $"BoostCharge_{i + 1}";
            chargeView.gameObject.SetActive(true);
            _chargeViews.Add(chargeView);
        }
    }

    void Refresh()
    {
        int maximumStack = _boostStack != null ? Mathf.Max(0, _boostStack.MaxBoostStack) : 0;
        EnsureChargeCount(maximumStack);
        Refresh(_boostStack != null ? _boostStack.CurrentBoostStack : 0);
    }

    void Refresh(int currentStack)
    {
        int activeCount = Mathf.Clamp(currentStack, 0, _chargeViews.Count);
        for (int i = 0; i < _chargeViews.Count; i++)
        {
            if (_chargeViews[i] != null)
            {
                _chargeViews[i].SetFilled(i < activeCount);
            }
        }
    }
}
