using UnityEngine;
using UnityEngine.Audio;

public class BGMControllerForBuild : MonoBehaviour
{
    [SerializeField] private AudioMixer mixer;
    private void Update()
    {
#if _BLD_BGM_MUTE
        // Debug.Log("BGM Muted");
        if (mixer != null) mixer.SetFloat("BgmVolume", -80f);
#else
        Destroy(gameObject);
#endif
    }
}
