using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Splines;

public class CustomTools : EditorWindow
{
    // 現在配置するPrefab
    private GameObject _selectedPrefab;

    // 1タイルのワールドサイズ
    private float _tileSize = 1f;

    // 配置する奥行きレイヤー
    private int _depthLayer = 0;

    // タイル選択に使うSpline
    private SplineContainer _selectedSplineContainer;

    // Splineを分割して読む回数
    private int _splineSampleCount = 300;

    // Splineから広げる選択幅
    private int _splineWidth = 1;

    // 選択中のタイル一覧
    private readonly HashSet<Vector2Int> _selectedTiles = new HashSet<Vector2Int>();

    // SceneViewの操作を受け取るためのID
    private int _sceneControlId;

    // ドラッグ選択中かどうか
    private bool _isDragging;

    // ドラッグ開始位置のタイル
    private Vector2Int _dragStartTile;

    // ホットバーの数
    private const int HOTBAR_SLOT_COUNT = 8;

    // グリッドの表示範囲
    private const int GRID_TILE_RANGE = 100;

    // 個別配置の最大数
    private const int MAX_PLACE_OBJECT_COUNT = 50;

    // この数以上なら結合メッシュで配置する
    private const int COMBINE_MESH_THRESHOLD = 50;

    // ホットバーに登録したPrefab一覧
    private readonly GameObject[] _hotbarPrefabs = new GameObject[HOTBAR_SLOT_COUNT];

    // 選択中のホットバー番号
    private int _selectedHotbarIndex = 0;

    // 現在のグリッド中心
    private Vector2Int _gridOriginTile = Vector2Int.zero;

    // WASDで動かすグリッドのずれ
    private Vector2Int _gridOffsetTile = Vector2Int.zero;

    // 個別配置したオブジェクト名の先頭文字
    private const string PLACED_OBJECT_PREFIX = "StageToolObj_";

    // 結合配置したオブジェクト名の先頭文字
    private const string COMBINED_OBJECT_PREFIX = "StageToolCombined_";

    // 配置オブジェクトをまとめる親の名前
    private const string PLACED_OBJECT_PARENT_NAME = "StageTool_PlacedObjects";

    // 編集する向き
    private enum ViewType
    {
        Top,
        Front,
        Back,
        Right,
        Left,
    }

    private ViewType _currentViewType = ViewType.Top;

    // ツールの状態
    private enum ToolState
    {
        TileSelect,
        SceneEdit,
    }

    private ToolState _currentToolState = ToolState.TileSelect;

    // 現在の奥行き位置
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
        SceneView.RepaintAll();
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
        EditorGUILayout.LabelField("Grid Origin", _gridOriginTile.ToString());
        EditorGUILayout.LabelField("Grid Offset", _gridOffsetTile.ToString());
        EditorGUILayout.LabelField("Selected Tiles", _selectedTiles.Count.ToString());
        EditorGUILayout.LabelField("Combine Threshold", COMBINE_MESH_THRESHOLD.ToString());

        if (GUILayout.Button("Reset Grid Offset"))
        {
            _gridOffsetTile = Vector2Int.zero;
            _selectedTiles.Clear();
            SceneView.RepaintAll();
            Repaint();
        }

        EditorGUILayout.Space();

        DrawSplineSelectionGUI();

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

    // ホットバーを表示してPrefabを登録する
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

    // Splineからタイルを選択するUIを表示する
    private void DrawSplineSelectionGUI()
    {
        EditorGUILayout.LabelField("Spline Selection");

        _selectedSplineContainer = (SplineContainer)EditorGUILayout.ObjectField(
            "Spline Container",
            _selectedSplineContainer,
            typeof(SplineContainer),
            true
        );

        _splineSampleCount = EditorGUILayout.IntField("Spline Samples", _splineSampleCount);
        _splineWidth = EditorGUILayout.IntField("Spline Width", _splineWidth);

        if (_splineSampleCount < 2)
        {
            _splineSampleCount = 2;
        }

        if (_splineWidth < 1)
        {
            _splineWidth = 1;
        }

        if (GUILayout.Button("Select Tiles From Spline"))
        {
            SelectTilesFromSpline();
        }
    }

