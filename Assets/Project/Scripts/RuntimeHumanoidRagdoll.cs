using System.Collections.Generic;
using UnityEngine;

public static class RuntimeHumanoidRagdoll
{
    // 各ボーンのMassWeight合計。指定された総質量を各Rigidbodyへ正規化して配分する。
    const float TOTAL_MASS_WEIGHT = 1.08f;

    static readonly RagdollBoneSettings[] _boneSettings =
    {
        new(HumanBodyBones.Hips, HumanBodyBones.LastBone, HumanBodyBones.Spine, "Hips", "", "Spine", 0.18f, 0.20f),
        new(HumanBodyBones.Spine, HumanBodyBones.Hips, HumanBodyBones.Chest, "Spine", "Hips", "Chest", 0.12f, 0.12f),
        new(HumanBodyBones.Chest, HumanBodyBones.Spine, HumanBodyBones.Head, "Chest", "Spine", "Head", 0.18f, 0.18f),
        new(HumanBodyBones.Head, HumanBodyBones.Chest, HumanBodyBones.LastBone, "Head", "Chest", "", 0.14f, 0.09f),
        new(HumanBodyBones.LeftUpperArm, HumanBodyBones.Chest, HumanBodyBones.LeftLowerArm, "Left_UpperArm", "Chest", "Left_LowerArm", 0.08f, 0.05f),
        new(HumanBodyBones.LeftLowerArm, HumanBodyBones.LeftUpperArm, HumanBodyBones.LeftHand, "Left_LowerArm", "Left_UpperArm", "Left_Hand", 0.065f, 0.035f),
        new(HumanBodyBones.RightUpperArm, HumanBodyBones.Chest, HumanBodyBones.RightLowerArm, "Right_UpperArm", "Chest", "Right_LowerArm", 0.08f, 0.05f),
        new(HumanBodyBones.RightLowerArm, HumanBodyBones.RightUpperArm, HumanBodyBones.RightHand, "Right_LowerArm", "Right_UpperArm", "Right_Hand", 0.065f, 0.035f),
        new(HumanBodyBones.LeftUpperLeg, HumanBodyBones.Hips, HumanBodyBones.LeftLowerLeg, "Left_UpperLeg", "Hips", "Left_LowerLeg", 0.095f, 0.075f),
        new(HumanBodyBones.LeftLowerLeg, HumanBodyBones.LeftUpperLeg, HumanBodyBones.LeftFoot, "Left_LowerLeg", "Left_UpperLeg", "Left_Foot", 0.08f, 0.055f),
        new(HumanBodyBones.RightUpperLeg, HumanBodyBones.Hips, HumanBodyBones.RightLowerLeg, "Right_UpperLeg", "Hips", "Right_LowerLeg", 0.095f, 0.075f),
        new(HumanBodyBones.RightLowerLeg, HumanBodyBones.RightUpperLeg, HumanBodyBones.RightFoot, "Right_LowerLeg", "Right_UpperLeg", "Right_Foot", 0.08f, 0.055f),
    };

    public readonly struct BuildResult
    {
        public BuildResult(Rigidbody[] bodies, Transform focusTarget)
        {
            Bodies = bodies;
            FocusTarget = focusTarget;
        }

        public Rigidbody[] Bodies { get; }
        public Transform FocusTarget { get; }
    }

    public static BuildResult Build(
        Transform root,
        float totalMass,
        float baseRadius,
        float colliderLengthScale,
        LayerMask colliderExcludeLayers,
        float maxAngularVelocity = 20f)
    {
        // Animatorを持たない既存Enemy向けに、従来のボーン名検索を維持する。
        return Build(null, root, totalMass, baseRadius, colliderLengthScale, colliderExcludeLayers, maxAngularVelocity);
    }

