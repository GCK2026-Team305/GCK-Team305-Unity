using Unity.Cinemachine;
using UnityEngine;

public class NewMonoBehaviourScript : MonoBehaviour
{
    [SerializeField]
    float _Length = 300.0f;

    [SerializeField]
    float _PreviewTime = 1.0f;

    [SerializeField]
    GameObject _LinePreviewPrefab;

    GameObject player;
    Rigidbody rb;
    bool canCreate = true;

    void Start()
    {
        player = GameObject.FindWithTag("Player");
        rb = GetComponent<Rigidbody>();
    }

    void Update()
    {
        if (PauseManager.IsPaused)
        {
            return;
        }

        Vector3 playerPos = player.gameObject.transform.position;
        Vector3 forward = rb.linearVelocity.normalized;

        Vector3 previewPosition = transform.position + forward * _Length * 5.0f;

        previewPosition.y = 0.1f;

        float targetLength = (playerPos - transform.position).magnitude;

        if (canCreate && targetLength <= _Length)
        {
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
            canCreate = false;
        }
    }
}
