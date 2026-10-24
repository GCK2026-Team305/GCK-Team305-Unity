using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

public static class ExplosionPrefabBuilder
{
    const string PrefabPath = "Assets/Project/Prefabs/Effects/SemirealExplosion_Effect.prefab";
    const string Materials = "Assets/Project/Materials/Effects/";

    public static void BuildAndValidatePlayer()
    {
        Build();
        var exhaust = AssetDatabase.LoadAssetAtPath<Material>(Materials + "fire.mat");
        if (exhaust.GetTexture("_BaseMap") == null || exhaust.GetColor("_BaseColor").a <= 0)
            throw new InvalidOperationException("Exhaust material lost its texture or tint during rebuilding.");
        GameplayTuningValidator.ValidateForCI();
        SettingsMenuPrefabBuilder.Preview();
        SettingsMenuPrefabBuilder.BuildPlayer();
    }

    [MenuItem("Tools/Team305/Rebuild Explosion Presentation")]
    public static void Build()
    {
        var root = PrefabUtility.LoadPrefabContents(PrefabPath);
        try
        {
            foreach (var ps in root.GetComponentsInChildren<ParticleSystem>(true))
            {
                ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                var main = ps.main;
                main.duration = 3.2f;
                main.loop = false;
                main.scalingMode = ParticleSystemScalingMode.Hierarchy;
                main.simulationSpace = ParticleSystemSimulationSpace.World;
                main.startColor = Color.white;
                main.maxParticles = 80;
                var emission = ps.emission;
                emission.rateOverTime = 0;
                var renderer = ps.GetComponent<ParticleSystemRenderer>();
                renderer.sortingOrder = 0;
                renderer.sortMode = ParticleSystemSortMode.Distance;
                renderer.maxParticleSize = 2f;
                bool flipbook = ps.textureSheetAnimation.enabled;
                renderer.SetActiveVertexStreams(flipbook
                    ? new List<ParticleSystemVertexStream> { ParticleSystemVertexStream.Position, ParticleSystemVertexStream.Color, ParticleSystemVertexStream.UV, ParticleSystemVertexStream.UV2, ParticleSystemVertexStream.AnimBlend }
                    : new List<ParticleSystemVertexStream> { ParticleSystemVertexStream.Position, ParticleSystemVertexStream.Color, ParticleSystemVertexStream.UV });

                switch (ps.name)
                {
                    case "Fire_MainBlast": Configure(ps, 0, .85f, 1.25f, 1.8f, .1f, .65f, 3); break;
                    case "Fire_RearBloom": Configure(ps, .1f, 1.05f, .9f, 1.5f, .1f, .45f, 2); break;
                    case "Fire_LowFrontBurst": Configure(ps, .04f, .6f, .5f, .9f, .3f, .7f, 3); break;
                    case "Smoke_MainPlume": Configure(ps, .23f, 2.7f, 1.1f, 1.7f, .25f, .55f, 5); break;
                    case "Smoke_GroundRoll": Configure(ps, .14f, 1.9f, .5f, .85f, .35f, .75f, 12); break;
                    case "Ground_LowDust": Configure(ps, .04f, 1.7f, .4f, .9f, .8f, 2.4f, 18); break;
                    case "Fragments_HotDebris": Configure(ps, .03f, 1.1f, .016f, .04f, 2f, 5f, 24); break;
                    case "Fragments_ShortSparks": Configure(ps, 0, .65f, .008f, .025f, 3f, 6f, 40); break;
                    default: throw new InvalidOperationException("Unconfigured explosion system: " + ps.name);
                }
                bool smoke = ps.name.StartsWith("Smoke") || ps.name == "Ground_LowDust";
                var size = ps.sizeOverLifetime;
                size.enabled = true;
                size.size = new ParticleSystem.MinMaxCurve(1, smoke
                    ? Curve(0, .45f, .3f, .95f, 1, 1.45f)
                    : Curve(0, .65f, .15f, 1, 1, .65f));
                var color = ps.colorOverLifetime;
                color.enabled = true;
                var gradient = new Gradient();
                gradient.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) },
                    new[] { new GradientAlphaKey(0, 0), new GradientAlphaKey(1, .09f), new GradientAlphaKey(.8f, .6f), new GradientAlphaKey(0, 1) });
                color.color = gradient;
                if (smoke)
                {
                    main.gravityModifier = 0;
                    var noise = ps.noise;
                    noise.enabled = true;
                    noise.strength = .12f;
                    noise.frequency = .7f;
                    noise.scrollSpeed = .4f;
                    noise.quality = ParticleSystemNoiseQuality.Medium;
                }
                if (ps.name.StartsWith("Fragments"))
                {
                    main.gravityModifier = .7f;
                    var collision = ps.collision;
                    collision.enabled = true;
                    collision.type = ParticleSystemCollisionType.World;
                    collision.mode = ParticleSystemCollisionMode.Collision3D;
                    collision.quality = ParticleSystemCollisionQuality.Low;
                    collision.collidesWith = 1;
                    collision.enableDynamicColliders = false;
                    collision.maxCollisionShapes = 32;
                    collision.bounce = .2f;
                    collision.dampen = .45f;
                    collision.lifetimeLoss = .25f;
                }
                EditorUtility.SetDirty(renderer.sharedMaterial);
            }
            var light = root.GetComponentInChildren<Light>();
            light.color = new Color(1f, .48f, .16f);
            light.renderingLayerMask = 1;
            light.shadows = LightShadows.None;
            var clip = root.GetComponent<Animation>().clip;
            AnimationUtility.SetEditorCurve(clip, EditorCurveBinding.FloatCurve("Lighting/Flash_Light", typeof(Light), "m_Intensity"), Curve(0, 120, .06f, 65, .22f, 20, .65f, 0));
            AnimationUtility.SetEditorCurve(clip, EditorCurveBinding.FloatCurve("Lighting/Flash_Light", typeof(Light), "m_Range"), Curve(0, 12, .1f, 14, .4f, 9, .7f, .1f));
            foreach (string axis in new[] { "x", "y", "z" })
                AnimationUtility.SetEditorCurve(clip, EditorCurveBinding.FloatCurve("SmokeFlipbook", typeof(Transform), "m_LocalScale." + axis), AnimationCurve.Constant(0, 3.2f, 1));
            EditorUtility.SetDirty(clip);
            PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
        }
        finally { PrefabUtility.UnloadPrefabContents(root); }

        ConfigureMaterial("M_SemirealExplosion_FireDebrisFlipbook", new Color(1, .72f, .42f, 1), 2.4f, 0, .18f);
        ConfigureMaterial("M_SemirealExplosion_SmokeFlipbook", new Color(.9f, .93f, 1, .92f), 1, .75f, .35f);
        ConfigureMaterial("M_SemirealExplosion_Dust", new Color(.66f, .55f, .43f, .7f), 1, 1, .3f);
        ConfigureMaterial("M_SemirealExplosion_Embers", new Color(1, .52f, .16f, 1), 4, 0, .04f);

        var tuning = new SerializedObject(Resources.Load<GameplayTuning>("Data/gameplay_tuning"));
        tuning.FindProperty("_player._death._explosionScale").floatValue = 3;
        tuning.FindProperty("_player._death._explosionPlaybackSpeed").floatValue = .8f;
        tuning.ApplyModifiedPropertiesWithoutUndo();
        ConfigureSceneMaterials();
        AssetDatabase.SaveAssets();
        Debug.Log("EXPLOSION_AUTHORING PASS");
    }

    static void Configure(ParticleSystem ps, float delay, float lifetime, float sizeMin, float sizeMax, float speedMin, float speedMax, short count)
    {
        var main = ps.main;
        main.startDelay = delay;
        main.startLifetime = new ParticleSystem.MinMaxCurve(lifetime * .85f, lifetime);
        main.startSize = new ParticleSystem.MinMaxCurve(sizeMin, sizeMax);
        main.startSpeed = new ParticleSystem.MinMaxCurve(speedMin, speedMax);
        var emission = ps.emission;
        emission.SetBursts(new[] { new ParticleSystem.Burst(0, count) });
    }

    static AnimationCurve Curve(params float[] values)
    {
        var curve = new AnimationCurve();
        for (int i = 0; i < values.Length; i += 2) curve.AddKey(values[i], values[i + 1]);
        for (int i = 0; i < curve.length; i++)
        {
            AnimationUtility.SetKeyLeftTangentMode(curve, i, AnimationUtility.TangentMode.Linear);
            AnimationUtility.SetKeyRightTangentMode(curve, i, AnimationUtility.TangentMode.Linear);
        }
        return curve;
    }

    static void ConfigureMaterial(string name, Color color, float brightness, float lighting, float softness)
    {
        var material = AssetDatabase.LoadAssetAtPath<Material>(Materials + name + ".mat");
        bool flipbook = name.EndsWith("Flipbook");
        material.SetFloat("_FlipbookBlending", flipbook ? 1 : 0);
        if (flipbook) material.EnableKeyword("_FLIPBOOK_BLENDING"); else material.DisableKeyword("_FLIPBOOK_BLENDING");
        material.SetColor("_BaseColor", color);
        material.SetFloat("_Brightness", brightness);
        material.SetFloat("_LightingInfluence", lighting);
        material.SetFloat("_SoftDistance", softness);
        material.SetFloat("_CameraFadeDistance", .35f);
        material.SetFloat("_AlphaPower", 1);
        EditorUtility.SetDirty(material);
    }

    static void ConfigureSceneMaterials()
    {
        var source = AssetDatabase.LoadAssetAtPath<Material>("Assets/Project/Materials/MT_Rock01.mat");
        var rock = AssetDatabase.LoadAssetAtPath<Material>("Assets/Project/Materials/MT_FallingRock.mat");
        rock.CopyPropertiesFromMaterial(source);
        EditorUtility.SetDirty(rock);

        var exhaust = AssetDatabase.LoadAssetAtPath<Material>(Materials + "fire.mat");
        var texture = exhaust.GetTexture(exhaust.HasProperty("_MainTex") ? "_MainTex" : "_BaseMap");
        var tint = exhaust.GetColor(exhaust.HasProperty("_Color") ? "_Color" : "_BaseColor");
        exhaust.shader = Shader.Find("Project/Semireal Explosion Particle");
        exhaust.shaderKeywords = Array.Empty<string>();
        exhaust.SetTexture("_BaseMap", texture);
        exhaust.SetColor("_BaseColor", tint);
        exhaust.SetFloat("_Brightness", 1.5f);
        exhaust.SetFloat("_AlphaPower", 1);
        exhaust.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
        exhaust.SetFloat("_DstBlend", (float)BlendMode.One);
        exhaust.SetFloat("_SoftDistance", .08f);
        exhaust.SetFloat("_CameraFadeDistance", .15f);
        exhaust.SetFloat("_ZWrite", 0);
        EditorUtility.SetDirty(exhaust);

        const string dustPath = "Assets/Project/Resources/Effects/fx_dust_tire_smoke.prefab";
        var dust = PrefabUtility.LoadPrefabContents(dustPath);
        try
        {
            var material = AssetDatabase.LoadAssetAtPath<Material>(Materials + "M_SemirealExplosion_Dust.mat");
            foreach (var renderer in dust.GetComponentsInChildren<ParticleSystemRenderer>(true)) renderer.sharedMaterial = material;
            PrefabUtility.SaveAsPrefabAsset(dust, dustPath);
        }
        finally { PrefabUtility.UnloadPrefabContents(dust); }
    }
}
