using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;

public class StagePlacementExporter : EditorWindow
{
    private const string DEFAULT_STAGE_NAME = "stage_001";
    private const string DEFAULT_EXPORT_FOLDER = "Assets/Project/Data";
    private const string DEFAULT_EXPORT_ROOT_NAME = "StageTool_PlacedObjects";
    private const string PLACED_OBJECT_PREFIX = "StageToolObj_";
    private const string COMBINED_OBJECT_PREFIX = "StageToolCombined_";

    private string _stageName = DEFAULT_STAGE_NAME;
    private string _exportFolder = DEFAULT_EXPORT_FOLDER;
    private GameObject _exportRootObject;
    private bool _includeManualObjects = true;
    private bool _includeChildrenRecursive = true;

    [MenuItem("CustomTools/Stage Placement Exporter")]
    public static void ShowWindow()
    {
        GetWindow<StagePlacementExporter>("Stage Placement Exporter");
    }

    private void OnGUI()
    {
        EditorGUILayout.LabelField("Stage Placement Exporter");

        _stageName = EditorGUILayout.TextField("Stage Name", _stageName);
        _exportFolder = EditorGUILayout.TextField("Export Folder", _exportFolder);

        _exportRootObject = (GameObject)EditorGUILayout.ObjectField(
            "Export Root Object",
            _exportRootObject,
            typeof(GameObject),
            true
        );

        _includeManualObjects = EditorGUILayout.Toggle("Include Manual Objects", _includeManualObjects);
        _includeChildrenRecursive = EditorGUILayout.Toggle("Include Children Recursive", _includeChildrenRecursive);

        if (GUILayout.Button("Find Default Root"))
        {
            _exportRootObject = GameObject.Find(DEFAULT_EXPORT_ROOT_NAME);
        }

        if (GUILayout.Button("Export Fixed Path"))
        {
            ExportFixedPath();
        }
    }

    private void ExportFixedPath()
    {
        if (_exportRootObject == null)
        {
            _exportRootObject = GameObject.Find(DEFAULT_EXPORT_ROOT_NAME);
        }

        if (_exportRootObject == null)
        {
            EditorUtility.DisplayDialog("Export Failed", "Export root object was not found.", "OK");
            return;
        }

        StagePlacementFile file = CreatePlacementFile();

        if (!Directory.Exists(_exportFolder))
        {
            Directory.CreateDirectory(_exportFolder);
        }

        string safeStageName = string.IsNullOrEmpty(_stageName) ? DEFAULT_STAGE_NAME : _stageName;
        string savePath = Path.Combine(_exportFolder, safeStageName + ".json");

        string json = JsonUtility.ToJson(file, false);
        File.WriteAllText(savePath, json, Encoding.UTF8);

        AssetDatabase.Refresh();

        EditorUtility.DisplayDialog("Export Complete", savePath, "OK");
    }

    private StagePlacementFile CreatePlacementFile()
    {
        StagePlacementFile file = new StagePlacementFile
        {
            stageName = _stageName,
            createdAt = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")
        };

        List<Transform> targets = new List<Transform>();

        if (_includeChildrenRecursive)
        {
            CollectChildrenRecursive(_exportRootObject.transform, targets);
        }
        else
        {
            foreach (Transform child in _exportRootObject.transform)
            {
                targets.Add(child);
            }
        }

        foreach (Transform target in targets)
        {
            GameObject sceneObject = target.gameObject;

            if (!ShouldExportObject(sceneObject))
            {
                continue;
            }

            file.objects.Add(CreateObjectData(sceneObject));
        }

        return file;
    }

    private void CollectChildrenRecursive(Transform root, List<Transform> results)
    {
        foreach (Transform child in root)
        {
            results.Add(child);
            CollectChildrenRecursive(child, results);
        }
    }

    private bool ShouldExportObject(GameObject sceneObject)
    {
        if (sceneObject == null) return false;

        bool isStageToolObject =
            sceneObject.name.StartsWith(PLACED_OBJECT_PREFIX) ||
            sceneObject.name.StartsWith(COMBINED_OBJECT_PREFIX) ||
            sceneObject.GetComponent<StagePlacedObjectInfo>() != null;

        return isStageToolObject || _includeManualObjects;
    }

    private StagePlacedObjectData CreateObjectData(GameObject sceneObject)
    {
        StagePlacedObjectInfo info = sceneObject.GetComponent<StagePlacedObjectInfo>();

        GameObject sourcePrefab = PrefabUtility.GetCorrespondingObjectFromSource(sceneObject);
        string prefabPath = "";

        if (info != null && !string.IsNullOrEmpty(info.prefabPath))
        {
            prefabPath = info.prefabPath;
        }
        else if (sourcePrefab != null)
        {
            prefabPath = AssetDatabase.GetAssetPath(sourcePrefab);
        }

        StagePlacedObjectData data = new StagePlacedObjectData
        {
            objectName = sceneObject.name,
            prefabName = sourcePrefab != null ? sourcePrefab.name : "",
            prefabPath = prefabPath,
            isCombinedMesh = sceneObject.name.StartsWith(COMBINED_OBJECT_PREFIX) || (info != null && info.isCombinedMesh),
            position = SerializableVector3.FromVector3(sceneObject.transform.position),
            rotationEuler = SerializableVector3.FromVector3(sceneObject.transform.rotation.eulerAngles),
            scale = SerializableVector3.FromVector3(sceneObject.transform.localScale)
        };

        if (info != null)
        {
            foreach (Vector2Int tilePosition in info.tilePositions)
            {
                data.tilePositions.Add(SerializableVector2Int.FromVector2Int(tilePosition));
            }
        }

        return data;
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

        public static SerializableVector3 FromVector3(Vector3 value)
        {
            return new SerializableVector3 { x = value.x, y = value.y, z = value.z };
        }
    }

    [Serializable]
    private struct SerializableVector2Int
    {
        public int x;
        public int y;

        public static SerializableVector2Int FromVector2Int(Vector2Int value)
        {
            return new SerializableVector2Int { x = value.x, y = value.y };
        }
    }
}