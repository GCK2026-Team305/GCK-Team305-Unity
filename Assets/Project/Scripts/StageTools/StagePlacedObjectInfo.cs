using System.Collections.Generic;
using UnityEngine;

public class StagePlacedObjectInfo : MonoBehaviour
{
    public string prefabPath;
    public bool isCombinedMesh;
    public List<Vector2Int> tilePositions = new List<Vector2Int>();
}