    public static BuildResult Build(
        Animator humanoidAnimator,
        Transform root,
        float totalMass,
        float baseRadius,
        float colliderLengthScale,
        LayerMask colliderExcludeLayers,
        float maxAngularVelocity = 20f)
    {
        if (root == null)
        {
            return new BuildResult(new Rigidbody[0], null);
        }

        Dictionary<string, Transform> bones = new();
        List<Rigidbody> bodies = new();
        CacheBones(root, bones);

        float massScale = Mathf.Max(1f, totalMass) / TOTAL_MASS_WEIGHT;
        float safeBaseRadius = Mathf.Max(0.01f, baseRadius);
        float safeColliderLengthScale = Mathf.Clamp(colliderLengthScale, 0.1f, 1f);

        for (int i = 0; i < _boneSettings.Length; i++)
        {
            RagdollBoneSettings settings = _boneSettings[i];
            Transform bone = ResolveBone(humanoidAnimator, root, bones, settings.Bone, settings.Name);
            if (bone == null)
            {
                continue;
            }

            Rigidbody body = bone.GetComponent<Rigidbody>();
            if (body == null)
            {
                body = bone.gameObject.AddComponent<Rigidbody>();
            }

            body.isKinematic = false;
            body.useGravity = true;
            body.detectCollisions = true;
            body.mass = settings.MassWeight * massScale;
            body.interpolation = RigidbodyInterpolation.Interpolate;
            body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            body.maxAngularVelocity = Mathf.Max(body.maxAngularVelocity, maxAngularVelocity);

            CapsuleCollider collider = bone.GetComponent<CapsuleCollider>();
            if (collider == null)
            {
                collider = bone.gameObject.AddComponent<CapsuleCollider>();
            }

            ConfigureBoneCollider(
                collider,
                bone,
                settings,
                humanoidAnimator,
                root,
                bones,
                safeBaseRadius,
                safeColliderLengthScale);
            collider.enabled = true;
            collider.isTrigger = false;
            collider.excludeLayers = colliderExcludeLayers;

            bodies.Add(body);
        }

        // 先に全ボーンへRigidbodyとColliderを作り、次のループでJointを接続する。
        for (int i = 0; i < _boneSettings.Length; i++)
        {
            RagdollBoneSettings settings = _boneSettings[i];
            if (settings.ParentBone == HumanBodyBones.LastBone && string.IsNullOrEmpty(settings.ParentName))
            {
                continue;
            }

            Transform bone = ResolveBone(humanoidAnimator, root, bones, settings.Bone, settings.Name);
            Transform parent = ResolveBone(humanoidAnimator, root, bones, settings.ParentBone, settings.ParentName);
            if (bone == null || parent == null)
            {
                continue;
            }

            Rigidbody body = bone.GetComponent<Rigidbody>();
            Rigidbody parentBody = parent.GetComponent<Rigidbody>();
            if (body == null || parentBody == null)
            {
                continue;
            }

            CharacterJoint joint = bone.GetComponent<CharacterJoint>();
            if (joint == null)
            {
                joint = bone.gameObject.AddComponent<CharacterJoint>();
            }

            joint.connectedBody = parentBody;
            joint.enableProjection = true;
            joint.enablePreprocessing = false;
            SoftJointLimit swingLimit = new SoftJointLimit { limit = 45f };
            SoftJointLimit lowTwistLimit = new SoftJointLimit { limit = -35f };
            SoftJointLimit highTwistLimit = new SoftJointLimit { limit = 35f };
            joint.swing1Limit = swingLimit;
            joint.swing2Limit = swingLimit;
            joint.lowTwistLimit = lowTwistLimit;
            joint.highTwistLimit = highTwistLimit;
        }

        Transform focusTarget =
            ResolveBone(humanoidAnimator, root, bones, HumanBodyBones.Chest, "Chest") ??
            ResolveBone(humanoidAnimator, root, bones, HumanBodyBones.Spine, "Spine") ??
            ResolveBone(humanoidAnimator, root, bones, HumanBodyBones.Hips, "Hips") ??
            root;
        return new BuildResult(bodies.ToArray(), focusTarget);
    }

