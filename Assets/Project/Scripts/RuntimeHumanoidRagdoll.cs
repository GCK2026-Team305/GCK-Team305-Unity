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
        // Animatorを持たない既存Enemy専用の、明示的なボーン名契約。
        if (root == null)
        {
            return new BuildResult(new Rigidbody[0], null);
        }

        Dictionary<string, Transform> bones = new();
        CacheBones(root, bones);
        ResolvedRagdollBone[] resolvedBones = new ResolvedRagdollBone[_boneSettings.Length];
        for (int i = 0; i < _boneSettings.Length; i++)
        {
            RagdollBoneSettings settings = _boneSettings[i];
            resolvedBones[i] = new ResolvedRagdollBone(
                settings,
                GetBone(bones, settings.Name),
                GetBone(bones, settings.ParentName),
                GetBone(bones, settings.EndBoneName));
        }

        return BuildResolved(
            root,
            resolvedBones,
            totalMass,
            baseRadius,
            colliderLengthScale,
            colliderExcludeLayers,
            maxAngularVelocity);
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
            Debug.LogError("Rider ragdoll creation was cancelled: rider root is null.");
            return new BuildResult(new Rigidbody[0], null);
        }

        if (humanoidAnimator == null ||
            humanoidAnimator.avatar == null ||
            !humanoidAnimator.avatar.isValid ||
            !humanoidAnimator.avatar.isHuman)
        {
            Debug.LogError(
                "Rider ragdoll creation was cancelled: Animator must have a valid Humanoid Avatar.",
                root);
            return new BuildResult(new Rigidbody[0], null);
        }

        ResolvedRagdollBone[] resolvedBones = new ResolvedRagdollBone[_boneSettings.Length];
        List<string> missingBones = new();
        for (int i = 0; i < _boneSettings.Length; i++)
        {
            RagdollBoneSettings settings = _boneSettings[i];
            Transform bone = GetHumanoidBone(humanoidAnimator, root, settings.Bone);
            Transform parent = GetHumanoidBone(humanoidAnimator, root, settings.ParentBone);
            Transform end = GetHumanoidBone(humanoidAnimator, root, settings.EndBone);

            AddMissingHumanoidBone(missingBones, settings.Bone, bone);
            AddMissingHumanoidBone(missingBones, settings.ParentBone, parent);
            AddMissingHumanoidBone(missingBones, settings.EndBone, end);
            resolvedBones[i] = new ResolvedRagdollBone(settings, bone, parent, end);
        }

        if (missingBones.Count > 0)
        {
            Debug.LogError(
                $"Rider ragdoll creation was cancelled: Humanoid Avatar is missing required bones: " +
                $"{string.Join(", ", missingBones)}.",
                root);
            return new BuildResult(new Rigidbody[0], null);
        }

        return BuildResolved(
            root,
            resolvedBones,
            totalMass,
            baseRadius,
            colliderLengthScale,
            colliderExcludeLayers,
            maxAngularVelocity);
    }

    static BuildResult BuildResolved(
        Transform root,
        ResolvedRagdollBone[] resolvedBones,
        float totalMass,
        float baseRadius,
        float colliderLengthScale,
        LayerMask colliderExcludeLayers,
        float maxAngularVelocity)
    {
        List<Rigidbody> bodies = new();

        float massScale = Mathf.Max(1f, totalMass) / TOTAL_MASS_WEIGHT;
        float safeBaseRadius = Mathf.Max(0.01f, baseRadius);
        float safeColliderLengthScale = Mathf.Clamp(colliderLengthScale, 0.1f, 1f);

        for (int i = 0; i < resolvedBones.Length; i++)
        {
            ResolvedRagdollBone resolved = resolvedBones[i];
            RagdollBoneSettings settings = resolved.Settings;
            Transform bone = resolved.Bone;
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
                resolved.End,
                safeBaseRadius,
                safeColliderLengthScale);
            collider.enabled = true;
            collider.isTrigger = false;
            collider.excludeLayers = colliderExcludeLayers;

            bodies.Add(body);
        }

        // 先に全ボーンへRigidbodyとColliderを作り、次のループでJointを接続する。
        for (int i = 0; i < resolvedBones.Length; i++)
        {
            ResolvedRagdollBone resolved = resolvedBones[i];
            RagdollBoneSettings settings = resolved.Settings;
            if (settings.ParentBone == HumanBodyBones.LastBone && string.IsNullOrEmpty(settings.ParentName))
            {
                continue;
            }

            Transform bone = resolved.Bone;
            Transform parent = resolved.Parent;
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

        Transform focusTarget = GetResolvedBone(resolvedBones, HumanBodyBones.Chest) ??
            GetResolvedBone(resolvedBones, HumanBodyBones.Spine) ??
            GetResolvedBone(resolvedBones, HumanBodyBones.Hips) ?? root;
        return new BuildResult(bodies.ToArray(), focusTarget);
    }

    static Transform GetHumanoidBone(Animator animator, Transform root, HumanBodyBones humanBone)
    {
        if (humanBone == HumanBodyBones.LastBone)
        {
            return null;
        }

        Transform bone = animator.GetBoneTransform(humanBone);
        return bone != null && (bone == root || bone.IsChildOf(root)) ? bone : null;
    }

    static void AddMissingHumanoidBone(List<string> missingBones, HumanBodyBones humanBone, Transform bone)
    {
        if (humanBone != HumanBodyBones.LastBone && bone == null && !missingBones.Contains(humanBone.ToString()))
        {
            missingBones.Add(humanBone.ToString());
        }
    }

    static Transform GetResolvedBone(ResolvedRagdollBone[] resolvedBones, HumanBodyBones humanBone)
    {
        for (int i = 0; i < resolvedBones.Length; i++)
        {
            if (resolvedBones[i].Settings.Bone == humanBone)
            {
                return resolvedBones[i].Bone;
            }
        }

        return null;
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

    static void ConfigureBoneCollider(
        CapsuleCollider collider,
        Transform bone,
        RagdollBoneSettings settings,
        Transform endBone,
        float baseRadius,
        float colliderLengthScale)
    {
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

    public static BuildResult BuildFixed(
    Transform root,
    float totalMass,
    float baseRadius,
    float colliderLengthScale,
    LayerMask colliderExcludeLayers,
    float maxAngularVelocity = 20f)
    {
        // 元からある生成処理はそのまま使う
        BuildResult result = Build(
            root,
            totalMass,
            baseRadius,
            colliderLengthScale,
            colliderExcludeLayers,
            maxAngularVelocity);

        if (result.Bodies == null || result.Bodies.Length == 0)
        {
            return result;
        }

        FixBoneLengths(root);
        return result;
    }


    // 生成済みラグドールの CharacterJoint を、位置固定 Joint に置き換える
    static void FixBoneLengths(Transform root)
    {
        Dictionary<string, Transform> bones = new();
        CacheBones(root, bones);

        for (int i = 0; i < _boneSettings.Length; i++)
        {
            RagdollBoneSettings settings = _boneSettings[i];

            // Hips は親がないので接続不要
            if (settings.ParentBone == HumanBodyBones.LastBone &&
                string.IsNullOrEmpty(settings.ParentName))
            {
                continue;
            }

            Transform bone = GetBone(bones, settings.Name);
            Transform parent = GetBone(bones, settings.ParentName);

            if (bone == null || parent == null)
            {
                continue;
            }

            Rigidbody parentBody = parent.GetComponent<Rigidbody>();
            if (parentBody == null)
            {
                continue;
            }

            // 元の Build が作った CharacterJoint を削除
            CharacterJoint characterJoint = bone.GetComponent<CharacterJoint>();
            if (characterJoint != null)
            {
                Object.Destroy(characterJoint);
            }

            ConfigurableJoint joint = bone.GetComponent<ConfigurableJoint>();
            if (joint == null)
            {
                joint = bone.gameObject.AddComponent<ConfigurableJoint>();
            }

            joint.connectedBody = parentBody;

            // 関節位置を親子で一致させる
            joint.autoConfigureConnectedAnchor = false;
            joint.anchor = Vector3.zero;
            joint.connectedAnchor = parent.InverseTransformPoint(bone.position);

            // 距離は完全固定：腕・脚が伸びない
            joint.xMotion = ConfigurableJointMotion.Locked;
            joint.yMotion = ConfigurableJointMotion.Locked;
            joint.zMotion = ConfigurableJointMotion.Locked;

            // 回転は許可
            joint.angularXMotion = ConfigurableJointMotion.Free;
            joint.angularYMotion = ConfigurableJointMotion.Free;
            joint.angularZMotion = ConfigurableJointMotion.Free;

            joint.projectionMode = JointProjectionMode.PositionAndRotation;
            joint.projectionDistance = 0.001f;
            joint.projectionAngle = 1f;
            joint.enableCollision = false;
            joint.enablePreprocessing = false;
        }
    }
    static float GetMaxAbsScale(Transform target)
    {
        Vector3 scale = target.lossyScale;
        return Mathf.Max(0.001f, Mathf.Abs(scale.x), Mathf.Abs(scale.y), Mathf.Abs(scale.z));
    }

    readonly struct ResolvedRagdollBone
    {
        public ResolvedRagdollBone(
            RagdollBoneSettings settings,
            Transform bone,
            Transform parent,
            Transform end)
        {
            Settings = settings;
            Bone = bone;
            Parent = parent;
            End = end;
        }

        public RagdollBoneSettings Settings { get; }
        public Transform Bone { get; }
        public Transform Parent { get; }
        public Transform End { get; }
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
