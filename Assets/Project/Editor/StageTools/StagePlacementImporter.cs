using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

public class StagePlacementImporter : EditorWindow
{
    private const string DEFAULT_IMPORT_PATH = "Assets/Project/Data/stage_001.json";
    private const string IMPORT_PARENT_NAME = "StageTool_ImportedObjects";

    private TextAsset _jsonFile;
    private string _importPath = DEFAULT_IMPORT_PATH;
    private bool _clearBeforeImport = true;

    private float _tileSize = 1f;
    private int _depthLayer = 0;
    private ViewType _viewType = ViewType.Top;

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

    [MenuItem("CustomTools/Stage Placement Importer")]
    public static void ShowWindow()
    {
        GetWindow<StagePlacementImporter>("Stage Placement Importer");
    }

    private void OnGUI()
    {
        EditorGUILayout.LabelField("Stage Placement Importer");

        _jsonFile = (TextAsset)EditorGUILayout.ObjectField(
            "JSON File",
            _jsonFile,
            typeof(TextAsset),
            false
        );

        _importPath = EditorGUILayout.TextField("Import Path", _importPath);
        _clearBeforeImport = EditorGUILayout.Toggle("Clear Before Import", _clearBeforeImport);

        EditorGUILayout.Space();

        _tileSize = EditorGUILayout.FloatField("Tile Size", _tileSize);
        _depthLayer = EditorGUILayout.IntField("Depth Layer", _depthLayer);
        _viewType = (ViewType)EditorGUILayout.EnumPopup("View Type", _viewType);

        if (_tileSize <= 0f)
        {
            _tileSize = 0.01f;
        }

        EditorGUILayout.Space();

        if (GUILayout.Button("Import From JSON Asset"))
        {
            ImportFromJsonAsset();
        }

        if (GUILayout.Button("Import From Fixed Path"))
        {
            ImportFromFixedPath();
        }
    }

    private void ImportFromJsonAsset()
    {
        if (_jsonFile == null)
        {
            EditorUtility.DisplayDialog("Import Failed", "JSON file is not selected.", "OK");
            return;
        }

        ImportFromJson(_jsonFile.text);
    }

    private void ImportFromFixedPath()
    {
        if (!File.Exists(_importPath))
        {
            EditorUtility.DisplayDialog("Import Failed", "JSON file was not found.", "OK");
            return;
        }

        string json = File.ReadAllText(_importPath);
        ImportFromJson(json);
    }

    private void ImportFromJson(string json)
    {
        StagePlacementFile file = JsonUtility.FromJson<StagePlacementFile>(json);

        if (file == null || file.objects == null)
        {
            EditorUtility.DisplayDialog("Import Failed", "JSON format is invalid.", "OK");
            return;
        }

        Transform parentTransform = GetOrCreateImportParent();

        if (_clearBeforeImport)
        {
            ClearChildren(parentTransform);
        }

        int importCount = 0;

        foreach (StagePlacedObjectData objectData in file.objects)
        {
            GameObject importedObject;

            if (objectData.isCombinedMesh)
            {
                importedObject = CreateCombinedMeshObject(objectData, parentTransform);
            }
            else
            {
                importedObject = CreateSingleObject(objectData, parentTransform);
            }

            if (importedObject != null)
            {
                importCount++;
            }
        }

        EditorUtility.DisplayDialog("Import Complete", "Imported objects: " + importCount, "OK");
    }

    private GameObject CreateSingleObject(StagePlacedObjectData objectData, Transform parentTransform)
    {
        GameObject createdObject = null;

        if (!string.IsNullOrEmpty(objectData.prefabPath))
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(objectData.prefabPath);

            if (prefab != null)
            {
                createdObject = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            }
        }

        if (createdObject == null)
        {
            createdObject = new GameObject(string.IsNullOrEmpty(objectData.objectName) ? "ImportedObject" : objectData.objectName);
        }

        createdObject.name = objectData.objectName;
        createdObject.transform.SetParent(parentTransform);
        createdObject.transform.position = objectData.position.ToVector3();
        createdObject.transform.rotation = Quaternion.Euler(objectData.rotationEuler.ToVector3());
        createdObject.transform.localScale = objectData.scale.ToVector3();

        AddPlacedObjectInfo(createdObject, objectData);

        Undo.RegisterCreatedObjectUndo(createdObject, "Import Stage Object");

        return createdObject;
    }

    private GameObject CreateCombinedMeshObject(StagePlacedObjectData objectData, Transform parentTransform)
    {
        if (string.IsNullOrEmpty(objectData.prefabPath))
        {
            return null;
        }

        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(objectData.prefabPath);

        if (prefab == null)
        {
            return null;
        }

        MeshFilter prefabMeshFilter = prefab.GetComponent<MeshFilter>();
        MeshRenderer prefabMeshRenderer = prefab.GetComponent<MeshRenderer>();

        if (prefabMeshFilter == null || prefabMeshRenderer == null || prefabMeshFilter.sharedMesh == null)
        {
            return CreateSingleObject(objectData, parentTransform);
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
                transform = parentTransform.worldToLocalMatrix * worldMatrix
            };

            combineInstances.Add(combineInstance);
        }

        if (combineInstances.Count == 0)
        {
            return null;
        }

        Mesh combinedMesh = new Mesh();
        combinedMesh.name = objectData.objectName + "_Mesh";
        combinedMesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
        combinedMesh.CombineMeshes(combineInstances.ToArray(), true, true);

        GameObject combinedObject = new GameObject(objectData.objectName);
        combinedObject.transform.SetParent(parentTransform, false);

        MeshFilter combinedMeshFilter = combinedObject.AddComponent<MeshFilter>();
        MeshRenderer combinedMeshRenderer = combinedObject.AddComponent<MeshRenderer>();

        combinedMeshFilter.sharedMesh = combinedMesh;
        combinedMeshRenderer.sharedMaterials = prefabMeshRenderer.sharedMaterials;

        AddPlacedObjectInfo(combinedObject, objectData);

        Undo.RegisterCreatedObjectUndo(combinedObject, "Import Combined Stage Object");

        return combinedObject;
    }

    private void AddPlacedObjectInfo(GameObject targetObject, StagePlacedObjectData objectData)
    {
        StagePlacedObjectInfo info = targetObject.GetComponent<StagePlacedObjectInfo>();

        if (info == null)
        {
            info = targetObject.AddComponent<StagePlacedObjectInfo>();
        }

        info.prefabPath = objectData.prefabPath;
        info.isCombinedMesh = objectData.isCombinedMesh;
        info.tilePositions.Clear();

        foreach (SerializableVector2Int tilePosition in objectData.tilePositions)
        {
            info.tilePositions.Add(tilePosition.ToVector2Int());
        }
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

    private Transform GetOrCreateImportParent()
    {
        GameObject parentObject = GameObject.Find(IMPORT_PARENT_NAME);

        if (parentObject == null)
        {
            parentObject = new GameObject(IMPORT_PARENT_NAME);
            Undo.RegisterCreatedObjectUndo(parentObject, "Create Import Parent");
        }

        return parentObject.transform;
    }

    private void ClearChildren(Transform parentTransform)
    {
        List<GameObject> children = new List<GameObject>();

        foreach (Transform child in parentTransform)
        {
            children.Add(child.gameObject);
        }

        foreach (GameObject child in children)
        {
            Undo.DestroyObjectImmediate(child);
        }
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