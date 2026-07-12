using UnityEngine;
using UnityEngine.Serialization;

public class FadeTest : MonoBehaviour
{
    [SerializeField, FormerlySerializedAs("sandSmokeFade")]
    private SandSmokeFade _sandTestSmokeFade;

    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.F))
        {
            if (_sandTestSmokeFade == null)
            {
                return;
            }

            _sandTestSmokeFade.FadeIn();
        }

        if (Input.GetKeyDown(KeyCode.G))
        {
            if (_sandTestSmokeFade == null)
            {
                return;
            }

            _sandTestSmokeFade.FadeOut(5f);
        }
    }

}