using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

public class CustomTools : EditorWindow
{
    private GameObject _selectedPrefab;
    private float _tileSize = 1f;
    private int _depthLayer = 0;

    private readonly HashSet<Vector2Int> _selectedTiles = new HashSet<Vector2Int>();

    private int _sceneControlId;
    private bool _isDragging;
    private Vector2Int _dragStartTile;

    private const int HOTBAR_SLOT_COUNT = 8;
    private readonly GameObject[] _hotbarPrefabs = new GameObject[HOTBAR_SLOT_COUNT];
    private int _selectedHotbarIndex = 0;

    private const string PLACED_OBJECT_PREFIX = "StageToolObj_";

    private enum ViewType
    {
        Top,
        Front,
        Back,
        Right,
        Left,
    }

    private ViewType _currentViewType = ViewType.Top;

    private enum ToolState
    {
        TileSelect,
        SceneEdit,
    }

    private ToolState _currentToolState = ToolState.TileSelect;

    private float PlacementDepth
    {
        get { return _depthLayer * _tileSize; }
    }

    [MenuItem("CustomTools/Stage Builder")]
    public static void ShowWindow()
    {
        GetWindow<CustomTools>("Stage Builder");
    }

    private void OnEnable()
    {
        SceneView.duringSceneGui += OnSceneGUI;
        SetSceneView2D(ViewType.Top);
    }

    private void OnDisable()
    {
        SceneView.duringSceneGui -= OnSceneGUI;
    }

    private void OnGUI()
    {
        DrawHotbar();

        _selectedPrefab = _hotbarPrefabs[_selectedHotbarIndex];

        EditorGUILayout.LabelField(
            "Selected Prefab",
            _selectedPrefab != null ? _selectedPrefab.name : "None"
        );

        EditorGUI.BeginChangeCheck();

        _tileSize = EditorGUILayout.FloatField("Tile Size", _tileSize);
        _depthLayer = EditorGUILayout.IntField("Depth Layer", _depthLayer);

        if (EditorGUI.EndChangeCheck())
        {
            if (_tileSize <= 0f)
            {
                _tileSize = 0.01f;
            }

            SceneView.RepaintAll();
            Repaint();
        }

        EditorGUILayout.LabelField("Placement Depth", PlacementDepth.ToString());

        EditorGUILayout.Space();

        EditorGUI.BeginChangeCheck();

        _currentToolState = (ToolState)GUILayout.Toolbar(
            (int)_currentToolState,
            new string[] { "Tile Select", "Scene Edit" }
        );

        if (EditorGUI.EndChangeCheck())
        {
            _isDragging = false;
            GUIUtility.hotControl = 0;
            SceneView.RepaintAll();
            Repaint();
        }

        if (GUILayout.Button("Delete Selected Tiles"))
        {
            DeleteSelectedTiles();
        }

        if (GUILayout.Button("Place Selected Tiles"))
        {
            PlaceSelectedTiles();
        }

        if (GUILayout.Button("Clear Selection"))
        {
            _selectedTiles.Clear();
            SceneView.RepaintAll();
        }

        EditorGUILayout.Space();

        if (GUILayout.Button("Top 2D View"))
        {
            SetSceneView2D(ViewType.Top);
        }

        if (GUILayout.Button("Front 2D View"))
        {
            SetSceneView2D(ViewType.Front);
        }

        if (GUILayout.Button("Back 2D View"))
        {
            SetSceneView2D(ViewType.Back);
        }

        if (GUILayout.Button("Right 2D View"))
        {
            SetSceneView2D(ViewType.Right);
        }

        if (GUILayout.Button("Left 2D View"))
        {
            SetSceneView2D(ViewType.Left);
        }
    }

    private void DrawHotbar()
    {
        EditorGUILayout.LabelField("Prefab Hotbar");

        EditorGUILayout.BeginHorizontal();

        for (int slotIndex = 0; slotIndex < HOTBAR_SLOT_COUNT; slotIndex++)
        {
            GUIStyle buttonStyle = new GUIStyle(GUI.skin.button);

            if (slotIndex == _selectedHotbarIndex)
            {
                buttonStyle.normal.textColor = Color.cyan;
                buttonStyle.fontStyle = FontStyle.Bold;
            }

            if (GUILayout.Button((slotIndex + 1).ToString(), buttonStyle, GUILayout.Width(28)))
            {
                _selectedHotbarIndex = slotIndex;
                _selectedPrefab = _hotbarPrefabs[_selectedHotbarIndex];

                Repaint();
                SceneView.RepaintAll();
            }
        }

        EditorGUILayout.EndHorizontal();

        GameObject newPrefab = (GameObject)EditorGUILayout.ObjectField(
            "Slot " + (_selectedHotbarIndex + 1),
            _hotbarPrefabs[_selectedHotbarIndex],
            typeof(GameObject),
            false
        );

        if (newPrefab != _hotbarPrefabs[_selectedHotbarIndex])
        {
            _hotbarPrefabs[_selectedHotbarIndex] = newPrefab;
            _selectedPrefab = newPrefab;

            Repaint();
            SceneView.RepaintAll();
        }
    }

