using System.Collections;
using UnityEngine;

public class CameraShakeController : MonoBehaviour
{
    public static CameraShakeController Instance { get; private set; }

    Coroutine _routine;
    Vector3 _baseLocalPosition;

    void Awake()
    {
        Instance = this;
        _baseLocalPosition = transform.localPosition;
    }

    public void Play(float duration, float magnitude)
    {
        if (_routine != null)
        {
            StopCoroutine(_routine);
            transform.localPosition = _baseLocalPosition;
        }

        _routine = StartCoroutine(Shake(duration, magnitude));
    }

    IEnumerator Shake(float duration, float magnitude)
    {
        float elapsed = 0f;
        while (elapsed < duration)
        {
            float remaining = 1f - elapsed / duration;
            Vector2 offset = Random.insideUnitCircle * magnitude * remaining;

            transform.localPosition = _baseLocalPosition
                + new Vector3(offset.x, offset.y, 0f);

            elapsed += Time.unscaledDeltaTime;
            yield return null;
        }
        transform.localPosition = _baseLocalPosition;
        _routine = null;
    }

    void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
        }
    }
}
