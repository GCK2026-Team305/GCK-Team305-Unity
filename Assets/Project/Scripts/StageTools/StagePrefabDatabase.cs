using System;
using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(menuName = "Stage Tools/Stage Prefab Database")]
public class StagePrefabDatabase : ScriptableObject
{
    public List<StagePrefabEntry> entries = new List<StagePrefabEntry>();

    public GameObject FindPrefab(string prefabPath, string prefabName)
    {
        foreach (StagePrefabEntry entry in entries)
        {
            if (!string.IsNullOrEmpty(prefabPath) && entry.prefabPath == prefabPath)
            {
                return entry.prefab;
            }

            if (!string.IsNullOrEmpty(prefabName) && entry.prefabName == prefabName)
            {
                return entry.prefab;
            }
        }

        return null;
    }
}

[Serializable]
public class StagePrefabEntry
{
    public string prefabName;
    public string prefabPath;
    public GameObject prefab;
}