using System;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public static class GameOverMenuPrefabBuilder
{
    const string TEXTURE_FOLDER = "Assets/Textures/UI/out_game";
    const string PREFAB_FOLDER = "Assets/Project/Resources/UI";
    const string PREFAB_PATH = PREFAB_FOLDER + "/game_over_menu.prefab";

    static readonly string[] _textureNames =
    {
        "game_over_title.png",
        "result_text_title_UI.png",
        "pause_text_quit_UI_.png",
        "pause_retry.png",
        "pause_button.png"
    };

    [MenuItem("Tools/Team305/Rebuild Game Over Menu")]
    public static void Build()
    {
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        ConfigureTextureImports();
        EnsureAssetFolder(PREFAB_FOLDER);

        GameObject root = CreateRoot();
        try
        {
            BuildContent(root);
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, PREFAB_PATH);
            if (prefab == null)
            {
                throw new InvalidOperationException($"Failed to save {PREFAB_PATH}.");
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            ValidatePrefab();
            Debug.Log($"GAME_OVER_MENU_BUILD PASS {PREFAB_PATH}");
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(root);
        }
    }

    public static void BuildFromCommandLine()
    {
        Build();
    }

    public static void ValidateFromCommandLine()
    {
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        ValidatePrefab();
        Debug.Log($"GAME_OVER_MENU_VALIDATE PASS {PREFAB_PATH}");
    }

    static GameObject CreateRoot()
    {
        GameObject root = new GameObject(
            "GameOverMenu",
            typeof(RectTransform),
            typeof(Canvas),
            typeof(CanvasScaler),
            typeof(GraphicRaycaster),
            typeof(GameOverMenuView)
        );
        root.layer = LayerMask.NameToLayer("UI");

        Stretch(root.GetComponent<RectTransform>());

        Canvas canvas = root.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 1000;

        CanvasScaler canvasScaler = root.GetComponent<CanvasScaler>();
        canvasScaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        canvasScaler.referenceResolution = new Vector2(1920f, 1080f);
        canvasScaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        canvasScaler.matchWidthOrHeight = 0.5f;
        canvasScaler.referencePixelsPerUnit = 100f;
        return root;
    }

    static void BuildContent(GameObject root)
    {
        Image backgroundImage = CreateImage(root.transform, "Background", null, false);
        backgroundImage.color = new Color(0.02f, 0.02f, 0.025f, 1f);
        Stretch(backgroundImage.rectTransform);

        Image titleImage = CreateImage(root.transform, "GameOverTitle", LoadSprite("game_over_title.png"), false);
        ConfigureRect(titleImage.rectTransform, new Vector2(0f, 260f), new Vector2(1200f, 700f));
        titleImage.preserveAspect = true;

        Button restartButton = BuildButton(root.transform, "RestartButton", "RETRY", new Vector2(0f, 40f), "pause_retry.png");
        Button titleButton = BuildButton(root.transform, "TitleButton", "TITLE", new Vector2(0f, -120f), "result_text_title_UI.png");
        Button quitButton = BuildButton(root.transform, "QuitButton", "QUIT", new Vector2(0f, -280f), "pause_text_quit_UI_.png");
        ConfigureNavigation(restartButton, titleButton, quitButton);

        GameOverMenuView view = root.GetComponent<GameOverMenuView>();
        SetObjectReference(view, "_restartButton", restartButton);
        SetObjectReference(view, "_titleButton", titleButton);
        SetObjectReference(view, "_quitButton", quitButton);
    }

    static Button BuildButton(
        Transform parent,
        string objectName,
        string buttonLabel,
        Vector2 anchoredPosition,
        string labelTextureName = null
    )
    {
        GameObject buttonObject = new GameObject(
            objectName,
            typeof(RectTransform),
            typeof(CanvasRenderer),
            typeof(Image),
            typeof(Button),
            typeof(CommonButtonStateController)
        );
        buttonObject.layer = LayerMask.NameToLayer("UI");
        buttonObject.transform.SetParent(parent, false);

        RectTransform buttonRect = buttonObject.GetComponent<RectTransform>();
        ConfigureRect(buttonRect, anchoredPosition, new Vector2(420f, 160f));

        Image frameImage = buttonObject.GetComponent<Image>();
        frameImage.sprite = LoadSprite("pause_button.png");
        frameImage.color = Color.white;
        frameImage.preserveAspect = true;
        frameImage.raycastTarget = true;
        frameImage.maskable = false;

        Button button = buttonObject.GetComponent<Button>();
        button.targetGraphic = frameImage;
        button.transition = Selectable.Transition.None;

        Graphic label;
        if (labelTextureName == null)
        {
            label = CreateLabel(buttonObject.transform, buttonLabel);
        }
        else
        {
            Image labelImage = CreateImage(buttonObject.transform, "Label", LoadSprite(labelTextureName), false);
            float labelWidth = Mathf.Min(280f, 66f * labelImage.sprite.rect.width / labelImage.sprite.rect.height);
            ConfigureRect(labelImage.rectTransform, new Vector2(-140f + labelWidth * 0.5f, 0f), new Vector2(labelWidth, 66f));
            labelImage.preserveAspect = true;
            label = labelImage;
        }
        ConfigureStateController(
            buttonObject.GetComponent<CommonButtonStateController>(),
            buttonRect,
            new Graphic[] { frameImage, label }
        );
        return button;
    }

    static TextMeshProUGUI CreateLabel(Transform parent, string text)
    {
        TMP_FontAsset font = TMP_Settings.defaultFontAsset;
        if (font == null || font.material == null)
        {
            throw new InvalidOperationException("TextMesh Pro default font or material is missing.");
        }

        GameObject labelObject = new GameObject(
            "Label",
            typeof(RectTransform),
            typeof(CanvasRenderer),
            typeof(TextMeshProUGUI)
        );
        labelObject.layer = LayerMask.NameToLayer("UI");
        labelObject.transform.SetParent(parent, false);

        RectTransform labelRect = labelObject.GetComponent<RectTransform>();
        ConfigureRect(labelRect, Vector2.zero, new Vector2(280f, 66f));

        TextMeshProUGUI labelText = labelObject.GetComponent<TextMeshProUGUI>();
        labelText.text = text;
        labelText.font = font;
        labelText.fontSharedMaterial = font.material;
        labelText.fontSize = 32f;
        labelText.fontStyle = FontStyles.Bold;
        labelText.alignment = TextAlignmentOptions.Center;
        labelText.color = Color.white;
        labelText.enableVertexGradient = true;
        labelText.colorGradient = new VertexGradient(new Color32(239, 79, 15, 255));
        labelText.raycastTarget = false;
        return labelText;
    }

    static void ConfigureNavigation(
        Button restartButton,
        Button titleButton,
        Button quitButton)
    {
        Navigation restartNavigation = restartButton.navigation;
        restartNavigation.mode = Navigation.Mode.Explicit;
        restartNavigation.selectOnUp = quitButton;
        restartNavigation.selectOnDown = titleButton;
        restartButton.navigation = restartNavigation;

        Navigation titleNavigation = titleButton.navigation;
        titleNavigation.mode = Navigation.Mode.Explicit;
        titleNavigation.selectOnUp = restartButton;
        titleNavigation.selectOnDown = quitButton;
        titleButton.navigation = titleNavigation;

        Navigation quitNavigation = quitButton.navigation;
        quitNavigation.mode = Navigation.Mode.Explicit;
        quitNavigation.selectOnUp = titleButton;
        quitNavigation.selectOnDown = restartButton;
        quitButton.navigation = quitNavigation;
    }

    static void ConfigureStateController(
        CommonButtonStateController controller,
        Transform targetTransform,
        Graphic[] graphics
    )
    {
        SerializedObject serializedObject = new SerializedObject(controller);
        SerializedProperty graphicsProperty = serializedObject.FindProperty("_targetGraphics");
        graphicsProperty.arraySize = graphics.Length;
        for (int i = 0; i < graphics.Length; i++)
        {
            graphicsProperty.GetArrayElementAtIndex(i).objectReferenceValue = graphics[i];
        }

        serializedObject.FindProperty("_targetTransform").objectReferenceValue = targetTransform;
        serializedObject.FindProperty("_normalColor").colorValue = Color.white;
        serializedObject.FindProperty("_selectedColor").colorValue = new Color(1f, 0.9f, 0.2f, 1f);
        serializedObject.FindProperty("_pressedColor").colorValue = new Color(0.8f, 0.8f, 0.8f, 1f);
        serializedObject.FindProperty("_disabledColor").colorValue = new Color(0.4f, 0.4f, 0.4f, 1f);
        serializedObject.FindProperty("_normalScaleMulti").floatValue = 1f;
        serializedObject.FindProperty("_selectedScaleMulti").floatValue = 1.04f;
        serializedObject.FindProperty("_pressedScaleMulti").floatValue = 0.95f;
        serializedObject.FindProperty("_scaleSpeed").floatValue = 15f;
        serializedObject.ApplyModifiedPropertiesWithoutUndo();
    }

    static Image CreateImage(Transform parent, string objectName, Sprite sprite, bool isRaycastTarget)
    {
        GameObject imageObject = new GameObject(
            objectName,
            typeof(RectTransform),
            typeof(CanvasRenderer),
            typeof(Image)
        );
        imageObject.layer = LayerMask.NameToLayer("UI");
        imageObject.transform.SetParent(parent, false);

        Image image = imageObject.GetComponent<Image>();
        image.sprite = sprite;
        image.color = Color.white;
        image.raycastTarget = isRaycastTarget;
        image.maskable = false;
        return image;
    }

    static void ConfigureTextureImports()
    {
        for (int i = 0; i < _textureNames.Length; i++)
        {
            string assetPath = TEXTURE_FOLDER + "/" + _textureNames[i];
            TextureImporter importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (importer == null)
            {
                throw new InvalidOperationException($"Missing UI texture: {assetPath}");
            }

            bool hasImportChanged = false;
            hasImportChanged |= SetIfDifferent(importer.textureType, TextureImporterType.Sprite, value => importer.textureType = value);
            hasImportChanged |= SetIfDifferent(importer.spriteImportMode, SpriteImportMode.Single, value => importer.spriteImportMode = value);
            hasImportChanged |= SetIfDifferent(importer.mipmapEnabled, false, value => importer.mipmapEnabled = value);
            hasImportChanged |= SetIfDifferent(importer.alphaIsTransparency, true, value => importer.alphaIsTransparency = value);
            hasImportChanged |= SetIfDifferent(importer.wrapMode, TextureWrapMode.Clamp, value => importer.wrapMode = value);

            if (hasImportChanged)
            {
                importer.SaveAndReimport();
            }
        }
    }

    static bool SetIfDifferent<T>(T current, T expected, Action<T> setter)
    {
        if (Equals(current, expected))
        {
            return false;
        }

        setter(expected);
        return true;
    }

    static Sprite LoadSprite(string fileName)
    {
        string assetPath = TEXTURE_FOLDER + "/" + fileName;
        Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
        if (sprite == null)
        {
            throw new InvalidOperationException($"UI sprite could not be loaded: {assetPath}");
        }

        return sprite;
    }

    static void ValidatePrefab()
    {
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PREFAB_PATH);
        GameOverMenuView view = prefab != null ? prefab.GetComponent<GameOverMenuView>() : null;
        if (view == null || !view.IsConfigured)
        {
            throw new InvalidOperationException("Game Over menu prefab is missing required view bindings.");
        }

        GameOverMenuView resourcesView = Resources.Load<GameOverMenuView>(GameOverMenuView.RESOURCE_PATH);
        if (resourcesView != view)
        {
            throw new InvalidOperationException(
                $"Game Over menu is not loadable from Resources/{GameOverMenuView.RESOURCE_PATH}.prefab."
            );
        }

        Canvas canvas = prefab.GetComponent<Canvas>();
        CanvasScaler canvasScaler = prefab.GetComponent<CanvasScaler>();
        if (canvas == null || canvas.renderMode != RenderMode.ScreenSpaceOverlay || canvas.sortingOrder != 1000)
        {
            throw new InvalidOperationException("Game Over menu Canvas settings are invalid.");
        }

        if (canvasScaler == null ||
            canvasScaler.uiScaleMode != CanvasScaler.ScaleMode.ScaleWithScreenSize ||
            canvasScaler.referenceResolution != new Vector2(1920f, 1080f) ||
            !Mathf.Approximately(canvasScaler.matchWidthOrHeight, 0.5f))
        {
            throw new InvalidOperationException("Game Over menu CanvasScaler settings are invalid.");
        }

        ValidateSprite(prefab.transform.Find("GameOverTitle"), "game_over_title.png", "Game Over title");
        ValidateButton(view.RestartButton, view.QuitButton, view.TitleButton, "RETRY", "pause_retry.png");
        ValidateButton(view.TitleButton, view.RestartButton, view.QuitButton, "TITLE", "result_text_title_UI.png");
        ValidateButton(view.QuitButton, view.TitleButton, view.RestartButton, "QUIT", "pause_text_quit_UI_.png");
        ValidateMissingScripts(prefab);
    }

    static void ValidateButton(
        Button button,
        Button upButton,
        Button downButton,
        string expectedLabel,
        string expectedLabelTexture = null)
    {
        if (button == null || button.transition != Selectable.Transition.None)
        {
            throw new InvalidOperationException($"Game Over {expectedLabel} button settings are invalid.");
        }

        Image frameImage = button.GetComponent<Image>();
        CommonButtonStateController stateController = button.GetComponent<CommonButtonStateController>();
        TextMeshProUGUI labelText = button.GetComponentInChildren<TextMeshProUGUI>(true);
        if (frameImage == null || frameImage.sprite != LoadSprite("pause_button.png") ||
            stateController == null)
        {
            throw new InvalidOperationException($"Game Over {expectedLabel} button visuals are invalid.");
        }

        if (expectedLabelTexture == null)
        {
            if (labelText == null || labelText.text != expectedLabel ||
                labelText.font == null || labelText.fontSharedMaterial == null)
                throw new InvalidOperationException($"Game Over {expectedLabel} text is invalid.");
        }
        else
        {
            ValidateSprite(button.transform.Find("Label"), expectedLabelTexture, expectedLabel);
            Image labelImage = button.transform.Find("Label").GetComponent<Image>();
            if (!labelImage.preserveAspect || labelImage.raycastTarget || labelText != null)
                throw new InvalidOperationException($"Game Over {expectedLabel} sprite label settings are invalid.");
        }

        Navigation navigation = button.navigation;
        if (navigation.mode != Navigation.Mode.Explicit ||
            navigation.selectOnUp != upButton ||
            navigation.selectOnDown != downButton)
        {
            throw new InvalidOperationException($"Game Over {expectedLabel} navigation is invalid.");
        }

        SerializedObject serializedObject = new SerializedObject(stateController);
        SerializedProperty graphicsProperty = serializedObject.FindProperty("_targetGraphics");
        SerializedProperty targetTransformProperty = serializedObject.FindProperty("_targetTransform");
        if (graphicsProperty == null ||
            graphicsProperty.arraySize != 2 ||
            targetTransformProperty.objectReferenceValue != button.transform)
        {
            throw new InvalidOperationException($"Game Over {expectedLabel} state-controller bindings are invalid.");
        }

        for (int i = 0; i < graphicsProperty.arraySize; i++)
        {
            if (graphicsProperty.GetArrayElementAtIndex(i).objectReferenceValue == null)
            {
                throw new InvalidOperationException($"Game Over {expectedLabel} has a missing state graphic.");
            }
        }
    }

    static void ValidateSprite(Transform transform, string expectedFileName, string label)
    {
        Image image = transform != null ? transform.GetComponent<Image>() : null;
        if (image == null || image.sprite != LoadSprite(expectedFileName))
        {
            throw new InvalidOperationException($"Game Over {label} sprite is missing or incorrect.");
        }
    }

    static void ValidateMissingScripts(GameObject prefab)
    {
        Transform[] transforms = prefab.GetComponentsInChildren<Transform>(true);
        for (int i = 0; i < transforms.Length; i++)
        {
            int missingScriptCount = GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(transforms[i].gameObject);
            if (missingScriptCount > 0)
            {
                throw new InvalidOperationException(
                    $"Game Over object {transforms[i].name} has {missingScriptCount} missing script(s)."
                );
            }
        }
    }

    static void SetObjectReference(UnityEngine.Object target, string propertyName, UnityEngine.Object value)
    {
        SerializedObject serializedObject = new SerializedObject(target);
        SerializedProperty property = serializedObject.FindProperty(propertyName);
        if (property == null)
        {
            throw new InvalidOperationException(
                $"Serialized field {target.GetType().Name}.{propertyName} was not found."
            );
        }

        property.objectReferenceValue = value;
        serializedObject.ApplyModifiedPropertiesWithoutUndo();
    }

    static void ConfigureRect(RectTransform rectTransform, Vector2 anchoredPosition, Vector2 sizeDelta)
    {
        rectTransform.anchorMin = new Vector2(0.5f, 0.5f);
        rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
        rectTransform.pivot = new Vector2(0.5f, 0.5f);
        rectTransform.anchoredPosition = anchoredPosition;
        rectTransform.sizeDelta = sizeDelta;
    }

    static void Stretch(RectTransform rectTransform)
    {
        rectTransform.anchorMin = Vector2.zero;
        rectTransform.anchorMax = Vector2.one;
        rectTransform.pivot = new Vector2(0.5f, 0.5f);
        rectTransform.anchoredPosition = Vector2.zero;
        rectTransform.sizeDelta = Vector2.zero;
        rectTransform.offsetMin = Vector2.zero;
        rectTransform.offsetMax = Vector2.zero;
    }

    static void EnsureAssetFolder(string folderPath)
    {
        string[] parts = folderPath.Split('/');
        string current = parts[0];
        for (int i = 1; i < parts.Length; i++)
        {
            string next = current + "/" + parts[i];
            if (!AssetDatabase.IsValidFolder(next))
            {
                AssetDatabase.CreateFolder(current, parts[i]);
            }

            current = next;
        }
    }
}
