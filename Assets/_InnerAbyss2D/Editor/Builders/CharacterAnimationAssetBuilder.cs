using System;
using System.IO;
using System.Linq;
using InnerAbyss2D.Characters;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using UnityEngine.InputSystem;

namespace InnerAbyss2D.Editor
{
    /// <summary>Builds the articulated character visuals and their locomotion and sword animation clips.</summary>
    public static class CharacterAnimationAssetBuilder
    {
        private const string Root = "Assets/_InnerAbyss2D/";
        private const string CeroPrefab = Root + "Prefabs/Characters/PF_Cero.prefab";
        private const string KaelPrefab = Root + "Prefabs/Characters/PF_Kael.prefab";
        private const string CeroSprite = Root + "Art/Characters/Cero/Sprites/Exports/Cero_SideProfile_Test.png";
        private const string KaelSprite = Root + "Art/Characters/Kael/Sprites/Exports/Kael_SideProfile_Test.png";
        private const string CeroWeaponSprite = Root + "Art/Weapons/Act1/Cero_SisterSword.png";
        private const string KaelWeaponSprite = Root + "Art/Weapons/Act1/Kael_SisterSword.png";
        private const string CeroRigAtlas = Root + "Art/Characters/Cero/Sprites/Source/RigParts/Cero_RigParts_Atlas.png";
        private const string KaelRigAtlas = Root + "Art/Characters/Kael/Sprites/Source/RigParts/Kael_RigParts_Atlas.png";
        private const string CeroController = Root + "Animations/Characters/Cero/Controllers/AC_Cero.controller";
        private const string KaelController = Root + "Animations/Characters/Kael/Controllers/AC_Kael.controller";
        private const string CeroClips = Root + "Animations/Characters/Cero/Clips/";
        private const string KaelClips = Root + "Animations/Characters/Kael/Clips/";
        private const string RequestMarker = "Library/InnerAbyss_AnimationBuild.request";
        private const string WeaponAnchorPath = "ArtRig/FrontArmPivot/FrontElbow/FrontHand/WeaponAnchor";

        [InitializeOnLoadMethod]
        private static void RunRequestedBuild()
        {
            if (!File.Exists(RequestMarker)) return;
            EditorApplication.delayCall += () =>
            {
                try
                {
                    Build();
                    File.Delete(RequestMarker);
                    Debug.Log("Inner Abyss character rigs, sword mounts, and animation clips were generated successfully.");
                }
                catch (Exception exception)
                {
                    Debug.LogException(exception);
                    Debug.LogError("Inner Abyss character rig and animation generation failed. The request marker was kept for retry.");
                }
            };
        }

        [MenuItem("Inner Abyss/Build Character Rigs and Animations")]
        public static void Build()
        {
            AssetDatabase.Refresh();
            ConfigureCeroSpriteImport();
            ConfigureWeaponSpriteImport(CeroWeaponSprite);
            ConfigureWeaponSpriteImport(KaelWeaponSprite);
            ImportRigAtlas(CeroRigAtlas, GetRigPartNames("Cero"));
            ImportRigAtlas(KaelRigAtlas, GetRigPartNames("Kael"));
            var ceroSprite = AssetDatabase.LoadAssetAtPath<Sprite>(CeroSprite);
            var kaelSprite = AssetDatabase.LoadAssetAtPath<Sprite>(KaelSprite);
            var ceroWeapon = AssetDatabase.LoadAssetAtPath<Sprite>(CeroWeaponSprite);
            var kaelWeapon = AssetDatabase.LoadAssetAtPath<Sprite>(KaelWeaponSprite);
            var ceroParts = LoadRigParts(CeroRigAtlas);
            var kaelParts = LoadRigParts(KaelRigAtlas);
            if (ceroSprite == null) throw new InvalidOperationException("Cero source sprite is missing or has not imported: " + CeroSprite);
            if (kaelSprite == null) throw new InvalidOperationException("Kael source sprite is missing: " + KaelSprite);
            if (ceroWeapon == null || kaelWeapon == null) throw new InvalidOperationException("A sister sword sprite is missing or has not imported.");
            if (ceroParts.Length != 20 || kaelParts.Length != 20) throw new InvalidOperationException("Each character rig atlas must import exactly 20 named sprites.");

            var ceroClips = CreateClips("Cero", CeroClips, -.492f, 1f);
            var kaelClips = CreateClips("Kael", KaelClips, -.590648f, 1f);
            var ceroController = CreateController("Cero", CeroController, ceroClips);
            var kaelController = CreateController("Kael", KaelController, kaelClips);
            ConfigurePrefab(CeroPrefab, ceroSprite, ceroParts, ceroWeapon, ceroController, -0.492f);
            ConfigurePrefab(KaelPrefab, kaelSprite, kaelParts, kaelWeapon, kaelController, -0.590648f);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
        }

