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
    const float BUTTON_LABEL_MAX_WIDTH = 280f;
    const float BUTTON_LABEL_HEIGHT = 66f;
    const float BUTTON_LABEL_LEFT = -140f;

    static readonly string[] _textureNames =
    {
        "pause_out_frame.png",
        "pause_title.png",
        "pause_button.png",
        "pause_resume.png",
        "pause_retry.png",
        "pause_option.png",
        "pause_quit.png"
    };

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
            new Vector2(0f, 330f),
            new Vector2(470f, 125f)
        );
        titleImage.preserveAspect = true;

        Button resumeButton = BuildButton(
            panelImage.transform,
            "ResumeButton",
            new Vector2(0f, 185f),
            "pause_resume.png",
            true
        );
        Button retryButton = BuildButton(
            panelImage.transform,
            "RetryButton",
            new Vector2(0f, 30f),
            "pause_retry.png",
            true
        );
        Button optionButton = BuildButton(
            panelImage.transform,
            "OptionButton",
            new Vector2(0f, -125f),
            "pause_option.png",
            false
        );
        Button returnToTitleButton = BuildButton(
            panelImage.transform,
            "ReturnToTitleButton",
            new Vector2(0f, -280f),
            "pause_quit.png",
            true
        );

        ConfigureNavigation(
            resumeButton,
            retryButton,
            optionButton,
            returnToTitleButton
        );

        PauseMenuView pauseMenuView = root.GetComponent<PauseMenuView>();
        SetObjectReference(pauseMenuView, "_canvasGroup", root.GetComponent<CanvasGroup>());
        SetObjectReference(pauseMenuView, "_resumeButton", resumeButton);
        SetObjectReference(pauseMenuView, "_retryButton", retryButton);
        SetObjectReference(pauseMenuView, "_optionButton", optionButton);
        SetObjectReference(
            pauseMenuView,
            "_returnToTitleButton",
            returnToTitleButton
        );
    }

    static Button BuildButton(
        Transform parent,
        string name,
        Vector2 anchoredPosition,
        string labelTextureName,
        bool isInteractable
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
            new Vector2(420f, 160f)
        );

        Image frameImage = buttonObject.GetComponent<Image>();
        frameImage.sprite = LoadSprite("pause_button.png");
        frameImage.color = Color.white;
        frameImage.preserveAspect = true;
        frameImage.raycastTarget = true;
        frameImage.maskable = false;

        Button button = buttonObject.GetComponent<Button>();
        button.targetGraphic = frameImage;
        button.transition = Selectable.Transition.None;
        button.interactable = isInteractable;

        Sprite labelSprite = LoadSprite(labelTextureName);
        Image labelImage = CreateImage(
            buttonObject.transform,
            "Label",
            labelSprite,
            false
        );
        float labelWidth = Mathf.Min(
            BUTTON_LABEL_MAX_WIDTH,
            BUTTON_LABEL_HEIGHT * labelSprite.rect.width / labelSprite.rect.height
        );
        ConfigureRect(
            labelImage.rectTransform,
            new Vector2(0.5f, 0.5f),
            new Vector2(0.5f, 0.5f),
            new Vector2(0.5f, 0.5f),
            new Vector2(BUTTON_LABEL_LEFT + labelWidth * 0.5f, 0f),
            new Vector2(labelWidth, BUTTON_LABEL_HEIGHT)
        );
        labelImage.preserveAspect = true;

        ConfigureStateController(
            buttonObject.GetComponent<CommonButtonStateController>(),
            buttonRectTransform,
            new Graphic[] { frameImage, labelImage }
        );

        return button;
    }

    static void ConfigureNavigation(
        Button resumeButton,
        Button retryButton,
        Button optionButton,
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

        Navigation optionNavigation = optionButton.navigation;
        optionNavigation.mode = Navigation.Mode.None;
        optionButton.navigation = optionNavigation;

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
        serializedObject.FindProperty("_selectedScaleMulti").floatValue = 1.04f;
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
        if (buttons.Length != 4)
        {
            throw new InvalidOperationException($"Expected four pause menu buttons, found {buttons.Length}.");
        }

        ValidateInteractiveButton(
            view.ResumeButton,
            view.ReturnToTitleButton,
            view.RetryButton,
            "pause_resume.png"
        );
        ValidateInteractiveButton(
            view.RetryButton,
            view.ResumeButton,
            view.ReturnToTitleButton,
            "pause_retry.png"
        );
        ValidateDisabledOptionButton(view.OptionButton);
        ValidateInteractiveButton(
            view.ReturnToTitleButton,
            view.RetryButton,
            view.ResumeButton,
            "pause_quit.png"
        );

        ValidateSpriteImage(prefab.transform.Find("Panel"), "Panel", "pause_out_frame.png");
        ValidateSpriteImage(prefab.transform.Find("Panel/Title"), "Title", "pause_title.png");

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

    static void ValidateInteractiveButton(
        Button button,
        Selectable expectedUpSelectable,
        Selectable expectedDownSelectable,
        string expectedLabelTextureName
    )
    {
        if (button == null ||
            !button.interactable ||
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

        ValidateButtonVisuals(button, expectedLabelTextureName);
    }

    static void ValidateDisabledOptionButton(Button optionButton)
    {
        if (optionButton == null ||
            optionButton.interactable ||
            optionButton.transition != Selectable.Transition.None ||
            optionButton.GetComponent<CommonButtonStateController>() == null)
        {
            throw new InvalidOperationException(
                "The pause menu Option button must use the shared controller and remain disabled."
            );
        }

        if (optionButton.navigation.mode != Navigation.Mode.None)
        {
            throw new InvalidOperationException(
                "The disabled pause menu Option button must not receive navigation focus."
            );
        }

        if (optionButton.onClick.GetPersistentEventCount() != 0)
        {
            throw new InvalidOperationException(
                "The disabled pause menu Option button must not have a click listener."
            );
        }

        ValidateButtonVisuals(optionButton, "pause_option.png");
    }

    static void ValidateButtonVisuals(Button button, string expectedLabelTextureName)
    {
        ValidateSpriteImage(button.transform, button.name + " frame", "pause_button.png");
        Transform labelTransform = button.transform.Find("Label");
        ValidateSpriteImage(
            labelTransform,
            button.name + " label",
            expectedLabelTextureName
        );

        RectTransform labelRectTransform = labelTransform.GetComponent<RectTransform>();
        float labelLeft = labelRectTransform.anchoredPosition.x -
            labelRectTransform.sizeDelta.x * labelRectTransform.pivot.x;
        if (Mathf.Abs(labelLeft - BUTTON_LABEL_LEFT) > 0.01f ||
            labelRectTransform.sizeDelta.x > BUTTON_LABEL_MAX_WIDTH + 0.01f ||
            Mathf.Abs(labelRectTransform.sizeDelta.y - BUTTON_LABEL_HEIGHT) > 0.01f)
        {
            throw new InvalidOperationException(
                $"Pause menu button {button.name} does not use the aligned compact label layout."
            );
        }

        SerializedObject serializedController = new SerializedObject(
            button.GetComponent<CommonButtonStateController>()
        );
        SerializedProperty graphicsProperty = serializedController.FindProperty("_targetGraphics");
        if (graphicsProperty == null || graphicsProperty.arraySize != 2)
        {
            throw new InvalidOperationException(
                $"Pause menu button {button.name} does not tint frame and label together."
            );
        }
    }

    static void ValidateSpriteImage(
        Transform transform,
        string label,
        string expectedTextureName
    )
    {
        Image image = transform != null ? transform.GetComponent<Image>() : null;
        Sprite expectedSprite = LoadSprite(expectedTextureName);
        if (image == null || image.sprite != expectedSprite)
        {
            throw new InvalidOperationException(
                $"Pause menu {label} does not use {expectedTextureName}."
            );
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