    static void CacheBones(Transform root, Dictionary<string, Transform> bones)
    {
        Transform[] transforms = root.GetComponentsInChildren<Transform>(true);
        for (int i = 0; i < transforms.Length; i++)
        {
            Transform current = transforms[i];
            if (current != null && !bones.ContainsKey(current.name))
            {
                bones.Add(current.name, current);
            }
        }
    }

    static Transform GetBone(Dictionary<string, Transform> bones, string boneName)
    {
        return bones.TryGetValue(boneName, out Transform bone) ? bone : null;
    }

    static Transform ResolveBone(
        Animator humanoidAnimator,
        Transform root,
        Dictionary<string, Transform> legacyBones,
        HumanBodyBones humanBone,
        string legacyName)
    {
        // Humanoid Avatarを優先し、非Humanoidまたは旧Prefabのみ名前検索へフォールバックする。
        if (humanBone != HumanBodyBones.LastBone &&
            humanoidAnimator != null &&
            humanoidAnimator.avatar != null &&
            humanoidAnimator.avatar.isValid &&
            humanoidAnimator.avatar.isHuman)
        {
            Transform bone = humanoidAnimator.GetBoneTransform(humanBone);
            if (bone == null && humanBone == HumanBodyBones.Chest)
            {
                bone = humanoidAnimator.GetBoneTransform(HumanBodyBones.UpperChest);
            }
            if (bone != null && (bone == root || bone.IsChildOf(root)))
            {
                return bone;
            }
        }

        return GetBone(legacyBones, legacyName);
    }

    static void ConfigureBoneCollider(
        CapsuleCollider collider,
        Transform bone,
        RagdollBoneSettings settings,
        Animator humanoidAnimator,
        Transform root,
        Dictionary<string, Transform> bones,
        float baseRadius,
        float colliderLengthScale)
    {
        Transform endBone = ResolveBone(humanoidAnimator, root, bones, settings.EndBone, settings.EndBoneName);
        Vector3 localEnd = endBone != null ? bone.InverseTransformPoint(endBone.position) : Vector3.up * baseRadius * 2f;
        int direction = GetLargestAxis(localEnd);
        float localLength = Mathf.Abs(GetAxisValue(localEnd, direction));
        float radius = Mathf.Max(0.01f, settings.RadiusScale * baseRadius / GetMaxAbsScale(bone));

        collider.direction = direction;
        collider.radius = radius;
        collider.height = Mathf.Max(radius * 2f, localLength * colliderLengthScale);
        collider.center = localEnd * 0.5f;
    }

    static int GetLargestAxis(Vector3 value)
    {
        Vector3 abs = new Vector3(Mathf.Abs(value.x), Mathf.Abs(value.y), Mathf.Abs(value.z));
        if (abs.x >= abs.y && abs.x >= abs.z)
        {
            return 0;
        }

        return abs.y >= abs.z ? 1 : 2;
    }

    static float GetAxisValue(Vector3 value, int axis)
    {
        return axis switch
        {
            0 => value.x,
            1 => value.y,
            _ => value.z
        };
    }

    static float GetMaxAbsScale(Transform target)
    {
        Vector3 scale = target.lossyScale;
        return Mathf.Max(0.001f, Mathf.Abs(scale.x), Mathf.Abs(scale.y), Mathf.Abs(scale.z));
    }

    readonly struct RagdollBoneSettings
    {
        public RagdollBoneSettings(
            HumanBodyBones bone,
            HumanBodyBones parentBone,
            HumanBodyBones endBone,
            string name,
            string parentName,
            string endBoneName,
            float radiusScale,
            float massWeight)
        {
            Bone = bone;
            ParentBone = parentBone;
            EndBone = endBone;
            Name = name;
            ParentName = parentName;
            EndBoneName = endBoneName;
            RadiusScale = radiusScale;
            MassWeight = massWeight;
        }

        public HumanBodyBones Bone { get; }
        public HumanBodyBones ParentBone { get; }
        public HumanBodyBones EndBone { get; }
        public string Name { get; }
        public string ParentName { get; }
        public string EndBoneName { get; }
        public float RadiusScale { get; }
        public float MassWeight { get; }
    }
}
