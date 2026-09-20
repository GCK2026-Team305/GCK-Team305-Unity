using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

public static class SettingsMenuPrefabBuilder
{
    const string PrefabPath = "Assets/Project/Resources/UI/settings_menu.prefab";
    const string TitlePath = "Assets/Project/Scenes/TitleScene.unity";

    public static void BuildPlayer()
    {
        PauseMenuPrefabBuilder.ValidateFromCommandLine();
        SettingsValidation.Run();
        var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions {
            scenes = EditorBuildSettings.scenes.Where(scene => scene.enabled).Select(scene => scene.path).ToArray(),
            target = BuildTarget.StandaloneWindows64,
            locationPathName = "Builds/LocalSettings/GCK-Team305.exe",
            options = BuildOptions.StrictMode });
        if (report.summary.result != UnityEditor.Build.Reporting.BuildResult.Succeeded)
            throw new InvalidOperationException("Local settings player build failed: " + report.summary.result);
        Debug.Log("SETTINGS_PLAYER_BUILD PASS");
    }

    public static void Preview()
    {
        EditorSceneManager.OpenScene(TitlePath, OpenSceneMode.Single);
        var cameraObject = new GameObject("SettingsPreviewCamera", typeof(Camera));
        var camera = cameraObject.GetComponent<Camera>();
        camera.enabled = false;
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = new Color(0.025f, 0.025f, 0.03f);
        camera.cullingMask = 1 << 5;
        camera.orthographic = true;
        camera.transform.position = new Vector3(0, 0, -10);
        var texture = new RenderTexture(1920, 1080, 24);
        camera.targetTexture = texture;
        var title = UnityEngine.Object.FindFirstObjectByType<TitleUIManager>();
        var serialized = new SerializedObject(title);
        var logo = (RectTransform)serialized.FindProperty("_titleLogoRect").objectReferenceValue;
        logo.anchoredPosition = new Vector2(serialized.FindProperty("_targetPosX").floatValue, logo.anchoredPosition.y);
        foreach (var group in title.GetComponentsInChildren<CanvasGroup>()) group.alpha = 1f;
        foreach (var canvas in UnityEngine.Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None))
        {
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = camera;
            canvas.planeDistance = 2f;
        }
        GameObject settings = null;
        try
        {
            Capture(camera, texture, "Logs/settings-title.png");
            var entry = UnityEngine.Object.FindFirstObjectByType<TitleSettingsButton>();
            var owner = (CanvasGroup)new SerializedObject(entry).FindProperty("_titleGroup").objectReferenceValue;
            owner.alpha = 0f;
            var pause = UnityEngine.Object.Instantiate(Resources.Load<PauseMenuView>(PauseMenuView.RESOURCE_PATH));
            try
            {
                pause.gameObject.SetActive(true);
                pause.CanvasGroup.alpha = 1f;
                var pauseCanvas = pause.GetComponent<Canvas>();
                pauseCanvas.renderMode = RenderMode.ScreenSpaceCamera;
                pauseCanvas.worldCamera = camera;
                pauseCanvas.planeDistance = 1f;
                Capture(camera, texture, "Logs/pause-menu-reference.png");
            }
            finally { UnityEngine.Object.DestroyImmediate(pause.gameObject); }
            settings = UnityEngine.Object.Instantiate(Resources.Load<SettingsMenuView>(SettingsMenuView.ResourcePath)).gameObject;
            settings.GetComponent<SettingsMenuView>().enabled = false;
            var canvas = settings.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = camera;
            canvas.planeDistance = 1f;
            settings.SetActive(true);
            foreach (var label in settings.GetComponentsInChildren<Text>(true))
            {
                label.font = JapaneseHudFont.GetOrCreate();
                label.font.RequestCharactersInTexture(label.text, label.fontSize, label.fontStyle);
                label.SetAllDirty();
            }
            Capture(camera, texture, "Logs/settings-menu.png");
        }
        finally
        {
            if (settings != null) UnityEngine.Object.DestroyImmediate(settings);
            UnityEngine.Object.DestroyImmediate(cameraObject);
            UnityEngine.Object.DestroyImmediate(texture);
            EditorSceneManager.OpenScene(TitlePath, OpenSceneMode.Single);
        }
        Debug.Log("SETTINGS_PREVIEW PASS");
    }

    static void Capture(Camera camera, RenderTexture target, string path)
    {
        Canvas.ForceUpdateCanvases();
        RenderPipeline.SubmitRenderRequest(camera, new UniversalRenderPipeline.SingleCameraRequest { destination = target });
        var previous = RenderTexture.active;
        var image = new Texture2D(target.width, target.height, TextureFormat.RGB24, false);
        try
        {
            RenderTexture.active = target;
            image.ReadPixels(new Rect(0, 0, target.width, target.height), 0, 0);
            image.Apply();
            File.WriteAllBytes(path, image.EncodeToPNG());
        }
        finally
        {
            RenderTexture.active = previous;
            UnityEngine.Object.DestroyImmediate(image);
        }
    }

    [MenuItem("Tools/Team305/Rebuild Settings Menu")]
    public static void Build()
    {
        PauseMenuPrefabBuilder.Build();
        BuildMenu();
        AddTitleEntry();
        AssetDatabase.SaveAssets();
        Debug.Log("SETTINGS_MENU_BUILD PASS");
    }

    public static void BuildMenuAndPreview()
    {
        var scene = EditorSceneManager.OpenScene(TitlePath, OpenSceneMode.Single);
        var entry = UnityEngine.Object.FindFirstObjectByType<TitleSettingsButton>();
        var title = UnityEngine.Object.FindFirstObjectByType<TitleUIManager>();
        var owner = title.GetComponent<CanvasGroup>();
        if (owner == null) owner = title.gameObject.AddComponent<CanvasGroup>();
        Set(entry, "_titleGroup", owner);
        if (entry.GetComponent<SettingsMenuInput>() == null)
        {
            entry.gameObject.AddComponent<SettingsMenuInput>();
        }
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        BuildMenu();
        SettingsValidation.Run();
        Preview();
    }

    public static void BuildMenu()
    {
        var root = new GameObject("SettingsMenu", typeof(RectTransform), typeof(Canvas),
            typeof(CanvasScaler), typeof(GraphicRaycaster));
        root.SetActive(false);
        root.layer = 5;
        var view = root.AddComponent<SettingsMenuView>();
        var canvas = root.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 1100;
        var scaler = root.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;
        try
        {
            var overlay = Image(root.transform, "Overlay", Vector2.zero, Vector2.zero, new Color(0.01f, 0.01f, 0.012f, 0.72f));
            overlay.raycastTarget = true;
            overlay.rectTransform.anchorMin = Vector2.zero;
            overlay.rectTransform.anchorMax = Vector2.one;
            overlay.rectTransform.offsetMin = overlay.rectTransform.offsetMax = Vector2.zero;
            var panel = Art(root.transform, "Panel", "pause_out_frame.png", Vector2.zero, new Vector2(960, 960));
            Art(panel.transform, "Heading", "pause_option.png", new Vector2(0, 330), new Vector2(450, 100));
            var graphics = Label(panel.transform, "GraphicsLabel", "画質", new Vector2(0, 230), new Vector2(650, 44), 32);
            graphics.fontStyle = FontStyle.Bold;
            Slider quality = QualitySelector(panel.transform, out var qualityLabels);
            Divider(panel.transform, "SectionLine", 58);
            Slider bgm = Row(panel.transform, "Bgm", "BGM", -26, out Text bgmValue);
            Slider se = Row(panel.transform, "Se", "SE", -163, out Text seValue);
            Divider(panel.transform, "FooterLine", -226);
            Button reset = Button(panel.transform, "Reset", "RESET", new Vector2(-168, -291));
            Button back = Button(panel.transform, "Back", "RETURN", new Vector2(168, -291));
            Caption(panel.transform, "SaveNote", "設定は自動で保存されます",
                new Vector2(0, -350), new Vector2(650, 42), 20);
            Navigation(quality, back, bgm);
            Navigation(bgm, quality, se);
            Navigation(se, bgm, reset);
            Navigation(reset, se, quality, back, back);
            Navigation(back, se, quality, reset, reset);
            Set(view, "_quality", quality);
            Set(view, "_bgm", bgm);
            Set(view, "_se", se);
            SetArray(view, "_qualityLabels", qualityLabels);
            Set(view, "_bgmValue", bgmValue);
            Set(view, "_seValue", seValue);
            Set(view, "_reset", reset);
            Set(view, "_back", back);
            if (PrefabUtility.SaveAsPrefabAsset(root, PrefabPath) == null)
                throw new InvalidOperationException("Settings prefab could not be saved.");
        }
        finally { UnityEngine.Object.DestroyImmediate(root); }
        AssetDatabase.SaveAssets();
    }

    static void AddTitleEntry()
    {
        var scene = EditorSceneManager.OpenScene(TitlePath, OpenSceneMode.Single);
        var titleUi = UnityEngine.Object.FindFirstObjectByType<TitleUIManager>();
        if (titleUi == null) throw new InvalidOperationException("Title UI was not found.");
        Transform parent = titleUi.transform;
        var start = parent.Find("Botton").GetComponent<Button>();
        var owner = titleUi.GetComponent<CanvasGroup>();
        if (owner == null) owner = titleUi.gameObject.AddComponent<CanvasGroup>();
        foreach (var input in UnityEngine.Object.FindObjectsByType<UIInputManager>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            input.enabled = false;
        var existing = parent.Find("OptionsButton");
        if (existing != null) UnityEngine.Object.DestroyImmediate(existing.gameObject);
        var pause = Resources.Load<PauseMenuView>(PauseMenuView.RESOURCE_PATH);
        var option = UnityEngine.Object.Instantiate(pause.OptionButton, parent, false);
        option.name = "OptionsButton";
        var rect = option.GetComponent<RectTransform>();
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = new Vector2(36, -294);
        rect.localScale = Vector3.one * 0.6f;
        var entry = option.gameObject.AddComponent<TitleSettingsButton>();
        Set(entry, "_titleGroup", owner);
        Set(entry, "_startButton", start);
        Navigation(start, option, option);
        Navigation(option, start, start);
        UnityEngine.Object.FindFirstObjectByType<EventSystem>().firstSelectedGameObject = start.gameObject;
        EditorSceneManager.MarkSceneDirty(scene);
        if (!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("Title scene could not be saved.");
    }

    static readonly Color Accent = new Color(0.94f, 0.30f, 0.045f);

    static Image Art(Transform parent, string name, string file, Vector2 position, Vector2 size)
    {
        var image = Image(parent, name, position, size, Color.white);
        image.sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Textures/UI/out_game/" + file);
        if (image.sprite == null) throw new InvalidOperationException("Missing pause artwork: " + file);
        image.preserveAspect = true;
        return image;
    }

    static Text Caption(Transform parent, string name, string text, Vector2 position, Vector2 size, float fontSize)
    {
        var label = Label(parent, name, text, position, size, fontSize);
        label.color = new Color(0.76f, 0.69f, 0.58f);
        return label;
    }

    static void Divider(Transform parent, string name, float y) =>
        Image(parent, name, new Vector2(0, y), new Vector2(650, 1), new Color(0.67f, 0.32f, 0.08f, 0.65f));

    static Slider QualitySelector(Transform parent, out Text[] labels)
    {
        var root = new GameObject("QualitySlider", typeof(RectTransform), typeof(Slider));
        root.layer = 5;
        root.transform.SetParent(parent, false);
        Rect(root.GetComponent<RectTransform>(), new Vector2(0, 155), new Vector2(660, 70));
        var track = Image(root.transform, "Track", Vector2.zero, new Vector2(660, 70), Color.clear);
        track.raycastTarget = true;
        for (int i = 0; i < 3; i++)
            Art(root.transform, "Slot" + i, "pause_button.png", new Vector2((i - 1) * 220, 0), new Vector2(210, 70)).color = new Color(0.5f, 0.5f, 0.5f);
        var area = new GameObject("HandleArea", typeof(RectTransform));
        area.transform.SetParent(root.transform, false);
        Rect(area.GetComponent<RectTransform>(), Vector2.zero, new Vector2(440, 70));
        var handle = Art(area.transform, "Handle", "pause_button.png", Vector2.zero, new Vector2(210, 0));
        handle.raycastTarget = true;
        var slider = root.GetComponent<Slider>();
        slider.maxValue = 2;
        slider.wholeNumbers = true;
        slider.handleRect = handle.rectTransform;
        slider.targetGraphic = handle;
        var colors = slider.colors;
        colors.selectedColor = colors.highlightedColor = new Color(1f, 0.9f, 0.2f);
        slider.colors = colors;
        slider.value = 2;
        labels = new Text[3];
        for (int i = 0; i < 3; i++)
        {
            labels[i] = Label(root.transform, "Preset" + i, new[] { "低", "中", "高" }[i],
                new Vector2((i - 1) * 220, 0), new Vector2(195, 64), 28);
            labels[i].fontStyle = FontStyle.Bold;
            labels[i].color = i == 2 ? Color.white : new Color(0.66f, 0.54f, 0.43f);
        }
        return slider;
    }

    static Slider Row(Transform parent, string name, string caption, float y, out Text value)
    {
        var label = Label(parent, name + "Label", caption, new Vector2(-237, y + 46), new Vector2(170, 40), 32);
        label.alignment = TextAnchor.MiddleLeft;
        label.fontStyle = FontStyle.Bold;
        value = Label(parent, name + "Value", "80%", new Vector2(251, y + 46), new Vector2(140, 40), 30);
        value.alignment = TextAnchor.MiddleRight;
        value.color = Accent;
        value.fontStyle = FontStyle.Bold;
        var root = new GameObject(name + "Slider", typeof(RectTransform), typeof(Slider));
        root.layer = 5;
        root.transform.SetParent(parent, false);
        Rect(root.GetComponent<RectTransform>(), new Vector2(0, y), new Vector2(650, 48));
        var hitArea = Image(root.transform, "HitArea", Vector2.zero, new Vector2(650, 48), Color.clear);
        hitArea.raycastTarget = true;
        Image(root.transform, "TrackBorder", Vector2.zero, new Vector2(650, 14), new Color(0.51f, 0.24f, 0.1f));
        Image(root.transform, "Track", Vector2.zero, new Vector2(646, 10), new Color(0.12f, 0.08f, 0.04f));
        var fillArea = new GameObject("FillArea", typeof(RectTransform));
        fillArea.transform.SetParent(root.transform, false);
        Rect(fillArea.GetComponent<RectTransform>(), Vector2.zero, new Vector2(624, 8));
        var fill = Image(fillArea.transform, "Fill", Vector2.zero, Vector2.zero, Accent);
        fill.rectTransform.anchorMin = Vector2.zero;
        fill.rectTransform.anchorMax = Vector2.one;
        var handleArea = new GameObject("HandleArea", typeof(RectTransform));
        handleArea.transform.SetParent(root.transform, false);
        Rect(handleArea.GetComponent<RectTransform>(), Vector2.zero, new Vector2(624, 48));
        var handle = Art(handleArea.transform, "Handle", "pause_button.png", Vector2.zero, new Vector2(28, -10));
        handle.preserveAspect = false;
        Image(handle.transform, "Grip", Vector2.zero, new Vector2(3, 18), new Color(1f, 0.7f, 0.35f));
        handle.raycastTarget = true;
        var slider = root.GetComponent<Slider>();
        slider.maxValue = 20;
        slider.wholeNumbers = true;
        slider.fillRect = fill.rectTransform;
        slider.handleRect = handle.rectTransform;
        slider.targetGraphic = handle;
        slider.value = 16;
        var colors = slider.colors;
        colors.selectedColor = colors.highlightedColor = new Color(1f, 0.9f, 0.2f);
        slider.colors = colors;
        return slider;
    }

    static Button Button(Transform parent, string name, string text, Vector2 position)
    {
        var image = Art(parent, name, "pause_button.png", position, new Vector2(290, 88));
        image.raycastTarget = true;
        var button = image.gameObject.AddComponent<Button>();
        button.targetGraphic = image;
        button.transition = Selectable.Transition.None;
        var label = Label(image.transform, "Label", text, Vector2.zero, new Vector2(246, 64), 36);
        label.fontStyle = FontStyle.Bold;
        label.color = Accent;
        var controller = image.gameObject.AddComponent<CommonButtonStateController>();
        Set(controller, "_targetTransform", image.transform);
        SetArray(controller, "_targetGraphics", new Graphic[] { image });
        var state = new SerializedObject(controller);
        state.FindProperty("_selectedScaleMulti").floatValue = 1.04f;
        state.ApplyModifiedPropertiesWithoutUndo();
        return button;
    }

    static Image Image(Transform parent, string name, Vector2 position, Vector2 size, Color color)
    {
        var root = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        root.layer = 5;
        root.transform.SetParent(parent, false);
        var image = root.GetComponent<Image>();
        Rect(image.rectTransform, position, size);
        image.color = color;
        image.raycastTarget = false;
        return image;
    }

    static Text Label(Transform parent, string name, string text, Vector2 position, Vector2 size, float fontSize)
    {
        var root = new GameObject(name, typeof(RectTransform), typeof(Text));
        root.layer = 5;
        root.transform.SetParent(parent, false);
        var label = root.GetComponent<Text>();
        Rect(label.rectTransform, position, size);
        label.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        label.text = text;
        label.fontSize = Mathf.RoundToInt(fontSize);
        label.alignment = TextAnchor.MiddleCenter;
        label.verticalOverflow = VerticalWrapMode.Overflow;
        label.color = Color.white;
        label.raycastTarget = false;
        return label;
    }

    static void Rect(RectTransform rect, Vector2 position, Vector2 size)
    {
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
    }

    static void Navigation(Selectable item, Selectable up, Selectable down, Selectable left = null, Selectable right = null)
    {
        item.navigation = new Navigation { mode = UnityEngine.UI.Navigation.Mode.Explicit,
            selectOnUp = up, selectOnDown = down, selectOnLeft = left, selectOnRight = right };
    }

    static void Set(UnityEngine.Object target, string field, UnityEngine.Object value)
    {
        var serialized = new SerializedObject(target);
        serialized.FindProperty(field).objectReferenceValue = value;
        serialized.ApplyModifiedPropertiesWithoutUndo();
    }

    static void SetArray(UnityEngine.Object target, string field, UnityEngine.Object[] values)
    {
        var serialized = new SerializedObject(target);
        var array = serialized.FindProperty(field);
        array.arraySize = values.Length;
        for (int i = 0; i < values.Length; i++) array.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
        serialized.ApplyModifiedPropertiesWithoutUndo();
    }
}
