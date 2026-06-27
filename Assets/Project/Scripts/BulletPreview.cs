using UnityEngine;

public class NewMonoBehaviourScript : MonoBehaviour
{
    [SerializeField]
    float _Length = 500.0f;

    [SerializeField]
    float _PreviewTime = 1.0f;

    [SerializeField]
    GameObject _LinePreviewPrefab;

    void Start()
    {
        Vector3 forward = transform.forward;

        Vector3 previewPosition =
            transform.position
            + forward * (_Length * 0.5f);

        previewPosition.y = 0.1f;

        GameObject linePreview = Instantiate(
            _LinePreviewPrefab,
            previewPosition,
            Quaternion.LookRotation(forward, Vector3.up)
        );

        linePreview.transform.localScale = new Vector3(
            linePreview.transform.localScale.x,
            linePreview.transform.localScale.y,
            _Length
        );

        Destroy(linePreview, _PreviewTime);
    }

    void Update()
    {
    }
}