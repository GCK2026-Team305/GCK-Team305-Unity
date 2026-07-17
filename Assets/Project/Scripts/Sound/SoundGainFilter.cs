using UnityEngine;

[DisallowMultipleComponent]
public sealed class SoundGainFilter : MonoBehaviour
{
    volatile float _gain = 1f;

    public float Gain
    {
        get => _gain;
        set => _gain = Mathf.Max(0f, value);
    }

    void OnAudioFilterRead(float[] data, int channels)
    {
        float gain = _gain;
        for (int i = 0; i < data.Length; i++)
        {
            data[i] *= gain;
        }
    }
}