    // SceneViewを指定した向きにする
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

    // SceneView上の表示と入力を処理する
    private void OnSceneGUI(SceneView sceneView)
    {
        UpdateGridOriginFromSceneView(sceneView);

        if (_currentToolState != ToolState.TileSelect)
        {
            DrawGrid();
            DrawSelectedTiles();
            return;
        }

        Event currentEvent = Event.current;

        DrawGrid();
        DrawSelectedTiles();

        if (IsSceneViewNavigationEvent(currentEvent))
        {
            _isDragging = false;
            GUIUtility.hotControl = 0;
            return;
        }

        _sceneControlId = GUIUtility.GetControlID(FocusType.Passive);

        if (currentEvent.type == EventType.Layout)
        {
            HandleUtility.AddDefaultControl(_sceneControlId);
        }

        if (currentEvent.type == EventType.ScrollWheel && HasShift(currentEvent))
        {
            float scrollDelta = GetScrollDelta(currentEvent);
            ChangeHotbarByScroll(scrollDelta);

            currentEvent.Use();
            Repaint();
            sceneView.Repaint();
        }

        if (currentEvent.type == EventType.KeyDown && TryMoveGridByKey(currentEvent.keyCode))
        {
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

        if (currentEvent.type == EventType.KeyDown && currentEvent.keyCode == KeyCode.Escape)
        {
            _selectedTiles.Clear();
            _isDragging = false;
            GUIUtility.hotControl = 0;

            currentEvent.Use();
            sceneView.Repaint();
        }

        if (currentEvent.type == EventType.MouseDown && currentEvent.button == 0)
        {
            if (!TryGetMouseTile(currentEvent.mousePosition, out _dragStartTile))
            {
                _isDragging = false;
                GUIUtility.hotControl = 0;

                currentEvent.Use();
                sceneView.Repaint();
                return;
            }

            GUIUtility.hotControl = _sceneControlId;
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
            currentTile = ClampTileToGridRange(currentTile);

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

        if (currentEvent.type == EventType.KeyDown &&
            (currentEvent.keyCode == KeyCode.Return || currentEvent.keyCode == KeyCode.Space))
        {
            PlaceSelectedTiles();
            currentEvent.Use();
        }
    }

    // SceneViewの中心からグリッド中心を決める
    private void UpdateGridOriginFromSceneView(SceneView sceneView)
    {
        if (sceneView == null) return;

        Vector2Int sceneCenterTile = WorldToTile(sceneView.pivot);
        _gridOriginTile = sceneCenterTile + _gridOffsetTile;
    }

    // SceneViewの視点操作に使う入力かどうか
    private bool IsSceneViewNavigationEvent(Event currentEvent)
    {
        if (currentEvent.alt)
        {
            return true;
        }

        if (currentEvent.type == EventType.MouseDown ||
            currentEvent.type == EventType.MouseDrag ||
            currentEvent.type == EventType.MouseUp)
        {
            return currentEvent.button == 1 || currentEvent.button == 2;
        }

        return false;
    }

    private bool HasShift(Event currentEvent)
    {
        return (currentEvent.modifiers & EventModifiers.Shift) != 0;
    }

    // スクロール量を取得する
    private float GetScrollDelta(Event currentEvent)
    {
        if (Mathf.Abs(currentEvent.delta.y) >= Mathf.Abs(currentEvent.delta.x))
        {
            return currentEvent.delta.y;
        }

        return currentEvent.delta.x;
    }

    // スクロールでホットバーを切り替える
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

    // WASDでグリッドのずれを変える
    private bool TryMoveGridByKey(KeyCode keyCode)
    {
        Vector2Int moveDirection = Vector2Int.zero;

        switch (keyCode)
        {
            case KeyCode.W:
                moveDirection = Vector2Int.up;
                break;

            case KeyCode.S:
                moveDirection = Vector2Int.down;
                break;

            case KeyCode.A:
                moveDirection = Vector2Int.left;
                break;

            case KeyCode.D:
                moveDirection = Vector2Int.right;
                break;
        }

        if (moveDirection == Vector2Int.zero)
        {
            return false;
        }

        _gridOffsetTile += moveDirection;
        _selectedTiles.Clear();

        return true;
    }

    // 数字キーでホットバーを切り替える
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

    // Splineの通る場所をタイル選択に変換する
    private void SelectTilesFromSpline()
    {
        if (_selectedSplineContainer == null) return;

        _selectedTiles.Clear();

        Vector2Int? previousTile = null;

        for (int sampleIndex = 0; sampleIndex <= _splineSampleCount; sampleIndex++)
        {
            float t = sampleIndex / (float)_splineSampleCount;
            Vector3 worldPosition = _selectedSplineContainer.EvaluatePosition(t);

            Vector2Int currentTile = WorldToTile(worldPosition);

            if (previousTile.HasValue)
            {
                AddTileLineWithWidth(previousTile.Value, currentTile, _splineWidth);
            }
            else
            {
                AddTileWithWidth(currentTile, _splineWidth);
            }

            previousTile = currentTile;
        }

        SceneView.RepaintAll();
        Repaint();
    }

    // タイル間を線でつなげて幅をつける
    private void AddTileLineWithWidth(Vector2Int startTile, Vector2Int endTile, int width)
    {
        int deltaX = Mathf.Abs(endTile.x - startTile.x);
        int deltaY = Mathf.Abs(endTile.y - startTile.y);

        int stepX = startTile.x < endTile.x ? 1 : -1;
        int stepY = startTile.y < endTile.y ? 1 : -1;

        int error = deltaX - deltaY;

        Vector2Int currentTile = startTile;

        while (true)
        {
            AddTileWithWidth(currentTile, width);

            if (currentTile == endTile)
            {
                break;
            }

            int doubledError = error * 2;

            if (doubledError > -deltaY)
            {
                error -= deltaY;
                currentTile.x += stepX;
            }

            if (doubledError < deltaX)
            {
                error += deltaX;
                currentTile.y += stepY;
            }
        }
    }

    // 中心タイルの周囲を幅つきで追加する
    private void AddTileWithWidth(Vector2Int centerTile, int width)
    {
        int radius = Mathf.Max(0, width - 1);

        for (int offsetX = -radius; offsetX <= radius; offsetX++)
        {
            for (int offsetY = -radius; offsetY <= radius; offsetY++)
            {
                Vector2Int tilePosition = new Vector2Int(
                    centerTile.x + offsetX,
                    centerTile.y + offsetY
                );

                if (IsTileInGridRange(tilePosition))
                {
                    _selectedTiles.Add(tilePosition);
                }
            }
        }
    }

    private bool TryGetMouseTile(Vector2 mousePosition, out Vector2Int tilePosition)
    {
        tilePosition = GetMouseTile(mousePosition);
        return IsTileInGridRange(tilePosition);
    }

    // 表示中のグリッド範囲内かどうか
    private bool IsTileInGridRange(Vector2Int tilePosition)
    {
        int minX = _gridOriginTile.x - GRID_TILE_RANGE;
        int maxX = _gridOriginTile.x + GRID_TILE_RANGE;
        int minY = _gridOriginTile.y - GRID_TILE_RANGE;
        int maxY = _gridOriginTile.y + GRID_TILE_RANGE;

        return tilePosition.x >= minX &&
               tilePosition.x < maxX &&
               tilePosition.y >= minY &&
               tilePosition.y < maxY;
    }

    // タイル座標を表示中のグリッド内に収める
    private Vector2Int ClampTileToGridRange(Vector2Int tilePosition)
    {
        int minX = _gridOriginTile.x - GRID_TILE_RANGE;
        int maxX = _gridOriginTile.x + GRID_TILE_RANGE - 1;
        int minY = _gridOriginTile.y - GRID_TILE_RANGE;
        int maxY = _gridOriginTile.y + GRID_TILE_RANGE - 1;

        return new Vector2Int(
            Mathf.Clamp(tilePosition.x, minX, maxX),
            Mathf.Clamp(tilePosition.y, minY, maxY)
        );
    }

    // マウス位置をタイル座標に変換する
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

    // マウス位置から編集平面上のワールド座標を取得する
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

    // 編集平面の向きを取得する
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

    // 編集平面の位置を取得する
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

    // ドラッグ範囲のタイルを選択する
    private void AddTileRange(Vector2Int startTile, Vector2Int endTile)
    {
        startTile = ClampTileToGridRange(startTile);
        endTile = ClampTileToGridRange(endTile);

        int minX = Mathf.Min(startTile.x, endTile.x);
        int maxX = Mathf.Max(startTile.x, endTile.x);
        int minY = Mathf.Min(startTile.y, endTile.y);
        int maxY = Mathf.Max(startTile.y, endTile.y);

        for (int tileX = minX; tileX <= maxX; tileX++)
        {
            for (int tileY = minY; tileY <= maxY; tileY++)
            {
                Vector2Int tilePosition = new Vector2Int(tileX, tileY);

                if (IsTileInGridRange(tilePosition))
                {
                    _selectedTiles.Add(tilePosition);
                }
            }
        }
    }

    // 選択タイルにPrefabを配置する
    private void PlaceSelectedTiles()
    {
        if (_selectedPrefab == null) return;

        if (_selectedTiles.Count >= COMBINE_MESH_THRESHOLD)
        {
            PlaceSelectedTilesAsCombinedMesh();
            return;
        }

        PlaceSelectedTilesAsIndividualObjects();
    }

    // Prefabを個別に配置する
    private void PlaceSelectedTilesAsIndividualObjects()
    {
        int placedCount = 0;
        Transform parentTransform = GetOrCreatePlacedObjectParent();

        foreach (Vector2Int tilePosition in _selectedTiles)
        {
            if (placedCount >= MAX_PLACE_OBJECT_COUNT)
            {
                ShowNotification(new GUIContent("Max place object count reached."));
                break;
            }

            Vector3 worldPosition = TileToWorldCenter(tilePosition);

            GameObject placedObject = (GameObject)PrefabUtility.InstantiatePrefab(_selectedPrefab);
            placedObject.transform.SetParent(parentTransform);
            placedObject.transform.position = worldPosition;
            placedObject.name = PLACED_OBJECT_PREFIX + _selectedPrefab.name;

            StagePlacedObjectInfo info = placedObject.AddComponent<StagePlacedObjectInfo>();
            info.prefabPath = AssetDatabase.GetAssetPath(_selectedPrefab);
            info.isCombinedMesh = false;
            info.tilePositions.Add(tilePosition);

            Undo.RegisterCreatedObjectUndo(placedObject, "Place Prefab On Tile");

            placedCount++;
        }
    }

    // 複数のPrefabメッシュを1つにまとめて配置する
    private void PlaceSelectedTilesAsCombinedMesh()
    {
        MeshFilter prefabMeshFilter = _selectedPrefab.GetComponent<MeshFilter>();
        MeshRenderer prefabMeshRenderer = _selectedPrefab.GetComponent<MeshRenderer>();

        if (prefabMeshFilter == null || prefabMeshRenderer == null || prefabMeshFilter.sharedMesh == null)
        {
            ShowNotification(new GUIContent("Selected Prefab cannot be combined. MeshFilter and MeshRenderer are required."));
            PlaceSelectedTilesAsIndividualObjects();
            return;
        }

        Transform parentTransform = GetOrCreatePlacedObjectParent();

        List<CombineInstance> combineInstances = new List<CombineInstance>();

        foreach (Vector2Int tilePosition in _selectedTiles)
        {
            Vector3 worldPosition = TileToWorldCenter(tilePosition);

            Matrix4x4 worldMatrix = Matrix4x4.TRS(
                worldPosition,
                _selectedPrefab.transform.rotation,
                _selectedPrefab.transform.localScale
            );

            CombineInstance combineInstance = new CombineInstance
            {
                mesh = prefabMeshFilter.sharedMesh,
                transform = parentTransform.worldToLocalMatrix * worldMatrix
            };

            combineInstances.Add(combineInstance);
        }

        Mesh combinedMesh = new Mesh();
        combinedMesh.name = COMBINED_OBJECT_PREFIX + _selectedPrefab.name + "_Mesh";
        combinedMesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
        combinedMesh.CombineMeshes(combineInstances.ToArray(), true, true);

        GameObject combinedObject = new GameObject(COMBINED_OBJECT_PREFIX + _selectedPrefab.name);
        combinedObject.transform.SetParent(parentTransform, false);

        MeshFilter combinedMeshFilter = combinedObject.AddComponent<MeshFilter>();
        MeshRenderer combinedMeshRenderer = combinedObject.AddComponent<MeshRenderer>();

        combinedMeshFilter.sharedMesh = combinedMesh;
        combinedMeshRenderer.sharedMaterials = prefabMeshRenderer.sharedMaterials;

        StagePlacedObjectInfo info = combinedObject.AddComponent<StagePlacedObjectInfo>();
        info.prefabPath = AssetDatabase.GetAssetPath(_selectedPrefab);
        info.isCombinedMesh = true;
        info.tilePositions.AddRange(_selectedTiles);

        Undo.RegisterCreatedObjectUndo(combinedObject, "Place Combined Mesh");
    }

    // 配置オブジェクト用の親を取得する
    private Transform GetOrCreatePlacedObjectParent()
    {
        GameObject parentObject = GameObject.Find(PLACED_OBJECT_PARENT_NAME);

        if (parentObject == null)
        {
            parentObject = new GameObject(PLACED_OBJECT_PARENT_NAME);
            Undo.RegisterCreatedObjectUndo(parentObject, "Create Stage Tool Parent");
        }

        return parentObject.transform;
    }

    // タイル座標をワールド座標に変換する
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

    // グリッド線を描画する
    private void DrawGrid()
    {
        Handles.color = new Color(1f, 1f, 1f, 0.25f);

        int minX = _gridOriginTile.x - GRID_TILE_RANGE;
        int maxX = _gridOriginTile.x + GRID_TILE_RANGE;
        int minY = _gridOriginTile.y - GRID_TILE_RANGE;
        int maxY = _gridOriginTile.y + GRID_TILE_RANGE;

        for (int tileX = minX; tileX <= maxX; tileX++)
        {
            Handles.DrawLine(
                TilePlaneToWorld(tileX, minY),
                TilePlaneToWorld(tileX, maxY)
            );
        }

        for (int tileY = minY; tileY <= maxY; tileY++)
        {
            Handles.DrawLine(
                TilePlaneToWorld(minX, tileY),
                TilePlaneToWorld(maxX, tileY)
            );
        }
    }

    // 選択中タイルを描画する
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

    // タイル平面座標をワールド座標に変換する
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

    // 選択中タイルにある配置済みオブジェクトを削除する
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

    // ワールド座標をタイル座標に変換する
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

    // 現在の奥行きと同じ場所かどうか
    private bool IsSameDepth(Vector3 worldPosition)
    {
        float depth = GetDepthValue(worldPosition);
        return Mathf.Abs(depth - PlacementDepth) < 0.001f;
    }

    // 現在の向きに応じた奥行き値を取得する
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