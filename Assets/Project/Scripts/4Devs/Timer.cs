using System;
using UnityEngine;

public class Timer : MonoBehaviour
{
    public event Action OnFinished;
    float _currentTime;
    float _duration;
    bool _isRunning;
    bool _isFixed;

    public float Progress
    {
        get
        {
            if (_duration <= 0) return 0f;
            return Mathf.Clamp01((_duration - _currentTime) / _duration);
        }
    }

    public Timer Initialize(float duration, bool isFixed = false, Action onFinishedCallback = null)
    {
        _duration = duration;
        _currentTime = duration;
        _isFixed = isFixed;

        if (onFinishedCallback != null)
            OnFinished += onFinishedCallback;

        return this;
    }

    public void StartTimer()
    {
        _isRunning = true;
    }

    private void Update()
    {
        if (_isFixed) return;
        if (!_isRunning) return;

        _currentTime -= Time.deltaTime;

        if (_currentTime <= 0)
        {
            _isRunning = false;
            _currentTime = 0;

            OnFinished?.Invoke();
            OnFinished = null;

            Destroy(this);
        }
    }
    private void FixedUpdate()
    {
        if (!_isFixed) return;
        if (!_isRunning) return;

        _currentTime -= Time.fixedDeltaTime;

        if (_currentTime <= 0)
        {
            _isRunning = false;
            _currentTime = 0;

            OnFinished?.Invoke();
            OnFinished = null;

            Destroy(this);
        }
    }
}