    private void SetSceneView2D(ViewType viewType)
    {
        _currentViewType = viewType;
        _selectedTiles.Clear();

        SceneView sceneView = SceneView.lastActiveSceneView;
        if (sceneView == null) return;

        sceneView.orthographic = true;

        switch (_currentViewType)
        {
            case ViewType.Top:
                sceneView.rotation = Quaternion.Euler(90f, 0f, 0f);
                break;

            case ViewType.Front:
                sceneView.rotation = Quaternion.Euler(0f, 0f, 0f);
                break;

            case ViewType.Back:
                sceneView.rotation = Quaternion.Euler(0f, 180f, 0f);
                break;

            case ViewType.Right:
                sceneView.rotation = Quaternion.Euler(0f, 90f, 0f);
                break;

            case ViewType.Left:
                sceneView.rotation = Quaternion.Euler(0f, -90f, 0f);
                break;
        }

        sceneView.Repaint();
        Repaint();
    }

    private void OnSceneGUI(SceneView sceneView)
    {
        if (_currentToolState != ToolState.TileSelect)
        {
            DrawGrid();
            DrawSelectedTiles();
            return;
        }

        _sceneControlId = GUIUtility.GetControlID(FocusType.Passive);

        Event currentEvent = Event.current;

        if (currentEvent.type == EventType.Layout)
        {
            HandleUtility.AddDefaultControl(_sceneControlId);
        }

        DrawGrid();
        DrawSelectedTiles();

        if (currentEvent.type == EventType.ScrollWheel && HasShift(currentEvent))
        {
            float scrollDelta = GetScrollDelta(currentEvent);

            ChangeHotbarByScroll(scrollDelta);

            currentEvent.Use();
            Repaint();
            sceneView.Repaint();
        }

        if (currentEvent.type == EventType.KeyDown && TrySelectHotbarByKey(currentEvent.keyCode))
        {
            currentEvent.Use();
            Repaint();
            sceneView.Repaint();
        }

        if (currentEvent.type == EventType.MouseDown && currentEvent.button == 0)
        {
            GUIUtility.hotControl = _sceneControlId;

            _dragStartTile = GetMouseTile(currentEvent.mousePosition);
            _isDragging = true;

            _selectedTiles.Clear();
            _selectedTiles.Add(_dragStartTile);

            currentEvent.Use();
            sceneView.Repaint();
        }

        if (currentEvent.type == EventType.MouseDrag &&
            currentEvent.button == 0 &&
            _isDragging &&
            GUIUtility.hotControl == _sceneControlId)
        {
            Vector2Int currentTile = GetMouseTile(currentEvent.mousePosition);

            _selectedTiles.Clear();
            AddTileRange(_dragStartTile, currentTile);

            currentEvent.Use();
            sceneView.Repaint();
        }

        if (currentEvent.type == EventType.MouseUp &&
            currentEvent.button == 0 &&
            GUIUtility.hotControl == _sceneControlId)
        {
            _isDragging = false;
            GUIUtility.hotControl = 0;

            currentEvent.Use();
            sceneView.Repaint();
        }

        if (currentEvent.type == EventType.MouseDown && currentEvent.button == 1)
        {
            _selectedTiles.Clear();

            currentEvent.Use();
            sceneView.Repaint();
        }

        if (currentEvent.type == EventType.KeyDown &&
            (currentEvent.keyCode == KeyCode.Return || currentEvent.keyCode == KeyCode.Space))
        {
            PlaceSelectedTiles();
            currentEvent.Use();
        }
    }

    private bool HasShift(Event currentEvent)
    {
        return (currentEvent.modifiers & EventModifiers.Shift) != 0;
    }

    private float GetScrollDelta(Event currentEvent)
    {
        if (Mathf.Abs(currentEvent.delta.y) >= Mathf.Abs(currentEvent.delta.x))
        {
            return currentEvent.delta.y;
        }

        return currentEvent.delta.x;
    }

