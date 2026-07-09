using System.Collections.Generic;
using UnityEngine;

public static class RuntimeHumanoidRagdoll
{
    const float TotalMassWeight = 1.08f;

    static readonly RagdollBoneConfig[] BoneConfigs =
    {
        new("Hips", "", "Spine", 0.18f, 0.20f),
        new("Spine", "Hips", "Chest", 0.12f, 0.12f),
        new("Chest", "Spine", "Head", 0.18f, 0.18f),
        new("Head", "Chest", "", 0.14f, 0.09f),
        new("Left_UpperArm", "Chest", "Left_LowerArm", 0.08f, 0.05f),
        new("Left_LowerArm", "Left_UpperArm", "Left_Hand", 0.065f, 0.035f),
        new("Right_UpperArm", "Chest", "Right_LowerArm", 0.08f, 0.05f),
        new("Right_LowerArm", "Right_UpperArm", "Right_Hand", 0.065f, 0.035f),
        new("Left_UpperLeg", "Hips", "Left_LowerLeg", 0.095f, 0.075f),
        new("Left_LowerLeg", "Left_UpperLeg", "Left_Foot", 0.08f, 0.055f),
        new("Right_UpperLeg", "Hips", "Right_LowerLeg", 0.095f, 0.075f),
        new("Right_LowerLeg", "Right_UpperLeg", "Right_Foot", 0.08f, 0.055f),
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
        if (root == null)
        {
            return new BuildResult(new Rigidbody[0], null);
        }

        Dictionary<string, Transform> bones = new();
        List<Rigidbody> bodies = new();
        CacheBones(root, bones);

        float massScale = Mathf.Max(1f, totalMass) / TotalMassWeight;
        float safeBaseRadius = Mathf.Max(0.01f, baseRadius);
        float safeColliderLengthScale = Mathf.Clamp(colliderLengthScale, 0.1f, 1f);

        for (int i = 0; i < BoneConfigs.Length; i++)
        {
            RagdollBoneConfig config = BoneConfigs[i];
            if (!bones.TryGetValue(config.Name, out Transform bone) || bone == null)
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
            body.mass = config.MassWeight * massScale;
            body.interpolation = RigidbodyInterpolation.Interpolate;
            body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            body.maxAngularVelocity = Mathf.Max(body.maxAngularVelocity, maxAngularVelocity);

            CapsuleCollider collider = bone.GetComponent<CapsuleCollider>();
            if (collider == null)
            {
                collider = bone.gameObject.AddComponent<CapsuleCollider>();
            }

            ConfigureBoneCollider(collider, bone, config, bones, safeBaseRadius, safeColliderLengthScale);
            collider.enabled = true;
            collider.isTrigger = false;
            collider.excludeLayers = colliderExcludeLayers;

            bodies.Add(body);
        }

        for (int i = 0; i < BoneConfigs.Length; i++)
        {
            RagdollBoneConfig config = BoneConfigs[i];
            if (string.IsNullOrEmpty(config.ParentName) ||
                !bones.TryGetValue(config.Name, out Transform bone) ||
                !bones.TryGetValue(config.ParentName, out Transform parent))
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

        Transform focusTarget = GetBone(bones, "Chest") ?? GetBone(bones, "Spine") ?? GetBone(bones, "Hips") ?? root;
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

    static void ConfigureBoneCollider(
        CapsuleCollider collider,
        Transform bone,
        RagdollBoneConfig config,
        Dictionary<string, Transform> bones,
        float baseRadius,
        float colliderLengthScale)
    {
        Transform endBone = GetBone(bones, config.EndBoneName);
        Vector3 localEnd = endBone != null ? bone.InverseTransformPoint(endBone.position) : Vector3.up * baseRadius * 2f;
        int direction = GetLargestAxis(localEnd);
        float localLength = Mathf.Abs(GetAxisValue(localEnd, direction));
        float radius = Mathf.Max(0.01f, config.RadiusScale * baseRadius / GetMaxAbsScale(bone));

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

    readonly struct RagdollBoneConfig
    {
        public RagdollBoneConfig(string name, string parentName, string endBoneName, float radiusScale, float massWeight)
        {
            Name = name;
            ParentName = parentName;
            EndBoneName = endBoneName;
            RadiusScale = radiusScale;
            MassWeight = massWeight;
        }

        public string Name { get; }
        public string ParentName { get; }
        public string EndBoneName { get; }
        public float RadiusScale { get; }
        public float MassWeight { get; }
    }
}