        private static void ConfigureCeroSpriteImport()
        {
            var importer = AssetImporter.GetAtPath(CeroSprite) as TextureImporter;
            if (importer == null) throw new InvalidOperationException("Cero source PNG importer is unavailable: " + CeroSprite);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.filterMode = FilterMode.Bilinear;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.maxTextureSize = 1024;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.spritePixelsPerUnit = 780f;
            var textureSettings = new TextureImporterSettings();
            importer.ReadTextureSettings(textureSettings);
            textureSettings.spriteMeshType = SpriteMeshType.FullRect;
            textureSettings.spriteAlignment = (int)SpriteAlignment.Custom;
            textureSettings.spritePivot = new Vector2(.5f, 0f);
            importer.SetTextureSettings(textureSettings);
            importer.SaveAndReimport();
        }

        private static string[] GetRigPartNames(string character)
        {
            string prefix = character + "_";
            return new[] { "Head", "Neck", "Torso", "Pelvis", "RearCowl", "BackExtensions", "FrontCowl", "FrontSkirt",
                "RearUpperArm", "RearForearm", "RearHand", "FrontUpperArm", "FrontForearm", "FrontHand",
                "RearThigh", "RearShin", "RearFoot", "FrontThigh", "FrontShin", "FrontFoot" }
                .Select(name => prefix + name).ToArray();
        }

        private static void ConfigureWeaponSpriteImport(string path)
        {
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null) throw new InvalidOperationException("Sword TextureImporter is missing: " + path);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.filterMode = FilterMode.Bilinear;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.maxTextureSize = 4096;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.spritePixelsPerUnit = 100f;
            var textureSettings = new TextureImporterSettings();
            importer.ReadTextureSettings(textureSettings);
            textureSettings.spriteAlignment = (int)SpriteAlignment.Custom;
            textureSettings.spritePivot = new Vector2(.045f, .5f);
            importer.SetTextureSettings(textureSettings);
            importer.SaveAndReimport();
        }