    private void ChangeHotbarByScroll(float scrollDelta)
    {
        if (scrollDelta > 0f)
        {
            _selectedHotbarIndex++;
        }
        else if (scrollDelta < 0f)
        {
            _selectedHotbarIndex--;
        }

        if (_selectedHotbarIndex < 0)
        {
            _selectedHotbarIndex = HOTBAR_SLOT_COUNT - 1;
        }
        else if (_selectedHotbarIndex >= HOTBAR_SLOT_COUNT)
        {
            _selectedHotbarIndex = 0;
        }

        _selectedPrefab = _hotbarPrefabs[_selectedHotbarIndex];
    }

    private bool TrySelectHotbarByKey(KeyCode keyCode)
    {
        int hotbarIndex = -1;

        switch (keyCode)
        {
            case KeyCode.Alpha1:
                hotbarIndex = 0;
                break;

            case KeyCode.Alpha2:
                hotbarIndex = 1;
                break;

            case KeyCode.Alpha3:
                hotbarIndex = 2;
                break;

            case KeyCode.Alpha4:
                hotbarIndex = 3;
                break;

            case KeyCode.Alpha5:
                hotbarIndex = 4;
                break;

            case KeyCode.Alpha6:
                hotbarIndex = 5;
                break;

            case KeyCode.Alpha7:
                hotbarIndex = 6;
                break;

            case KeyCode.Alpha8:
                hotbarIndex = 7;
                break;
        }

        if (hotbarIndex < 0 || hotbarIndex >= HOTBAR_SLOT_COUNT)
        {
            return false;
        }

        _selectedHotbarIndex = hotbarIndex;
        _selectedPrefab = _hotbarPrefabs[_selectedHotbarIndex];

        return true;
    }

    private Vector2Int GetMouseTile(Vector2 mousePosition)
    {
        Vector3 worldPosition = GetMouseWorldPosition(mousePosition);

        switch (_currentViewType)
        {
            case ViewType.Top:
                return new Vector2Int(
                    Mathf.FloorToInt(worldPosition.x / _tileSize),
                    Mathf.FloorToInt(worldPosition.z / _tileSize)
                );

            case ViewType.Front:
            case ViewType.Back:
                return new Vector2Int(
                    Mathf.FloorToInt(worldPosition.x / _tileSize),
                    Mathf.FloorToInt(worldPosition.y / _tileSize)
                );

            case ViewType.Right:
            case ViewType.Left:
                return new Vector2Int(
                    Mathf.FloorToInt(worldPosition.z / _tileSize),
                    Mathf.FloorToInt(worldPosition.y / _tileSize)
                );
        }

        return Vector2Int.zero;
    }

    private Vector3 GetMouseWorldPosition(Vector2 mousePosition)
    {
        Ray ray = HandleUtility.GUIPointToWorldRay(mousePosition);
        Plane plane = new Plane(GetPlaneNormal(), GetPlanePoint());

        if (plane.Raycast(ray, out float distance))
        {
            return ray.GetPoint(distance);
        }

        return Vector3.zero;
    }

    private Vector3 GetPlaneNormal()
    {
        switch (_currentViewType)
        {
            case ViewType.Top:
                return Vector3.up;

            case ViewType.Front:
            case ViewType.Back:
                return Vector3.forward;

            case ViewType.Right:
            case ViewType.Left:
                return Vector3.right;
        }

        return Vector3.up;
    }

    private Vector3 GetPlanePoint()
    {
        switch (_currentViewType)
        {
            case ViewType.Top:
                return new Vector3(0f, PlacementDepth, 0f);

            case ViewType.Front:
            case ViewType.Back:
                return new Vector3(0f, 0f, PlacementDepth);

            case ViewType.Right:
            case ViewType.Left:
                return new Vector3(PlacementDepth, 0f, 0f);
        }

        return Vector3.zero;
    }

    private void AddTileRange(Vector2Int startTile, Vector2Int endTile)
    {
        int minX = Mathf.Min(startTile.x, endTile.x);
        int maxX = Mathf.Max(startTile.x, endTile.x);
        int minY = Mathf.Min(startTile.y, endTile.y);
        int maxY = Mathf.Max(startTile.y, endTile.y);

        for (int tileX = minX; tileX <= maxX; tileX++)
        {
            for (int tileY = minY; tileY <= maxY; tileY++)
            {
                _selectedTiles.Add(new Vector2Int(tileX, tileY));
            }
        }
    }

    private void PlaceSelectedTiles()
    {
        if (_selectedPrefab == null) return;

        foreach (Vector2Int tilePosition in _selectedTiles)
        {
            Vector3 worldPosition = TileToWorldCenter(tilePosition);

            GameObject placedObject = (GameObject)PrefabUtility.InstantiatePrefab(_selectedPrefab);
            placedObject.transform.position = worldPosition;
            placedObject.name = PLACED_OBJECT_PREFIX + _selectedPrefab.name;

            Undo.RegisterCreatedObjectUndo(placedObject, "Place Prefab On Tile");
        }
    }

