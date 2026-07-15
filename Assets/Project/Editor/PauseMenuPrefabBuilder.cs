using System;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public static class PauseMenuPrefabBuilder
{
    const string TEXTURE_FOLDER = "Assets/Textures/UI/out_game";
    const string PREFAB_FOLDER = "Assets/Project/Resources/UI";
    const string PREFAB_PATH = PREFAB_FOLDER + "/pause_menu.prefab";

    static readonly string[] _textureNames =
    {
        "pause_out_frame.png",
        "pause_title.png",
        "pause_continue.png",
        "pause_continue_icon.png",
        "pause_retry.png",
        "pause_retry_icon.png",
        "pause_return.png",
        "pause_return_icon.png",
        "ui_frame.png"
    };

    sealed class ButtonVisuals
    {
        public Button Button { get; }
        public Image FrameImage { get; }
        public Image IconImage { get; }
        public Image LabelImage { get; }

        public ButtonVisuals(
            Button button,
            Image frameImage,
            Image iconImage,
            Image labelImage
        )
        {
            Button = button;
            FrameImage = frameImage;
            IconImage = iconImage;
            LabelImage = labelImage;
        }
    }

    [MenuItem("Tools/Team305/Rebuild Pause Menu")]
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
            Debug.Log($"PAUSE_MENU_BUILD PASS {PREFAB_PATH}");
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
        Debug.Log($"PAUSE_MENU_VALIDATE PASS {PREFAB_PATH}");
    }

    static GameObject CreateRoot()
    {
        GameObject root = new GameObject(
            "PauseMenu",
            typeof(RectTransform),
            typeof(Canvas),
            typeof(CanvasScaler),
            typeof(GraphicRaycaster),
            typeof(CanvasGroup),
            typeof(PauseMenuView)
        );
        root.layer = LayerMask.NameToLayer("UI");

        RectTransform rootRectTransform = root.GetComponent<RectTransform>();
        Stretch(rootRectTransform);

        Canvas canvas = root.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 1000;

        CanvasScaler canvasScaler = root.GetComponent<CanvasScaler>();
        canvasScaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        canvasScaler.referenceResolution = new Vector2(1920f, 1080f);
        canvasScaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        canvasScaler.matchWidthOrHeight = 0.5f;
        canvasScaler.referencePixelsPerUnit = 100f;

        CanvasGroup canvasGroup = root.GetComponent<CanvasGroup>();
        canvasGroup.alpha = 0f;
        canvasGroup.interactable = false;
        canvasGroup.blocksRaycasts = false;
        return root;
    }

    static void BuildContent(GameObject root)
    {
        Image overlayImage = CreateImage(root.transform, "Overlay", null, false);
        overlayImage.color = new Color(0.01f, 0.01f, 0.012f, 0.72f);
        Stretch(overlayImage.rectTransform);

        Image panelImage = CreateImage(
            root.transform,
            "Panel",
            LoadSprite("pause_out_frame.png"),
            false
        );
        ConfigureRect(
            panelImage.rectTransform,
            new Vector2(0.5f, 0.5f),
            new Vector2(0.5f, 0.5f),
            new Vector2(0.5f, 0.5f),
            Vector2.zero,
            new Vector2(960f, 960f)
        );
        panelImage.preserveAspect = true;

        Image titleImage = CreateImage(
            panelImage.transform,
            "Title",
            LoadSprite("pause_title.png"),
            false
        );
        ConfigureRect(
            titleImage.rectTransform,
            new Vector2(0.5f, 0.5f),
            new Vector2(0.5f, 0.5f),
            new Vector2(0.5f, 0.5f),
            new Vector2(0f, 300f),
            new Vector2(470f, 145f)
        );
        titleImage.preserveAspect = true;

        ButtonVisuals resumeButtonVisuals = BuildButton(
            panelImage.transform,
            "ResumeButton",
            new Vector2(0f, 105f),
            "pause_continue_icon.png",
            "pause_continue.png"
        );
        ButtonVisuals retryButtonVisuals = BuildButton(
            panelImage.transform,
            "RetryButton",
            new Vector2(0f, -75f),
            "pause_retry_icon.png",
            "pause_retry.png"
        );
        ButtonVisuals returnToTitleButtonVisuals = BuildButton(
            panelImage.transform,
            "ReturnToTitleButton",
            new Vector2(0f, -255f),
            "pause_return_icon.png",
            "pause_return.png"
        );

        ConfigureNavigation(
            resumeButtonVisuals.Button,
            retryButtonVisuals.Button,
            returnToTitleButtonVisuals.Button
        );

        PauseMenuView pauseMenuView = root.GetComponent<PauseMenuView>();
        SetObjectReference(pauseMenuView, "_canvasGroup", root.GetComponent<CanvasGroup>());
        SetObjectReference(pauseMenuView, "_resumeButton", resumeButtonVisuals.Button);
        SetObjectReference(pauseMenuView, "_retryButton", retryButtonVisuals.Button);
        SetObjectReference(
            pauseMenuView,
            "_returnToTitleButton",
            returnToTitleButtonVisuals.Button
        );
    }

    static ButtonVisuals BuildButton(
        Transform parent,
        string name,
        Vector2 anchoredPosition,
        string iconTextureName,
        string labelTextureName
    )
    {
        GameObject buttonObject = new GameObject(
            name,
            typeof(RectTransform),
            typeof(CanvasRenderer),
            typeof(Image),
            typeof(Button),
            typeof(CommonButtonStateController)
        );
        buttonObject.layer = LayerMask.NameToLayer("UI");
        buttonObject.transform.SetParent(parent, false);

        RectTransform buttonRectTransform = buttonObject.GetComponent<RectTransform>();
        ConfigureRect(
            buttonRectTransform,
            new Vector2(0.5f, 0.5f),
            new Vector2(0.5f, 0.5f),
            new Vector2(0.5f, 0.5f),
            anchoredPosition,
            new Vector2(680f, 140f)
        );

        Image frameImage = buttonObject.GetComponent<Image>();
        frameImage.sprite = LoadSprite("ui_frame.png");
        frameImage.color = Color.white;
        frameImage.preserveAspect = true;
        frameImage.raycastTarget = true;
        frameImage.maskable = false;

        Button button = buttonObject.GetComponent<Button>();
        button.targetGraphic = frameImage;
        button.transition = Selectable.Transition.None;

        Image iconImage = CreateImage(
            buttonObject.transform,
            "Icon",
            LoadSprite(iconTextureName),
            false
        );
        ConfigureRect(
            iconImage.rectTransform,
            new Vector2(0.5f, 0.5f),
            new Vector2(0.5f, 0.5f),
            new Vector2(0.5f, 0.5f),
            new Vector2(-215f, 0f),
            new Vector2(108f, 100f)
        );
        iconImage.preserveAspect = true;

        Image labelImage = CreateImage(
            buttonObject.transform,
            "Label",
            LoadSprite(labelTextureName),
            false
        );
        ConfigureRect(
            labelImage.rectTransform,
            new Vector2(0.5f, 0.5f),
            new Vector2(0.5f, 0.5f),
            new Vector2(0.5f, 0.5f),
            new Vector2(75f, 0f),
            new Vector2(360f, 95f)
        );
        labelImage.preserveAspect = true;

        ConfigureStateController(
            buttonObject.GetComponent<CommonButtonStateController>(),
            buttonRectTransform,
            new Graphic[] { frameImage, iconImage, labelImage }
        );

        return new ButtonVisuals(button, frameImage, iconImage, labelImage);
    }

    static void ConfigureNavigation(
        Button resumeButton,
        Button retryButton,
        Button returnToTitleButton
    )
    {
        Navigation resumeNavigation = resumeButton.navigation;
        resumeNavigation.mode = Navigation.Mode.Explicit;
        resumeNavigation.selectOnUp = returnToTitleButton;
        resumeNavigation.selectOnDown = retryButton;
        resumeButton.navigation = resumeNavigation;

        Navigation retryNavigation = retryButton.navigation;
        retryNavigation.mode = Navigation.Mode.Explicit;
        retryNavigation.selectOnUp = resumeButton;
        retryNavigation.selectOnDown = returnToTitleButton;
        retryButton.navigation = retryNavigation;

        Navigation returnNavigation = returnToTitleButton.navigation;
        returnNavigation.mode = Navigation.Mode.Explicit;
        returnNavigation.selectOnUp = retryButton;
        returnNavigation.selectOnDown = resumeButton;
        returnToTitleButton.navigation = returnNavigation;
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
        serializedObject.FindProperty("_selectedScaleMulti").floatValue = 1.08f;
        serializedObject.FindProperty("_pressedScaleMulti").floatValue = 0.95f;
        serializedObject.FindProperty("_scaleSpeed").floatValue = 15f;
        serializedObject.ApplyModifiedPropertiesWithoutUndo();
    }

    static Image CreateImage(Transform parent, string name, Sprite sprite, bool isRaycastTarget)
    {
        GameObject imageObject = new GameObject(
            name,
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
                throw new InvalidOperationException($"Missing pause menu texture: {assetPath}");
            }

            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = 100f;
            importer.mipmapEnabled = false;
            importer.isReadable = false;
            importer.sRGBTexture = true;
            importer.alphaIsTransparency = true;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.filterMode = FilterMode.Bilinear;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.textureCompression = TextureImporterCompression.CompressedHQ;
            importer.maxTextureSize = 2048;
            importer.SaveAndReimport();
        }
    }

    static Sprite LoadSprite(string fileName)
    {
        string assetPath = TEXTURE_FOLDER + "/" + fileName;
        Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
        if (sprite == null)
        {
            throw new InvalidOperationException($"Pause menu sprite did not import correctly: {assetPath}");
        }

        return sprite;
    }

    static void ValidatePrefab()
    {
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PREFAB_PATH);
        PauseMenuView view = prefab != null ? prefab.GetComponent<PauseMenuView>() : null;
        if (view == null || !view.IsConfigured)
        {
            throw new InvalidOperationException("Pause menu prefab is missing required view bindings.");
        }

        PauseMenuView resourcesView = Resources.Load<PauseMenuView>(PauseMenuView.RESOURCE_PATH);
        if (resourcesView != view)
        {
            throw new InvalidOperationException(
                $"Pause menu is not loadable from Resources/{PauseMenuView.RESOURCE_PATH}.prefab."
            );
        }

        Canvas canvas = prefab.GetComponent<Canvas>();
        CanvasScaler canvasScaler = prefab.GetComponent<CanvasScaler>();
        if (canvas == null ||
            canvas.renderMode != RenderMode.ScreenSpaceOverlay ||
            canvas.sortingOrder != 1000 ||
            canvasScaler == null ||
            canvasScaler.uiScaleMode != CanvasScaler.ScaleMode.ScaleWithScreenSize ||
            canvasScaler.referenceResolution != new Vector2(1920f, 1080f))
        {
            throw new InvalidOperationException("Pause menu canvas/scaler configuration is invalid.");
        }

        Button[] buttons = prefab.GetComponentsInChildren<Button>(true);
        if (buttons.Length != 3)
        {
            throw new InvalidOperationException($"Expected three pause menu buttons, found {buttons.Length}.");
        }

        ValidateButton(view.ResumeButton, view.ReturnToTitleButton, view.RetryButton);
        ValidateButton(view.RetryButton, view.ResumeButton, view.ReturnToTitleButton);
        ValidateButton(view.ReturnToTitleButton, view.RetryButton, view.ResumeButton);

        ValidateSpriteImage(prefab.transform.Find("Panel"), "Panel");
        ValidateSpriteImage(prefab.transform.Find("Panel/Title"), "Title");
        ValidateButtonImages(view.ResumeButton);
        ValidateButtonImages(view.RetryButton);
        ValidateButtonImages(view.ReturnToTitleButton);

        Transform[] transforms = prefab.GetComponentsInChildren<Transform>(true);
        for (int i = 0; i < transforms.Length; i++)
        {
            int missingScriptCount = GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(
                transforms[i].gameObject
            );
            if (missingScriptCount != 0)
            {
                throw new InvalidOperationException(
                    $"Pause menu object {transforms[i].name} has {missingScriptCount} missing script(s)."
                );
            }
        }
    }

    static void ValidateButton(
        Button button,
        Selectable expectedUpSelectable,
        Selectable expectedDownSelectable
    )
    {
        if (button == null ||
            button.transition != Selectable.Transition.None ||
            button.GetComponent<CommonButtonStateController>() == null)
        {
            throw new InvalidOperationException("A pause menu button is missing its shared state controller.");
        }

        Navigation navigation = button.navigation;
        if (navigation.mode != Navigation.Mode.Explicit ||
            navigation.selectOnUp != expectedUpSelectable ||
            navigation.selectOnDown != expectedDownSelectable)
        {
            throw new InvalidOperationException($"Pause menu navigation is invalid for {button.name}.");
        }

        if (button.onClick.GetPersistentEventCount() != 0)
        {
            throw new InvalidOperationException(
                $"Pause menu button {button.name} must be bound by PauseManager at runtime."
            );
        }

        SerializedObject serializedController = new SerializedObject(
            button.GetComponent<CommonButtonStateController>()
        );
        SerializedProperty graphicsProperty = serializedController.FindProperty("_targetGraphics");
        if (graphicsProperty == null || graphicsProperty.arraySize != 3)
        {
            throw new InvalidOperationException(
                $"Pause menu button {button.name} does not tint frame, icon, and label together."
            );
        }
    }

    static void ValidateButtonImages(Button button)
    {
        ValidateSpriteImage(button.transform, button.name + " frame");
        ValidateSpriteImage(button.transform.Find("Icon"), button.name + " icon");
        ValidateSpriteImage(button.transform.Find("Label"), button.name + " label");
    }

    static void ValidateSpriteImage(Transform transform, string label)
    {
        Image image = transform != null ? transform.GetComponent<Image>() : null;
        if (image == null || image.sprite == null)
        {
            throw new InvalidOperationException($"Pause menu {label} is missing its sprite.");
        }
    }

    static void SetObjectReference(
        UnityEngine.Object target,
        string propertyName,
        UnityEngine.Object value
    )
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

    static void ConfigureRect(
        RectTransform rectTransform,
        Vector2 anchorMin,
        Vector2 anchorMax,
        Vector2 pivot,
        Vector2 anchoredPosition,
        Vector2 sizeDelta
    )
    {
        rectTransform.anchorMin = anchorMin;
        rectTransform.anchorMax = anchorMax;
        rectTransform.pivot = pivot;
        rectTransform.anchoredPosition = anchoredPosition;
        rectTransform.sizeDelta = sizeDelta;
        rectTransform.localScale = Vector3.one;
        rectTransform.localRotation = Quaternion.identity;
    }

    static void Stretch(RectTransform rectTransform)
    {
        rectTransform.anchorMin = Vector2.zero;
        rectTransform.anchorMax = Vector2.one;
        rectTransform.pivot = new Vector2(0.5f, 0.5f);
        rectTransform.offsetMin = Vector2.zero;
        rectTransform.offsetMax = Vector2.zero;
        rectTransform.localScale = Vector3.one;
        rectTransform.localRotation = Quaternion.identity;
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
