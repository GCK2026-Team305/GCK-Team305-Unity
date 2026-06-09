using System.Collections.Generic;
using UnityEngine;

public class StageBuilder : MonoBehaviour
{
    enum PlaceMethod
    {
        inOrder,
        random,
    }
    [SerializeField] PlaceMethod method;
    [SerializeField] float renderPartRadius = partSize * 5;
    [SerializeField] List<GameObject> parts;
    const float partSize = 40f; // !!CHANGING THIS VALUE MAY CAUSE ERRORS!! //
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        transform.position = Vector3.zero;
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireSphere(transform.position, renderPartRadius);
    }

    // Update is called once per frame
    void Update()
    {

    }
}