        private static void ImportRigAtlas(string path, string[] names)
        {
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null) throw new InvalidOperationException("Rig atlas TextureImporter is missing: " + path);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Multiple;
            importer.filterMode = FilterMode.Bilinear;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.maxTextureSize = 2048;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.spritePixelsPerUnit = 512f;
            var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if (texture == null) throw new InvalidOperationException("Rig atlas did not load: " + path);
            var sheet = new SpriteMetaData[names.Length];
            float cellWidth = (float)texture.width / 5f;
            float cellHeight = (float)texture.height / 4f;
            for (int i = 0; i < names.Length; i++)
            {
                int column = i % 5;
                int rowFromTop = i / 5;
                sheet[i] = new SpriteMetaData
                {
                    name = names[i],
                    rect = new Rect(column * cellWidth, texture.height - (rowFromTop + 1) * cellHeight, cellWidth, cellHeight),
                    alignment = (int)SpriteAlignment.Center,
                    pivot = new Vector2(.5f, .5f)
                };
            }
            importer.spritesheet = sheet;
            importer.SaveAndReimport();
        }

        private static Sprite[] LoadRigParts(string path)
        {
            return AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>()
                .OrderBy(sprite => sprite.name, StringComparer.Ordinal).ToArray();
        }

        private static AnimationClip[] CreateClips(string character, string folder, float baseY, float baseScale)
        {
            var names = new[] { "Idle", "Run", "Jump", "Fall", "Dash", "Attack1" };
            var clips = new AnimationClip[names.Length];
            for (int i = 0; i < names.Length; i++)
            {
                string path = folder + character + "_" + names[i] + ".anim";
                var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
                if (clip == null)
                {
                    clip = new AnimationClip { name = character + "_" + names[i], frameRate = 30f };
                    AssetDatabase.CreateAsset(clip, path);
                }
                clip.name = character + "_" + names[i];
                clip.frameRate = 30f;
                clip.wrapMode = names[i] == "Idle" || names[i] == "Run" || names[i] == "Fall" ? WrapMode.Loop : WrapMode.Once;
                var clipSettings = AnimationUtility.GetAnimationClipSettings(clip);
                clipSettings.loopTime = names[i] == "Idle" || names[i] == "Run" || names[i] == "Fall";
                AnimationUtility.SetAnimationClipSettings(clip, clipSettings);
                PopulateClip(clip, character, names[i], baseY, baseScale);
                EditorUtility.SetDirty(clip);
                clips[i] = clip;
            }
            return clips;
        }

        private static void PopulateClip(AnimationClip clip, string character, string state, float baseY, float baseScale)
        {
            float duration = state == "Idle" ? 1.35f : state == "Run" ? .46f : state == "Fall" ? .5f : state == "Dash" ? .2f : state == "Attack1" ? (character == "Cero" ? .54f : .66f) : .34f;
            clip.ClearCurves();
            SetCurve(clip, "AnimatedArt", "m_LocalPosition.y", state == "Idle"
                ? Keys((0, baseY), (.35f, baseY + .025f), (.7f, baseY + .04f), (1.05f, baseY + .025f), (1.4f, baseY))
                : state == "Run" ? Keys((0, baseY), (.12f, baseY + .035f), (.24f, baseY), (.36f, baseY + .035f), (.48f, baseY))
                : state == "Jump" ? Keys((0, baseY), (.08f, baseY - .025f), (.18f, baseY + .035f), (.32f, baseY))
                : state == "Fall" ? Keys((0, baseY), (.25f, baseY - .02f), (.5f, baseY))
                : state == "Attack1" ? Keys((0, baseY), (.12f, baseY - .025f), (.27f, baseY + .035f), (.42f, baseY), (duration, baseY))
                : state == "Dash" ? Keys((0, baseY), (.05f, baseY - .04f), (.14f, baseY + .04f), (.2f, baseY))
                : Keys((0, baseY), (.2f, baseY)));

            SetCurve(clip, "AnimatedArt", "m_LocalScale.x", state == "Run"
                ? Keys((0, baseScale), (.12f, baseScale * 1.08f), (.24f, baseScale), (.36f, baseScale * 1.08f), (.48f, baseScale))
                : state == "Jump" ? Keys((0, baseScale), (.08f, baseScale * .92f), (.18f, baseScale * .94f), (.32f, baseScale))
                : state == "Fall" ? Keys((0, baseScale), (.25f, baseScale * 1.08f), (.5f, baseScale))
                : state == "Dash" ? Keys((0, baseScale), (.05f, baseScale * 1.2f), (.14f, baseScale * 1.2f), (.2f, baseScale))
                : state == "Attack1" ? Keys((0, baseScale), (.12f, baseScale * 1.04f), (.27f, baseScale * .94f), (.42f, baseScale * 1.025f), (duration, baseScale))
                : Keys((0, baseScale), (.34f, baseScale), (.675f, baseScale), (1.012f, baseScale), (1.35f, baseScale)));

            SetCurve(clip, "AnimatedArt", "m_LocalScale.y", state == "Idle"
                ? Keys((0, baseScale), (.35f, baseScale * 1.025f), (.7f, baseScale * 1.045f), (1.05f, baseScale * 1.025f), (1.4f, baseScale))
                : state == "Run" ? Keys((0, baseScale), (.12f, baseScale * .92f), (.24f, baseScale), (.36f, baseScale * .92f), (.48f, baseScale))
                : state == "Jump" ? Keys((0, baseScale), (.08f, baseScale * .9f), (.18f, baseScale * 1.16f), (.32f, baseScale * 1.08f))
                : state == "Fall" ? Keys((0, baseScale), (.25f, baseScale * .9f), (.5f, baseScale))
                : state == "Dash" ? Keys((0, baseScale), (.05f, baseScale * .82f), (.14f, baseScale * .82f), (.2f, baseScale))
                : state == "Attack1" ? Keys((0, baseScale), (.12f, baseScale * .94f), (.27f, baseScale * 1.09f), (.42f, baseScale * .98f), (duration, baseScale))
                : Keys((0, baseScale), (.34f, baseScale), (.675f, baseScale), (1.012f, baseScale), (1.35f, baseScale)));

            SetCurve(clip, "AnimatedArt", "localEulerAnglesRaw.z", state == "Run"
                ? Keys((0, 0), (.12f, -9), (.24f, 0), (.36f, 9), (.48f, 0))
                : state == "Jump" ? Keys((0, 0), (.08f, -4), (.18f, 7), (.32f, 0))
                : state == "Fall" ? Keys((0, -5), (.25f, -10), (.5f, -5))
                : state == "Dash" ? Keys((0, 0), (.05f, -12), (.14f, -12), (.2f, 0))
                : state == "Attack1" ? (character == "Cero"
                    ? Keys((0, 0), (.12f, -11), (.27f, 16), (.42f, 7), (duration, 0))
                    : Keys((0, 0), (.16f, -8), (.33f, 13), (.52f, 5), (duration, 0)))
                : Keys((0, 0), (.35f, 1.5f), (.7f, 0), (1.05f, -1.5f), (1.4f, 0)));

            if (state == "Attack1")
            {
                float impact = character == "Cero" ? .24f : .31f;
                SetCurve(clip, WeaponAnchorPath, "localPosition.x", Keys((0, .025f), (.12f, -.015f), (impact, .12f), (impact + .12f, .18f), (duration, .025f)));
                SetCurve(clip, WeaponAnchorPath, "localPosition.y", Keys((0, .015f), (.12f, .07f), (impact, .035f), (impact + .12f, -.015f), (duration, .015f)));
                SetCurve(clip, WeaponAnchorPath, "localEulerAnglesRaw.z", character == "Cero"
                    ? Keys((0, -62), (.12f, -112), (.24f, 32), (.36f, 74), (.46f, 20), (duration, -62))
                    : Keys((0, -62), (.16f, -118), (.31f, 22), (.44f, 68), (.56f, 16), (duration, -62)));
                SetCurve(clip, "ArtRig/FrontArmPivot", "localEulerAnglesRaw.z", Keys((0, 0), (.12f, -22), (impact, 32), (impact + .12f, 18), (duration, 0)));
                SetCurve(clip, "ArtRig/RearArmPivot", "localEulerAnglesRaw.z", Keys((0, 0), (impact, -8), (impact + .12f, 7), (duration, 0)));
                AnimationUtility.SetEditorCurve(clip, EditorCurveBinding.FloatCurve(WeaponAnchorPath + "/WeaponBlade", typeof(SpriteRenderer), "m_Color.a"), Keys((0, 1), (duration, 1)));
            }
            if (state == "Idle")
            {
                SetCurve(clip, "ArtRig/BackExtensions", "localEulerAnglesRaw.z", Keys((0, 0), (.34f, 1.6f), (.675f, 0), (1.012f, -1.6f), (1.35f, 0)));
                SetCurve(clip, "ArtRig/Head", "localEulerAnglesRaw.z", Keys((0, 0), (.34f, .8f), (.675f, 0), (1.012f, -.8f), (1.35f, 0)));
            }
            if (state == "Run")
            {
                SetCurve(clip, "ArtRig/RearLegPivot", "localEulerAnglesRaw.z", Keys((0, 26), (.115f, 0), (.23f, -26), (.345f, 0), (.46f, 26)));
                SetCurve(clip, "ArtRig/FrontLegPivot", "localEulerAnglesRaw.z", Keys((0, -26), (.115f, 0), (.23f, 26), (.345f, 0), (.46f, -26)));
                SetCurve(clip, "ArtRig/RearArmPivot", "localEulerAnglesRaw.z", Keys((0, -18), (.115f, 4), (.23f, 18), (.345f, -4), (.46f, -18)));
                SetCurve(clip, "ArtRig/FrontArmPivot", "localEulerAnglesRaw.z", Keys((0, 18), (.115f, -4), (.23f, -18), (.345f, 4), (.46f, 18)));
                SetCurve(clip, "ArtRig/BackExtensions", "localEulerAnglesRaw.z", Keys((0, -3), (.115f, 2), (.23f, 3), (.345f, -2), (.46f, -3)));
            }
            if (state == "Jump")
            {
                SetCurve(clip, "ArtRig/RearLegPivot", "localEulerAnglesRaw.z", Keys((0, 18), (.1f, -18), (.2f, 11), (.34f, 5)));
                SetCurve(clip, "ArtRig/FrontLegPivot", "localEulerAnglesRaw.z", Keys((0, -18), (.1f, 18), (.2f, -11), (.34f, -5)));
                SetCurve(clip, "ArtRig/FrontArmPivot", "localEulerAnglesRaw.z", Keys((0, -12), (.1f, 24), (.2f, -5), (.34f, 0)));
            }
            if (state == "Fall")
            {
                SetCurve(clip, "ArtRig/RearLegPivot", "localEulerAnglesRaw.z", Keys((0, 8), (.25f, 18), (.5f, 8)));
                SetCurve(clip, "ArtRig/FrontLegPivot", "localEulerAnglesRaw.z", Keys((0, -8), (.25f, -18), (.5f, -8)));
                SetCurve(clip, "ArtRig/BackExtensions", "localEulerAnglesRaw.z", Keys((0, -4), (.25f, -11), (.5f, -4)));
            }
            if (state == "Dash")
            {
                SetCurve(clip, "DashTrail", "m_LocalPosition.x", Keys((0, -.1f), (.04f, -.2f), (.12f, -.32f), (.2f, -.1f)));
                AnimationUtility.SetEditorCurve(clip, EditorCurveBinding.FloatCurve("DashTrail", typeof(SpriteRenderer), "m_Color.a"), Keys((0, 0), (.035f, .5f), (.11f, .38f), (.2f, 0)));
                SetCurve(clip, "ArtRig/RearLegPivot", "localEulerAnglesRaw.z", Keys((0, 8), (.05f, 8), (.14f, 8), (.2f, 0)));
                SetCurve(clip, "ArtRig/FrontLegPivot", "localEulerAnglesRaw.z", Keys((0, -8), (.05f, -8), (.14f, -8), (.2f, 0)));
                SetCurve(clip, "ArtRig/BackExtensions", "localEulerAnglesRaw.z", Keys((0, -8), (.05f, -8), (.14f, -4), (.2f, 0)));
            }
            clip.SetCurve("AnimatedArt", typeof(Transform), "m_LocalPosition.x", AnimationCurve.Constant(0, duration, 0));
            clip.EnsureQuaternionContinuity();
        }

        private static AnimationCurve Keys(params (float time, float value)[] keys)
        {
            var curve = new AnimationCurve();
            foreach (var key in keys) curve.AddKey(new Keyframe(key.time, key.value));
            return curve;
        }

        private static void SetCurve(AnimationClip clip, string path, string property, AnimationCurve curve)
        {
            AnimationUtility.SetEditorCurve(clip, EditorCurveBinding.FloatCurve(path, typeof(Transform), property), curve);
        }

        private static AnimatorController CreateController(string character, string path, AnimationClip[] clips)
        {
            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(path);
            if (controller == null) controller = AnimatorController.CreateAnimatorControllerAtPath(path);
            controller.parameters = Array.Empty<AnimatorControllerParameter>();
            controller.AddParameter("Speed", AnimatorControllerParameterType.Float);
            controller.AddParameter("VerticalSpeed", AnimatorControllerParameterType.Float);
            controller.AddParameter("IsGrounded", AnimatorControllerParameterType.Bool);
            controller.AddParameter("IsDashing", AnimatorControllerParameterType.Bool);
            controller.AddParameter("Attack1", AnimatorControllerParameterType.Trigger);

            var machine = controller.layers[0].stateMachine;
            foreach (var state in machine.states) machine.RemoveState(state.state);
            foreach (var transition in machine.anyStateTransitions)
                machine.RemoveAnyStateTransition(transition);
            var states = new AnimatorState[6];
            for (int i = 0; i < states.Length; i++)
            {
                states[i] = machine.AddState(new[] { "Idle", "Run", "Jump", "Fall", "Dash", "Attack1" }[i]);
                states[i].motion = clips[i];
                states[i].writeDefaultValues = true;
            }
            machine.defaultState = states[0];
            AddCondition(AddAnyTransition(machine, states[4]), AnimatorConditionMode.If, "IsDashing", 0);
            AddCondition(AddAnyTransition(machine, states[5]), AnimatorConditionMode.If, "Attack1", 0);
            AddCondition(Transition(states[0], states[1]), AnimatorConditionMode.Greater, "Speed", .05f);
            AddCondition(Transition(states[0], states[2]), AnimatorConditionMode.IfNot, "IsGrounded", 0);
            AddCondition(states[0].transitions[1], AnimatorConditionMode.Greater, "VerticalSpeed", .05f);
            AddCondition(Transition(states[1], states[0]), AnimatorConditionMode.Less, "Speed", .05f);
            AddCondition(Transition(states[1], states[2]), AnimatorConditionMode.IfNot, "IsGrounded", 0);
            AddCondition(states[1].transitions[1], AnimatorConditionMode.Greater, "VerticalSpeed", .05f);
            AddCondition(Transition(states[2], states[3]), AnimatorConditionMode.Less, "VerticalSpeed", -.05f);
            AddCondition(Transition(states[2], states[0]), AnimatorConditionMode.If, "IsGrounded", 0);
            AddCondition(states[2].transitions[0], AnimatorConditionMode.Less, "Speed", .05f);
            AddCondition(Transition(states[2], states[1]), AnimatorConditionMode.If, "IsGrounded", 0);
            AddCondition(states[2].transitions[1], AnimatorConditionMode.Greater, "Speed", .05f);
            AddCondition(Transition(states[3], states[0]), AnimatorConditionMode.If, "IsGrounded", 0);
            AddCondition(states[3].transitions[0], AnimatorConditionMode.Less, "Speed", .05f);
            AddCondition(Transition(states[3], states[1]), AnimatorConditionMode.If, "IsGrounded", 0);
            AddCondition(states[3].transitions[1], AnimatorConditionMode.Greater, "Speed", .05f);
            AddMovementExit(states[4], states);
            AddAttackExit(states[5], states);
            EditorUtility.SetDirty(controller);
            return controller;
        }

        private static AnimatorStateTransition Transition(AnimatorState from, AnimatorState to)
        {
            var transition = from.AddTransition(to);
            transition.hasExitTime = false;
            transition.duration = .05f;
            return transition;
        }

        private static AnimatorStateTransition AddAnyTransition(AnimatorStateMachine machine, AnimatorState destination)
        {
            var transition = machine.AddAnyStateTransition(destination);
            transition.hasExitTime = false;
            transition.canTransitionToSelf = false;
            transition.duration = .05f;
            return transition;
        }

        private static void AddMovementExit(AnimatorState from, AnimatorState[] states)
        {
            AddCondition(Transition(from, states[2]), AnimatorConditionMode.IfNot, "IsDashing", 0);
            AddCondition(from.transitions[from.transitions.Length - 1], AnimatorConditionMode.IfNot, "IsGrounded", 0);
            AddCondition(from.transitions[from.transitions.Length - 1], AnimatorConditionMode.Greater, "VerticalSpeed", .05f);
            AddCondition(Transition(from, states[3]), AnimatorConditionMode.IfNot, "IsDashing", 0);
            AddCondition(from.transitions[from.transitions.Length - 1], AnimatorConditionMode.IfNot, "IsGrounded", 0);
            AddCondition(from.transitions[from.transitions.Length - 1], AnimatorConditionMode.Less, "VerticalSpeed", .05f);
            AddCondition(Transition(from, states[1]), AnimatorConditionMode.IfNot, "IsDashing", 0);
            AddCondition(from.transitions[from.transitions.Length - 1], AnimatorConditionMode.If, "IsGrounded", 0);
            AddCondition(from.transitions[from.transitions.Length - 1], AnimatorConditionMode.Greater, "Speed", .05f);
            AddCondition(Transition(from, states[0]), AnimatorConditionMode.IfNot, "IsDashing", 0);
            AddCondition(from.transitions[from.transitions.Length - 1], AnimatorConditionMode.If, "IsGrounded", 0);
        }

        private static void AddAttackExit(AnimatorState from, AnimatorState[] states)
        {
            AddExitCondition(from, states[2], AnimatorConditionMode.IfNot, "IsGrounded", 0, AnimatorConditionMode.Greater, "VerticalSpeed", .05f);
            AddExitCondition(from, states[3], AnimatorConditionMode.IfNot, "IsGrounded", 0, AnimatorConditionMode.Less, "VerticalSpeed", .05f);
            AddExitCondition(from, states[1], AnimatorConditionMode.If, "IsGrounded", 0, AnimatorConditionMode.Greater, "Speed", .05f);
            AddExitCondition(from, states[0], AnimatorConditionMode.If, "IsGrounded", 0, AnimatorConditionMode.Less, "Speed", .05f);
        }

        private static void AddExitCondition(AnimatorState from, AnimatorState to, AnimatorConditionMode firstMode, string firstParam, float firstThreshold, AnimatorConditionMode secondMode, string secondParam, float secondThreshold)
        {
            var transition = from.AddTransition(to);
            transition.hasExitTime = true;
            transition.exitTime = .98f;
            transition.duration = .06f;
            AddCondition(transition, firstMode, firstParam, firstThreshold);
            AddCondition(transition, secondMode, secondParam, secondThreshold);
        }

        private static void AddCondition(AnimatorStateTransition transition, AnimatorConditionMode mode, string parameter, float threshold)
        {
            transition.AddCondition(mode, threshold, parameter);
        }

        private static void ConfigurePrefab(string path, Sprite characterSprite, Sprite[] rigParts, Sprite weaponSprite, AnimatorController controller, float artOffsetY)
        {
            var root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                var visualRoot = root.transform.Find("VisualRoot") ?? root.transform.Find("CharacterVisualRoot");
                if (visualRoot == null) throw new InvalidOperationException(path + " has no VisualRoot.");
                var animator = visualRoot.GetComponent<Animator>();
                if (animator == null) animator = visualRoot.gameObject.AddComponent<Animator>();
                animator.runtimeAnimatorController = controller;
                animator.applyRootMotion = false;

                var art = visualRoot.Find("AnimatedArt");
                if (art == null)
                {
                    var go = new GameObject("AnimatedArt");
                    art = go.transform;
                    art.SetParent(visualRoot, false);
                }
                art.localPosition = new Vector3(0, artOffsetY, 0);
                art.localRotation = Quaternion.identity;
                art.localScale = Vector3.one;
                var renderers = root.GetComponentsInChildren<SpriteRenderer>(true);
                foreach (var renderer in renderers)
                {
                    if (renderer.transform == visualRoot) renderer.enabled = false;
                }

                Transform spriteTransform = art.Find("CharacterSprite");
                if (spriteTransform == null)
                {
                    if (path == KaelPrefab)
                    {
                        spriteTransform = art.Find("Kael_SideProfile_Test");
                        if (spriteTransform == null) spriteTransform = visualRoot.Find("Kael_SideProfile_Test");
                        if (spriteTransform != null) spriteTransform.SetParent(art, false);
                    }
                    if (spriteTransform == null)
                    {
                        var spriteGo = new GameObject("CharacterSprite");
                        spriteTransform = spriteGo.transform;
                        spriteTransform.SetParent(art, false);
                    }
                }
                spriteTransform.localPosition = Vector3.zero;
                spriteTransform.localRotation = Quaternion.identity;
                spriteTransform.localScale = Vector3.one;
                var spriteRenderer = spriteTransform.GetComponent<SpriteRenderer>();
                if (spriteRenderer == null) spriteRenderer = spriteTransform.gameObject.AddComponent<SpriteRenderer>();
                spriteRenderer.sprite = characterSprite;
                // Keep the full-body render as a reversible reference in the prefab, and render
                // the articulated cutouts instead. Physics stays on the prefab root.
                spriteRenderer.enabled = false;
                spriteRenderer.color = Color.white;
                spriteRenderer.sortingOrder = 3;

                var rig = art.Find("ArtRig");
                if (rig == null)
                {
                    var rigObject = new GameObject("ArtRig");
                    rig = rigObject.transform;
                    rig.SetParent(art, false);
                }
                rig.localPosition = Vector3.zero;
                rig.localRotation = Quaternion.identity;
                rig.localScale = Vector3.one;
                BuildRigArt(rig, rigParts);

                var weaponHand = art.Find("ArtRig/FrontArmPivot/FrontElbow/FrontHand");
                if (weaponHand == null) throw new InvalidOperationException("The character art rig has no front hand for the sword mount.");
                var weapon = weaponHand.Find("WeaponAnchor");
                if (weapon == null) weapon = art.Find("WeaponAnchor");
                if (weapon == null)
                {
                    var weaponGo = new GameObject("WeaponAnchor");
                    weapon = weaponGo.transform;
                }
                // Keep the sword attached to the animated hand; the sprite pivot is the grip.
                weapon.SetParent(weaponHand, false);
                weapon.localPosition = new Vector3(.035f, -.015f, -.02f);
                weapon.localRotation = Quaternion.Euler(0, 0, -62f);
                weapon.localScale = Vector3.one;
                var blade = weapon.Find("WeaponBlade");
                if (blade == null)
                {
                    var bladeGo = new GameObject("WeaponBlade");
                    blade = bladeGo.transform;
                    blade.SetParent(weapon, false);
                }
                blade.localPosition = Vector3.zero;
                blade.localRotation = Quaternion.identity;
                float bladeScale = 1.08f / Mathf.Max(.01f, weaponSprite.bounds.size.x);
                blade.localScale = Vector3.one * bladeScale;
                var weaponRenderer = blade.GetComponent<SpriteRenderer>();
                if (weaponRenderer == null) weaponRenderer = blade.gameObject.AddComponent<SpriteRenderer>();
                weaponRenderer.sprite = weaponSprite;
                weaponRenderer.color = Color.white;
                weaponRenderer.sortingOrder = 20;

                var trail = art.Find("DashTrail");
                if (trail == null)
                {
                    var trailGo = new GameObject("DashTrail");
                    trail = trailGo.transform;
                    trail.SetParent(art, false);
                }
                trail.localPosition = new Vector3(-.1f, 0, .01f);
                trail.localRotation = Quaternion.identity;
                trail.localScale = new Vector3(.94f, .98f, 1f);
                var trailRenderer = trail.GetComponent<SpriteRenderer>();
                if (trailRenderer == null) trailRenderer = trail.gameObject.AddComponent<SpriteRenderer>();
                trailRenderer.sprite = characterSprite;
                var trailColor = trailRenderer.color;
                trailColor.a = 0f;
                trailRenderer.color = trailColor;
                trailRenderer.sortingOrder = 19;

                var debug = root.GetComponent<CharacterAnimationDebug2D>();
                if (debug != null)
                {
                    var serialized = new SerializedObject(debug);
                    serialized.FindProperty("motor").objectReferenceValue = root.GetComponent<CharacterMotor2D>();
                    serialized.FindProperty("animator").objectReferenceValue = animator;
                    serialized.ApplyModifiedPropertiesWithoutUndo();
                }
                PrefabUtility.SaveAsPrefabAsset(root, path);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }

        private static void BuildRigArt(Transform rig, Sprite[] parts)
        {
            var nameToSprite = parts.ToDictionary(sprite => sprite.name, sprite => sprite, StringComparer.Ordinal);
            string prefix = rig.parent.parent.parent.name == "PF_Kael" ? "Kael_" : "Cero_";

            var backExtensions = CreateRigSprite(rig, "BackExtensions", GetPart(nameToSprite, prefix + "BackExtensions"),
                new Vector3(-.08f, 1.02f, .04f), new Vector3(1.48f, 2.5f, 1f), 0);
            CreateRigSprite(rig, "RearCowl", GetPart(nameToSprite, prefix + "RearCowl"),
                new Vector3(-.01f, 1.28f, .02f), new Vector3(1.32f, 1.22f, 1f), 2);

            var rearLeg = CreateRigPivot(rig, "RearLegPivot", new Vector3(-.1f, .55f, 0));
            CreateRigSprite(rearLeg, "RearThigh", GetPart(nameToSprite, prefix + "RearThigh"), new Vector3(0f, -.12f, 0f), new Vector3(.82f, 1.18f, 1f), 3);
            var rearKnee = CreateRigPivot(rearLeg, "RearKnee", new Vector3(0f, -.28f, 0f));
            CreateRigSprite(rearKnee, "RearShin", GetPart(nameToSprite, prefix + "RearShin"), new Vector3(0f, -.13f, 0f), new Vector3(.78f, 1.22f, 1f), 3);
            CreateRigSprite(rearKnee, "RearFoot", GetPart(nameToSprite, prefix + "RearFoot"), new Vector3(.03f, -.32f, -.01f), new Vector3(1.08f, .72f, 1f), 4);

            CreateRigSprite(rig, "Pelvis", GetPart(nameToSprite, prefix + "Pelvis"), new Vector3(0f, .62f, 0f), new Vector3(1.22f, 1.02f, 1f), 6);
            CreateRigSprite(rig, "FrontSkirt", GetPart(nameToSprite, prefix + "FrontSkirt"), new Vector3(.02f, .47f, -.015f), new Vector3(1.25f, 1.6f, 1f), 7);

            var frontLeg = CreateRigPivot(rig, "FrontLegPivot", new Vector3(.11f, .55f, -.025f));
            CreateRigSprite(frontLeg, "FrontThigh", GetPart(nameToSprite, prefix + "FrontThigh"), new Vector3(0f, -.12f, 0f), new Vector3(.82f, 1.18f, 1f), 8);
            var frontKnee = CreateRigPivot(frontLeg, "FrontKnee", new Vector3(0f, -.28f, 0f));
            CreateRigSprite(frontKnee, "FrontShin", GetPart(nameToSprite, prefix + "FrontShin"), new Vector3(0f, -.13f, 0f), new Vector3(.78f, 1.22f, 1f), 8);
            CreateRigSprite(frontKnee, "FrontFoot", GetPart(nameToSprite, prefix + "FrontFoot"), new Vector3(.03f, -.32f, -.01f), new Vector3(1.08f, .72f, 1f), 9);

            CreateRigSprite(rig, "Torso", GetPart(nameToSprite, prefix + "Torso"), new Vector3(0f, 1.12f, -.04f), new Vector3(1.18f, 1.38f, 1f), 10);
            CreateRigSprite(rig, "Neck", GetPart(nameToSprite, prefix + "Neck"), new Vector3(0f, 1.63f, -.05f), new Vector3(.72f, .82f, 1f), 11);
            var head = CreateRigSprite(rig, "Head", GetPart(nameToSprite, prefix + "Head"), new Vector3(.02f, 1.86f, -.06f), new Vector3(1.17f, 1.17f, 1f), 13);
            var headPivot = head.transform;
            headPivot.name = "Head";
            CreateRigSprite(rig, "FrontCowl", GetPart(nameToSprite, prefix + "FrontCowl"), new Vector3(.02f, 1.3f, -.065f), new Vector3(1.25f, 1.04f, 1f), 14);

            var rearArm = CreateRigPivot(rig, "RearArmPivot", new Vector3(-.15f, 1.42f, .015f));
            CreateRigSprite(rearArm, "RearUpperArm", GetPart(nameToSprite, prefix + "RearUpperArm"), new Vector3(0f, -.11f, 0f), new Vector3(.68f, .98f, 1f), 6);
            var rearElbow = CreateRigPivot(rearArm, "RearElbow", new Vector3(0f, -.22f, 0f));
            CreateRigSprite(rearElbow, "RearForearm", GetPart(nameToSprite, prefix + "RearForearm"), new Vector3(0f, -.13f, 0f), new Vector3(.66f, 1f, 1f), 6);
            CreateRigSprite(rearElbow, "RearHand", GetPart(nameToSprite, prefix + "RearHand"), new Vector3(0f, -.31f, -.01f), new Vector3(.72f, .82f, 1f), 7);

            var frontArm = CreateRigPivot(rig, "FrontArmPivot", new Vector3(.15f, 1.42f, -.1f));
            CreateRigSprite(frontArm, "FrontUpperArm", GetPart(nameToSprite, prefix + "FrontUpperArm"), new Vector3(0f, -.11f, 0f), new Vector3(.68f, .98f, 1f), 15);
            var frontElbow = CreateRigPivot(frontArm, "FrontElbow", new Vector3(0f, -.22f, 0f));
            CreateRigSprite(frontElbow, "FrontForearm", GetPart(nameToSprite, prefix + "FrontForearm"), new Vector3(0f, -.13f, 0f), new Vector3(.66f, 1f, 1f), 15);
            CreateRigSprite(frontElbow, "FrontHand", GetPart(nameToSprite, prefix + "FrontHand"), new Vector3(0f, -.31f, -.01f), new Vector3(.72f, .82f, 1f), 16);
        }

        private static Sprite GetPart(System.Collections.Generic.Dictionary<string, Sprite> parts, string name)
        {
            if (!parts.TryGetValue(name, out var sprite) || sprite == null)
                throw new InvalidOperationException("A named cutout sprite is missing from the character rig atlas: " + name);
            return sprite;
        }

        private static Transform CreateRigPivot(Transform parent, string name, Vector3 position)
        {
            var child = parent.Find(name);
            if (child == null)
            {
                var go = new GameObject(name);
                child = go.transform;
                child.SetParent(parent, false);
            }
            child.localPosition = position;
            child.localRotation = Quaternion.identity;
            child.localScale = Vector3.one;
            return child;
        }

        private static SpriteRenderer CreateRigSprite(Transform parent, string name, Sprite sprite, Vector3 position, Vector3 scale, int sortingOrder)
        {
            var child = CreateRigPivot(parent, name, position);
            child.localScale = scale;
            var renderer = child.GetComponent<SpriteRenderer>();
            if (renderer == null) renderer = child.gameObject.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.color = Color.white;
            renderer.sortingOrder = sortingOrder;
            return renderer;
        }
    }
}