    private Vector3 TileToWorldCenter(Vector2Int tilePosition)
    {
        float tileAxisA = tilePosition.x * _tileSize + _tileSize * 0.5f;
        float tileAxisB = tilePosition.y * _tileSize + _tileSize * 0.5f;

        switch (_currentViewType)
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

    private void DrawGrid()
    {
        Handles.color = new Color(1f, 1f, 1f, 0.25f);

        int gridRange = 100;

        for (int gridIndex = -gridRange; gridIndex <= gridRange; gridIndex++)
        {
            Handles.DrawLine(
                TilePlaneToWorld(gridIndex, -gridRange),
                TilePlaneToWorld(gridIndex, gridRange)
            );

            Handles.DrawLine(
                TilePlaneToWorld(-gridRange, gridIndex),
                TilePlaneToWorld(gridRange, gridIndex)
            );
        }
    }

    private void DrawSelectedTiles()
    {
        foreach (Vector2Int tilePosition in _selectedTiles)
        {
            Vector3[] tileVertices =
            {
                TilePlaneToWorld(tilePosition.x, tilePosition.y),
                TilePlaneToWorld(tilePosition.x + 1, tilePosition.y),
                TilePlaneToWorld(tilePosition.x + 1, tilePosition.y + 1),
                TilePlaneToWorld(tilePosition.x, tilePosition.y + 1),
            };

            Handles.DrawSolidRectangleWithOutline(
                tileVertices,
                new Color(0.2f, 0.6f, 1.0f, 0.35f),
                new Color(0.2f, 0.8f, 1.0f, 1.0f)
            );
        }
    }

    private Vector3 TilePlaneToWorld(float tileX, float tileY)
    {
        float tileAxisA = tileX * _tileSize;
        float tileAxisB = tileY * _tileSize;
        float drawOffset = 0.01f;

        switch (_currentViewType)
        {
            case ViewType.Top:
                return new Vector3(tileAxisA, PlacementDepth + drawOffset, tileAxisB);

            case ViewType.Front:
                return new Vector3(tileAxisA, tileAxisB, PlacementDepth - drawOffset);

            case ViewType.Back:
                return new Vector3(tileAxisA, tileAxisB, PlacementDepth + drawOffset);

            case ViewType.Right:
                return new Vector3(PlacementDepth - drawOffset, tileAxisB, tileAxisA);

            case ViewType.Left:
                return new Vector3(PlacementDepth + drawOffset, tileAxisB, tileAxisA);
        }

        return Vector3.zero;
    }

    private void DeleteSelectedTiles()
    {
        GameObject[] sceneObjects = UnityEngine.Object.FindObjectsByType<GameObject>(FindObjectsSortMode.None);

        foreach (GameObject sceneObject in sceneObjects)
        {
            if (sceneObject == null) continue;
            if (!sceneObject.name.StartsWith(PLACED_OBJECT_PREFIX)) continue;
            if (!IsSameDepth(sceneObject.transform.position)) continue;

            Vector2Int tilePosition = WorldToTile(sceneObject.transform.position);

            if (_selectedTiles.Contains(tilePosition))
            {
                Undo.DestroyObjectImmediate(sceneObject);
            }
        }

        SceneView.RepaintAll();
    }

    private Vector2Int WorldToTile(Vector3 worldPosition)
    {
        switch (_currentViewType)
        {
            case ViewType.Top:
                return new Vector2Int(
                    Mathf.FloorToInt(worldPosition.x / _tileSize),
                    Mathf.FloorToInt(worldPosition.z / _tileSize)
                );

            case ViewType.Front:
            case ViewType.Back:
                return new Vector2Int(
                    Mathf.FloorToInt(worldPosition.x / _tileSize),
                    Mathf.FloorToInt(worldPosition.y / _tileSize)
                );

            case ViewType.Right:
            case ViewType.Left:
                return new Vector2Int(
                    Mathf.FloorToInt(worldPosition.z / _tileSize),
                    Mathf.FloorToInt(worldPosition.y / _tileSize)
                );
        }

        return Vector2Int.zero;
    }

    private bool IsSameDepth(Vector3 worldPosition)
    {
        float depth = GetDepthValue(worldPosition);
        return Mathf.Abs(depth - PlacementDepth) < 0.001f;
    }

    private float GetDepthValue(Vector3 worldPosition)
    {
        switch (_currentViewType)
        {
            case ViewType.Top:
                return worldPosition.y;

            case ViewType.Front:
            case ViewType.Back:
                return worldPosition.z;

            case ViewType.Right:
            case ViewType.Left:
                return worldPosition.x;
        }

        return 0f;
    }
}