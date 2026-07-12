using System.Collections;
using UnityEngine;

// ヒットストップ再生クラス
public class HitStopController : MonoBehaviour
{
    [SerializeField] bool _enable = true;
    public static HitStopController Instance { get; private set; }
    float _originalDeltaTime;

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        _originalDeltaTime = Time.fixedDeltaTime;
    }

    // ヒットストップ再生
    public void Play(float seconds)
    {
        if (Instance == null)
            return;
        if (_enable)
        {
            Debug.Log("ヒットストップ");
            StopAllCoroutines();
            StartCoroutine(StopRoutine(seconds));
        }
    }

    // 指定秒数動きを止める
    IEnumerator StopRoutine(float seconds)
    {
        Time.timeScale = 0f;

        yield return new WaitForSecondsRealtime(seconds);

        Time.timeScale = 1f;
        Time.fixedDeltaTime = _originalDeltaTime;
    }
}
