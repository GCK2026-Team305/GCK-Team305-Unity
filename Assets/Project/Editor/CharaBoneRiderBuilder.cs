using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class CharaBoneRiderBuilder
{
    const string MODEL_PATH = "Assets/Project/Models/chara_ride.fbx";
    const string RIDER_PREFAB_PATH = "Assets/Project/Prefabs/bike_rider.prefab";
    const string GAME_SCENE_PATH = "Assets/Project/Scenes/Game.unity";
    const string AVATAR_PATH = "Assets/Project/Models/chara_ride_avatar.asset";
    const string BACKUP_DIRECTORY = "Library/CodexBackups/CharaBoneRider";
    const int EXPECTED_SKIN_BONE_COUNT = 68;

    static readonly (HumanBodyBones HumanBone, string TransformName)[] _humanBoneMappings =
    {
        (HumanBodyBones.Hips, "Hips"),
        (HumanBodyBones.Spine, "Spine"),
        (HumanBodyBones.Chest, "Chest"),
        (HumanBodyBones.UpperChest, "UpperChest"),
        (HumanBodyBones.Neck, "Neck"),
        (HumanBodyBones.Head, "Head"),
        (HumanBodyBones.LeftShoulder, "Left_Shoulder"),
        (HumanBodyBones.LeftUpperArm, "Left_UpperArm"),
        (HumanBodyBones.LeftLowerArm, "Left_LowerArm"),
        (HumanBodyBones.LeftHand, "Left_Hand"),
        (HumanBodyBones.RightShoulder, "Right_Shoulder"),
        (HumanBodyBones.RightUpperArm, "Right_UpperArm"),
        (HumanBodyBones.RightLowerArm, "Right_LowerArm"),
        (HumanBodyBones.RightHand, "Right_Hand"),
        (HumanBodyBones.LeftUpperLeg, "Left_UpperLeg"),
        (HumanBodyBones.LeftLowerLeg, "Left_LowerLeg"),
        (HumanBodyBones.LeftFoot, "Left_Foot"),
        (HumanBodyBones.LeftToes, "Left_Toes"),
        (HumanBodyBones.RightUpperLeg, "Right_UpperLeg"),
        (HumanBodyBones.RightLowerLeg, "Right_LowerLeg"),
        (HumanBodyBones.RightFoot, "Right_Foot"),
        (HumanBodyBones.RightToes, "Right_Toes"),
    };

    static readonly HumanBodyBones[] _requiredRuntimeBones =
    {
        HumanBodyBones.Hips,
        HumanBodyBones.Head,
        HumanBodyBones.LeftHand,
        HumanBodyBones.RightHand,
        HumanBodyBones.LeftFoot,
        HumanBodyBones.RightFoot,
    };

    [MenuItem("Tools/Project/Build Chara Bone Rider")]
    public static void Build()
    {
        BackupActivePrefab();

        GameObject modelAsset = AssetDatabase.LoadAssetAtPath<GameObject>(MODEL_PATH);
        if (modelAsset == null)
        {
            throw new BuildFailedException($"Character model was not found at {MODEL_PATH}.");
        }

        GameObject riderRoot = PrefabUtility.LoadPrefabContents(RIDER_PREFAB_PATH);
        if (riderRoot == null)
        {
            throw new BuildFailedException($"Rider prefab was not found at {RIDER_PREFAB_PATH}.");
        }

        Avatar transientAvatar = null;
        bool isActivePrefabSaved = false;
        try
        {
            Animator riderAnimator = riderRoot.GetComponent<Animator>();
            BikeRiderPoseController poseController = riderRoot.GetComponent<BikeRiderPoseController>();
            if (riderAnimator == null || poseController == null)
            {
                throw new BuildFailedException("bike_rider prefab must keep Animator and BikeRiderPoseController on its root.");
            }

            RuntimeAnimatorController originalController = riderAnimator.runtimeAnimatorController;
            if (originalController == null)
            {
                throw new BuildFailedException("bike_rider prefab does not have its riding AnimatorController.");
            }

            GameObject sourceInstance = PrefabUtility.InstantiatePrefab(modelAsset, riderRoot.scene) as GameObject;
            if (sourceInstance == null)
            {
                throw new BuildFailedException("Could not instantiate chara_ride in the prefab preview scene.");
            }

            PrefabUtility.UnpackPrefabInstance(
                sourceInstance,
                PrefabUnpackMode.Completely,
                InteractionMode.AutomatedAction);

            SkinnedMeshRenderer sourceRenderer = FindSingleSkinRenderer(sourceInstance);
            Mesh sourceMesh = sourceRenderer.sharedMesh;
            Matrix4x4[] originalBindPoses = sourceMesh.bindposes.ToArray();
            Transform[] originalBoneOrder = sourceRenderer.bones.ToArray();
            HashSet<Transform> skinBones = new(originalBoneOrder);

            if (originalBoneOrder.Length != EXPECTED_SKIN_BONE_COUNT)
            {
                throw new BuildFailedException(
                    $"Expected {EXPECTED_SKIN_BONE_COUNT} skin bones, found {originalBoneOrder.Length}.");
            }

            if (sourceRenderer.rootBone == null || !skinBones.Contains(sourceRenderer.rootBone))
            {
                throw new BuildFailedException("The imported skin does not expose a valid root bone.");
            }

            RemoveUnusedReferenceBranches(sourceRenderer.rootBone, skinBones);
            NormalizeSkinBoneNames(originalBoneOrder);
            ValidateSkinContract(sourceRenderer, originalBoneOrder, originalBindPoses);

            RemoveCurrentModelHierarchy(riderRoot.transform);
            MoveSourceChildrenToRiderRoot(sourceInstance.transform, riderRoot.transform);
            UnityEngine.Object.DestroyImmediate(sourceInstance);
            SetLayerRecursively(riderRoot.transform, riderRoot.layer);

            ValidateUniqueTransformNames(riderRoot.transform);
            ValidateRequiredMappedTransforms(riderRoot.transform);

            riderAnimator.avatar = null;
            HumanDescription humanDescription = CreateHumanDescription(riderRoot.transform);
            transientAvatar = AvatarBuilder.BuildHumanAvatar(riderRoot, humanDescription);
            if (transientAvatar == null || !transientAvatar.isValid || !transientAvatar.isHuman)
            {
                throw new BuildFailedException(
                    "Cleaned chara_ride hierarchy did not produce a valid Humanoid Avatar. Active prefab was not saved.");
            }

            transientAvatar.name = "chara_ride_avatar";
            riderAnimator.avatar = transientAvatar;
            riderAnimator.runtimeAnimatorController = originalController;
            riderAnimator.applyRootMotion = false;
            riderAnimator.Rebind();
            ValidateAnimatorContract(riderAnimator, riderRoot.transform);

            Avatar savedAvatar = PersistAvatar(transientAvatar);
            transientAvatar = null;
            riderAnimator.avatar = savedAvatar;
            riderAnimator.Rebind();
            ValidateAnimatorContract(riderAnimator, riderRoot.transform);

            if (riderAnimator.runtimeAnimatorController != originalController)
            {
                throw new BuildFailedException("Rider AnimatorController changed during character integration.");
            }

            bool isSaveSuccessful;
            PrefabUtility.SaveAsPrefabAsset(riderRoot, RIDER_PREFAB_PATH, out isSaveSuccessful);
            if (!isSaveSuccessful)
            {
                throw new BuildFailedException($"Failed to save {RIDER_PREFAB_PATH}.");
            }
            isActivePrefabSaved = true;

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            ValidateSavedPrefab();
            Debug.Log(
                $"CHARA_RIDER_BUILD_RESULT PASS bones={sourceRenderer.bones.Length} " +
                $"bindPoses={sourceMesh.bindposes.Length} materials={sourceRenderer.sharedMaterials.Length} avatar={AVATAR_PATH}");
        }
        catch
        {
            if (isActivePrefabSaved)
            {
                PrefabUtility.UnloadPrefabContents(riderRoot);
                riderRoot = null;
                RestoreActivePrefab();
            }

            throw;
        }
        finally
        {
            if (transientAvatar != null)
            {
                UnityEngine.Object.DestroyImmediate(transientAvatar);
            }

            if (riderRoot != null)
            {
                PrefabUtility.UnloadPrefabContents(riderRoot);
            }
        }
    }

    [MenuItem("Tools/Project/Validate Chara Bone Rider Scene")]
    public static void ValidateGameScene()
    {
        EditorSceneManager.OpenScene(GAME_SCENE_PATH, OpenSceneMode.Single);

        BikeRiderPoseController[] poseControllers = UnityEngine.Object.FindObjectsByType<BikeRiderPoseController>(
            FindObjectsInactive.Include,
            FindObjectsSortMode.None);
        if (poseControllers.Length != 1)
        {
            throw new BuildFailedException($"Expected one scene rider pose controller, found {poseControllers.Length}.");
        }

        BikeRiderPoseController poseController = poseControllers[0];
        Animator animator = poseController.GetComponent<Animator>();
        ValidateAnimatorContract(animator, poseController.transform);

        SkinnedMeshRenderer renderer = FindSingleSkinRenderer(poseController.gameObject);
        if (renderer.bones.Length != EXPECTED_SKIN_BONE_COUNT || renderer.sharedMesh.bindposes.Length != EXPECTED_SKIN_BONE_COUNT)
        {
            throw new BuildFailedException("Instantiated rider does not preserve the 68-bone skin contract.");
        }

        if (poseController.GetComponentsInChildren<Transform>(true)
            .Any(transform => transform.name.StartsWith("Armature:", StringComparison.Ordinal)))
        {
            throw new BuildFailedException("Instantiated rider still contains an unused Armature:* reference branch.");
        }

        SerializedObject poseObject = new(poseController);
        string[] requiredPoseReferences =
        {
            "_bikeController",
            "_bikeRigidbody",
            "_seat",
            "_leftHandGrip",
            "_rightHandGrip",
            "_leftFootPeg",
            "_rightFootPeg",
            "_leftElbowHint",
            "_rightElbowHint",
            "_leftKneeHint",
            "_rightKneeHint",
            "_lookTarget"
        };
        List<string> missingReferences = requiredPoseReferences
            .Where(propertyName => poseObject.FindProperty(propertyName)?.objectReferenceValue == null)
            .ToList();
        if (missingReferences.Count > 0)
        {
            throw new BuildFailedException($"Rider scene overrides are missing: {string.Join(", ", missingReferences)}.");
        }

        PlayerDeathPresentationController[] deathControllers =
            UnityEngine.Object.FindObjectsByType<PlayerDeathPresentationController>(
                FindObjectsInactive.Include,
                FindObjectsSortMode.None);
        if (deathControllers.Length != 1)
        {
            throw new BuildFailedException($"Expected one player death controller, found {deathControllers.Length}.");
        }

        SerializedObject deathObject = new(deathControllers[0]);
        Transform configuredRiderRoot = deathObject.FindProperty("_riderRoot")?.objectReferenceValue as Transform;
        Animator configuredRiderAnimator = deathObject.FindProperty("_riderAnimator")?.objectReferenceValue as Animator;
        if (configuredRiderRoot != poseController.transform || configuredRiderAnimator != animator)
        {
            throw new BuildFailedException("Player death presentation no longer references the active rider root and Animator.");
        }

        Debug.Log(
            $"CHARA_RIDER_SCENE_RESULT PASS bones={renderer.bones.Length} " +
            $"avatarValid={animator.avatar.isValid} avatarHuman={animator.avatar.isHuman} anchors={requiredPoseReferences.Length}");
    }

    static SkinnedMeshRenderer FindSingleSkinRenderer(GameObject root)
    {
        SkinnedMeshRenderer[] renderers = root.GetComponentsInChildren<SkinnedMeshRenderer>(true)
            .Where(renderer => renderer.sharedMesh != null && renderer.sharedMesh.vertexCount > 0)
            .ToArray();
        if (renderers.Length != 1)
        {
            throw new BuildFailedException($"Expected one skinned renderer, found {renderers.Length}.");
        }

        return renderers[0];
    }

    static void RemoveUnusedReferenceBranches(Transform skinRoot, HashSet<Transform> skinBones)
    {
        Transform[] directChildren = Enumerable.Range(0, skinRoot.childCount)
            .Select(index => skinRoot.GetChild(index))
            .ToArray();

        foreach (Transform child in directChildren)
        {
            Transform[] subtree = child.GetComponentsInChildren<Transform>(true);
            bool hasSkinBone = subtree.Any(skinBones.Contains);
            if (!hasSkinBone && child.name.StartsWith("Armature:", StringComparison.Ordinal))
            {
                UnityEngine.Object.DestroyImmediate(child.gameObject);
            }
        }

        bool hasUnusedArmature = skinRoot.GetComponentsInChildren<Transform>(true)
            .Any(transform => transform.name.StartsWith("Armature:", StringComparison.Ordinal) && !skinBones.Contains(transform));
        if (hasUnusedArmature)
        {
            throw new BuildFailedException("Unused Armature:* reference hierarchy could not be removed safely.");
        }
    }

    static void NormalizeSkinBoneNames(Transform[] bones)
    {
        foreach (Transform bone in bones)
        {
            string normalized = bone.name.Replace("Rigft", "Right");
            string normalizedParent = bone.parent != null
                ? bone.parent.name.Replace("Rigft", "Right")
                : string.Empty;

            if (normalized.EndsWith("_ThumbDistal", StringComparison.Ordinal) &&
                normalizedParent.EndsWith("_IndexIntermediate", StringComparison.Ordinal))
            {
                normalized = normalized.Replace("_ThumbDistal", "_IndexDistal");
            }

            if (normalized.EndsWith("_MiddleDista", StringComparison.Ordinal))
            {
                normalized += "l";
            }

            bone.name = normalized;
        }
    }

    static void ValidateSkinContract(
        SkinnedMeshRenderer renderer,
        Transform[] originalBoneOrder,
        Matrix4x4[] originalBindPoses)
    {
        if (renderer.bones.Length != EXPECTED_SKIN_BONE_COUNT ||
            renderer.sharedMesh.bindposes.Length != EXPECTED_SKIN_BONE_COUNT)
        {
            throw new BuildFailedException("Skin bone or bind pose count changed during cleanup.");
        }

        for (int i = 0; i < originalBoneOrder.Length; i++)
        {
            if (renderer.bones[i] != originalBoneOrder[i] || renderer.sharedMesh.bindposes[i] != originalBindPoses[i])
            {
                throw new BuildFailedException($"Skin bone order or bind pose changed at index {i}.");
            }
        }

        string[] duplicateNames = renderer.bones
            .GroupBy(bone => bone.name)
            .Where(group => group.Count() > 1)
            .Select(group => group.Key)
            .ToArray();
        if (duplicateNames.Length > 0)
        {
            throw new BuildFailedException($"Cleaned skin contains duplicate bone names: {string.Join(", ", duplicateNames)}.");
        }
    }

    static void RemoveCurrentModelHierarchy(Transform riderRoot)
    {
        string[] replaceableNames = { "Geometry", "Skeleton", "basebody1", "Hips" };
        Transform[] children = Enumerable.Range(0, riderRoot.childCount)
            .Select(index => riderRoot.GetChild(index))
            .Where(child => replaceableNames.Contains(child.name))
            .ToArray();

        foreach (Transform child in children)
        {
            UnityEngine.Object.DestroyImmediate(child.gameObject);
        }
    }

    static void MoveSourceChildrenToRiderRoot(Transform sourceRoot, Transform riderRoot)
    {
        Transform[] children = Enumerable.Range(0, sourceRoot.childCount)
            .Select(index => sourceRoot.GetChild(index))
            .ToArray();
        foreach (Transform child in children)
        {
            child.SetParent(riderRoot, false);
        }
    }

    static void ValidateUniqueTransformNames(Transform root)
    {
        string[] duplicateNames = root.GetComponentsInChildren<Transform>(true)
            .GroupBy(transform => transform.name)
            .Where(group => group.Count() > 1)
            .Select(group => group.Key)
            .ToArray();
        if (duplicateNames.Length > 0)
        {
            throw new BuildFailedException($"Runtime rider hierarchy contains duplicate names: {string.Join(", ", duplicateNames)}.");
        }
    }

    static void ValidateRequiredMappedTransforms(Transform root)
    {
        Dictionary<string, Transform> transforms = root.GetComponentsInChildren<Transform>(true)
            .ToDictionary(transform => transform.name, transform => transform);
        string[] missing = _humanBoneMappings
            .Where(mapping => !transforms.ContainsKey(mapping.TransformName))
            .Select(mapping => mapping.TransformName)
            .ToArray();
        if (missing.Length > 0)
        {
            throw new BuildFailedException($"Required Humanoid transforms are missing: {string.Join(", ", missing)}.");
        }
    }

    static HumanDescription CreateHumanDescription(Transform root)
    {
        HumanBone[] humanBones = _humanBoneMappings
            .Select(mapping => new HumanBone
            {
                boneName = mapping.TransformName,
                humanName = HumanTrait.BoneName[(int)mapping.HumanBone],
                limit = new HumanLimit { useDefaultValues = true }
            })
            .ToArray();

        SkeletonBone[] skeletonBones = root.GetComponentsInChildren<Transform>(true)
            .Select(transform => new SkeletonBone
            {
                name = transform.name,
                position = transform.localPosition,
                rotation = transform.localRotation,
                scale = transform.localScale
            })
            .ToArray();

        return new HumanDescription
        {
            human = humanBones,
            skeleton = skeletonBones,
            upperArmTwist = 0.5f,
            lowerArmTwist = 0.5f,
            upperLegTwist = 0.5f,
            lowerLegTwist = 0.5f,
            armStretch = 0.05f,
            legStretch = 0.05f,
            feetSpacing = 0f,
            hasTranslationDoF = false
        };
    }

    static void ValidateAnimatorContract(Animator animator, Transform riderRoot)
    {
        if (animator == null || animator.avatar == null || !animator.avatar.isValid || !animator.avatar.isHuman)
        {
            throw new BuildFailedException("Rider Animator does not have a valid Humanoid Avatar.");
        }

        List<string> missing = new();
        foreach (HumanBodyBones humanBone in _requiredRuntimeBones)
        {
            Transform bone = animator.GetBoneTransform(humanBone);
            if (bone == null || (bone != riderRoot && !bone.IsChildOf(riderRoot)))
            {
                missing.Add(humanBone.ToString());
            }
        }

        if (missing.Count > 0)
        {
            throw new BuildFailedException($"Rider Avatar is missing runtime bones: {string.Join(", ", missing)}.");
        }
    }

    static Avatar PersistAvatar(Avatar transientAvatar)
    {
        Avatar existingAvatar = AssetDatabase.LoadAssetAtPath<Avatar>(AVATAR_PATH);
        if (existingAvatar == null)
        {
            AssetDatabase.CreateAsset(transientAvatar, AVATAR_PATH);
            AssetDatabase.SaveAssets();
            return transientAvatar;
        }

        EditorUtility.CopySerialized(transientAvatar, existingAvatar);
        EditorUtility.SetDirty(existingAvatar);
        UnityEngine.Object.DestroyImmediate(transientAvatar);
        AssetDatabase.SaveAssets();
        return existingAvatar;
    }

    static void ValidateSavedPrefab()
    {
        GameObject savedPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(RIDER_PREFAB_PATH);
        if (savedPrefab == null)
        {
            throw new BuildFailedException("Saved bike_rider prefab could not be loaded.");
        }

        Animator animator = savedPrefab.GetComponent<Animator>();
        SkinnedMeshRenderer renderer = FindSingleSkinRenderer(savedPrefab);
        if (animator == null || animator.avatar == null || AssetDatabase.GetAssetPath(animator.avatar) != AVATAR_PATH)
        {
            throw new BuildFailedException("Saved bike_rider prefab does not reference the generated Avatar.");
        }

        if (renderer.bones.Length != EXPECTED_SKIN_BONE_COUNT || AssetDatabase.GetAssetPath(renderer.sharedMesh) != MODEL_PATH)
        {
            throw new BuildFailedException("Saved bike_rider prefab does not retain the source skin contract.");
        }
    }

    static void SetLayerRecursively(Transform root, int layer)
    {
        foreach (Transform transform in root.GetComponentsInChildren<Transform>(true))
        {
            transform.gameObject.layer = layer;
        }
    }

    static void BackupActivePrefab()
    {
        Directory.CreateDirectory(BACKUP_DIRECTORY);
        string backupPath = Path.Combine(BACKUP_DIRECTORY, "bike_rider.prefab.before_chara");
        if (!File.Exists(backupPath))
        {
            File.Copy(RIDER_PREFAB_PATH, backupPath);
        }

        string metaPath = RIDER_PREFAB_PATH + ".meta";
        string metaBackupPath = Path.Combine(BACKUP_DIRECTORY, "bike_rider.prefab.meta.before_chara");
        if (File.Exists(metaPath) && !File.Exists(metaBackupPath))
        {
            File.Copy(metaPath, metaBackupPath);
        }
    }

    static void RestoreActivePrefab()
    {
        string backupPath = Path.Combine(BACKUP_DIRECTORY, "bike_rider.prefab.before_chara");
        if (!File.Exists(backupPath))
        {
            throw new BuildFailedException("Rider integration failed after saving and no prefab backup is available.");
        }

        File.Copy(backupPath, RIDER_PREFAB_PATH, true);
        AssetDatabase.ImportAsset(RIDER_PREFAB_PATH, ImportAssetOptions.ForceSynchronousImport);
        Debug.LogError("Chara rider integration failed after saving; the previous active bike_rider prefab was restored.");
    }
}
