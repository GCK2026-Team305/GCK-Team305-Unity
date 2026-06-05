using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using EditorAttributes;

public class RuntimeStageJsonLoader : MonoBehaviour
{
    [SerializeField] private TextAsset _jsonTextAsset;
    [SerializeField, ReadOnly] private string _streamingAssetsFileName = "";
    [SerializeField] private StagePrefabDatabase _prefabDatabase;
    [SerializeField] private Transform _parentTransform;
    [SerializeField] private bool _loadOnStart = true;
    [SerializeField] private bool _clearBeforeLoad = true;

    [Header("Tile Settings")]
    [SerializeField] private float _tileSize = 1f;
    [SerializeField] private int _depthLayer = 0;
    [SerializeField] private ViewType _viewType = ViewType.Top;

    [Header("Combined Mesh")]
    [SerializeField] private bool _rebuildCombinedMesh = true;

    private enum ViewType
    {
        Top,
        Front,
        Back,
        Right,
        Left,
    }

    private float PlacementDepth
    {
        get { return _depthLayer * _tileSize; }
    }

    private void Start()
    {
        if (_loadOnStart)
        {
            LoadStage();
        }
    }

    public void LoadStage()
    {
        string json = LoadJsonText();

        if (string.IsNullOrEmpty(json))
        {
            Debug.LogError("Stage JSON was not found.");
            return;
        }

        StagePlacementFile placementFile = JsonUtility.FromJson<StagePlacementFile>(json);

        if (placementFile == null || placementFile.objects == null)
        {
            Debug.LogError("Stage JSON format is invalid.");
            return;
        }

        Transform parent = GetParentTransform();

        if (_clearBeforeLoad)
        {
            ClearChildren(parent);
        }

        foreach (StagePlacedObjectData objectData in placementFile.objects)
        {
            GameObject prefab = null;

            if (_prefabDatabase != null)
            {
                prefab = _prefabDatabase.FindPrefab(objectData.prefabPath, objectData.prefabName);
            }

            if (prefab == null)
            {
                Debug.LogWarning("Prefab was not found. prefabPath: " + objectData.prefabPath);
                continue;
            }

            if (objectData.isCombinedMesh && _rebuildCombinedMesh && objectData.tilePositions.Count > 0)
            {
                CreateCombinedMeshObject(objectData, prefab, parent);
            }
            else
            {
                CreateSingleObject(objectData, prefab, parent);
            }
        }
    }

    private string LoadJsonText()
    {
        if (_jsonTextAsset != null)
        {
            return _jsonTextAsset.text;
        }

        string path = Path.Combine(Application.streamingAssetsPath, _streamingAssetsFileName);

        if (!File.Exists(path))
        {
            return "";
        }

        return File.ReadAllText(path);
    }

    private Transform GetParentTransform()
    {
        if (_parentTransform != null)
        {
            return _parentTransform;
        }

        GameObject parentObject = new GameObject("RuntimeStageObjects");
        _parentTransform = parentObject.transform;

        return _parentTransform;
    }

    private void ClearChildren(Transform parent)
    {
        List<GameObject> children = new List<GameObject>();

        foreach (Transform child in parent)
        {
            children.Add(child.gameObject);
        }

        foreach (GameObject child in children)
        {
            Destroy(child);
        }
    }

    private void CreateSingleObject(StagePlacedObjectData objectData, GameObject prefab, Transform parent)
    {
        GameObject instance = Instantiate(prefab, parent);

        instance.name = objectData.objectName;
        instance.transform.position = objectData.position.ToVector3();
        instance.transform.rotation = Quaternion.Euler(objectData.rotationEuler.ToVector3());
        instance.transform.localScale = objectData.scale.ToVector3();
    }

    private void CreateCombinedMeshObject(StagePlacedObjectData objectData, GameObject prefab, Transform parent)
    {
        MeshFilter prefabMeshFilter = prefab.GetComponent<MeshFilter>();
        MeshRenderer prefabMeshRenderer = prefab.GetComponent<MeshRenderer>();

        if (prefabMeshFilter == null || prefabMeshRenderer == null || prefabMeshFilter.sharedMesh == null)
        {
            CreateSingleObject(objectData, prefab, parent);
            return;
        }

        List<CombineInstance> combineInstances = new List<CombineInstance>();

        foreach (SerializableVector2Int tileData in objectData.tilePositions)
        {
            Vector2Int tilePosition = tileData.ToVector2Int();
            Vector3 worldPosition = TileToWorldCenter(tilePosition);

            Matrix4x4 worldMatrix = Matrix4x4.TRS(
                worldPosition,
                prefab.transform.rotation,
                prefab.transform.localScale
            );

            CombineInstance combineInstance = new CombineInstance
            {
                mesh = prefabMeshFilter.sharedMesh,
                transform = parent.worldToLocalMatrix * worldMatrix
            };

            combineInstances.Add(combineInstance);
        }

        if (combineInstances.Count == 0)
        {
            return;
        }

        Mesh combinedMesh = new Mesh();
        combinedMesh.name = objectData.objectName + "_Mesh";
        combinedMesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
        combinedMesh.CombineMeshes(combineInstances.ToArray(), true, true);

        GameObject combinedObject = new GameObject(objectData.objectName);
        combinedObject.transform.SetParent(parent, false);

        MeshFilter meshFilter = combinedObject.AddComponent<MeshFilter>();
        MeshRenderer meshRenderer = combinedObject.AddComponent<MeshRenderer>();

        meshFilter.sharedMesh = combinedMesh;
        meshRenderer.sharedMaterials = prefabMeshRenderer.sharedMaterials;
    }

    private Vector3 TileToWorldCenter(Vector2Int tilePosition)
    {
        float tileAxisA = tilePosition.x * _tileSize + _tileSize * 0.5f;
        float tileAxisB = tilePosition.y * _tileSize + _tileSize * 0.5f;

        switch (_viewType)
        {
            case ViewType.Top:
                return new Vector3(tileAxisA, PlacementDepth, tileAxisB);

            case ViewType.Front:
            case ViewType.Back:
                return new Vector3(tileAxisA, tileAxisB, PlacementDepth);

            case ViewType.Right:
            case ViewType.Left:
                return new Vector3(PlacementDepth, tileAxisB, tileAxisA);
        }

        return Vector3.zero;
    }

    [Serializable]
    private class StagePlacementFile
    {
        public string stageName;
        public string createdAt;
        public List<StagePlacedObjectData> objects = new List<StagePlacedObjectData>();
    }

    [Serializable]
    private class StagePlacedObjectData
    {
        public string objectName;
        public string prefabName;
        public string prefabPath;
        public bool isCombinedMesh;
        public SerializableVector3 position;
        public SerializableVector3 rotationEuler;
        public SerializableVector3 scale;
        public List<SerializableVector2Int> tilePositions = new List<SerializableVector2Int>();
    }

    [Serializable]
    private struct SerializableVector3
    {
        public float x;
        public float y;
        public float z;

        public Vector3 ToVector3()
        {
            return new Vector3(x, y, z);
        }
    }

    [Serializable]
    private struct SerializableVector2Int
    {
        public int x;
        public int y;

        public Vector2Int ToVector2Int()
        {
            return new Vector2Int(x, y);
        }
    }
}