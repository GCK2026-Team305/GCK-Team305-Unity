using UnityEngine;
using UnityEngine.Serialization;

public class FadeStart : MonoBehaviour
{
    [SerializeField, FormerlySerializedAs("sandSmokeFade")]
    private SandSmokeFade _sandSmokeFade;

 
    public void ShowFadeIn()
    {
        if (_sandSmokeFade == null)
        {
            return;
        }

        _sandSmokeFade.FadeIn();
    }
    public void ShowFadeIn(float time)
    {
        if (_sandSmokeFade == null)
        {
            return;
        }

        _sandSmokeFade.FadeIn(time);
    }
    public void ShowFadeOut(float time)
    {
        if (_sandSmokeFade == null)
        {
            return;
        }

        _sandSmokeFade.FadeOut(time);
    }

}