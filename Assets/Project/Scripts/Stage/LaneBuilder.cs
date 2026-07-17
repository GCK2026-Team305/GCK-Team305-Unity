using System.Collections.Generic;
using EditorAttributes;
using UnityEngine;

public class LaneBuilder : MonoBehaviour
{
    enum PlaceMethod
    {
        inOrder,
        random,
    }
    [SerializeField] PlaceMethod method;
    [SerializeField, Range(1, 400)] float partSize = 40f; // !!CHANGING THIS VALUE MAY CAUSE ERRORS!! //
    [SerializeField] float renderPartRadius = 40 * 5;
    [SerializeField] Transform _partsGenerateTarget;
    [SerializeField] List<GameObject> parts;
    [SerializeField, ReadOnly] Vector3 firstPartPos = Vector3.zero;
    [SerializeField, ReadOnly] Vector3 placePos = Vector3.zero;
    int lastPartIndex = 0;
    [SerializeField, ReadOnly] List<GameObject> placedParts = new List<GameObject>();
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        transform.position = Vector3.zero;
        firstPartPos = transform.position + Vector3.back * ((int)(renderPartRadius / partSize) * partSize);
        placePos = firstPartPos;
        for (int i = 0; i <= (int)(renderPartRadius / partSize) * 2; i++)
        {
            PlacePart(PickPart());
            MoveLane();
        }
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireSphere(transform.position, renderPartRadius);
    }

    // Update is called once per frame
    void Update()
    {
        if (PauseManager.IsPaused)
        {
            return;
        }

        Vector3 plPos = GameObject.FindGameObjectWithTag("Player").transform.position;
        transform.position = new Vector3(0f, 0f, (int)(plPos.z / partSize) * partSize);
        for (int i = 0; i < placedParts.Count; ++i)
        {
            if (placedParts[i] == null) continue;
            GameObject part = placedParts[i];
            if (Mathf.Abs(transform.position.z - part.transform.position.z) > renderPartRadius)
            {
                placedParts.Remove(part);
                Destroy(part);
            }
        }
        firstPartPos = transform.position + Vector3.back * ((int)(renderPartRadius / partSize) * partSize);
        placePos = firstPartPos;
        while (MoveLane())
        {
            if (placedParts.Find(p => p.transform.position.z == placePos.z))
                continue;

            PlacePart(PickPart());
        }
    }
    int PickPart()
    {
        int idx;
        if (method == PlaceMethod.inOrder)
        {
            idx = lastPartIndex + 1 < parts.Count ? lastPartIndex + 1 : 0;
            lastPartIndex = idx;
        }
        else
        {
            idx = Random.Range(0, parts.Count);
            lastPartIndex = idx;
        }
        return idx;
    }
    void PlacePart(int idx)
    {
        GameObject part = Instantiate(parts[idx], placePos, Quaternion.identity, _partsGenerateTarget);
        part.tag = "StagePart";
        GameObject rev = Instantiate(parts[idx], placePos, Quaternion.identity, _partsGenerateTarget);
        rev.tag = "StagePart";
        rev.transform.localEulerAngles = new Vector3(0f, 180f, 0f);
        placedParts.Add(part);
        placedParts.Add(rev);
    }
    bool MoveLane()
    {
        placePos += Vector3.forward * partSize;
        if (placePos.z - transform.position.z > renderPartRadius)
        {
            placePos = firstPartPos;
            return false;
        }
        return true;
    }
}
