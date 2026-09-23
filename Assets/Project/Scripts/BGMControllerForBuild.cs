using UnityEngine;
using UnityEngine.Audio;

public class BGMControllerForBuild : MonoBehaviour
{
    [SerializeField] private AudioMixer mixer;
    private void Awake()
    {
#if _BLD_BGM_MUTE
if(mixer != null) mixer.SetFloat("BGM", -80f);
#endif
        Destroy(gameObject);
    }
}
