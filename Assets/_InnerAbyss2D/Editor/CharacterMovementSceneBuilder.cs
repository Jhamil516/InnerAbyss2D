using System.IO;
using InnerAbyss2D.Characters;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace InnerAbyss2D.Editor
{
    public static class CharacterMovementSceneBuilder
    {
        private const string Root = "Assets/_InnerAbyss2D/";
        private const string InputAssetPath = Root + "Input/InnerAbyss2D.inputactions";
        private const string TempVisualPath = Root + "Art/Characters/TempMovement/";
        private const string AnimatorPath = Root + "Animations/CharacterMovement/AC_CharacterMovement.controller";
        private const string ScenePath = Root + "Scenes/Gameplay/SC_CharacterMovement.unity";
        private const string CeroPrefabPath = Root + "Prefabs/Characters/PF_Cero.prefab";
        private const string KaelPrefabPath = Root + "Prefabs/Characters/PF_Kael.prefab";
        private const string CeroSpritePath = TempVisualPath + "TEMP_Cero_GeometricProxy.png";
        private const string KaelSpritePath = TempVisualPath + "TEMP_Kael_GeometricProxy.png";
        private const string WhiteSpritePath = TempVisualPath + "TEMP_WhiteBlock.png";

        [MenuItem("Inner Abyss/Build Character Movement Test Scene")]
        public static void Build()
        {
            EnsureFolders();
            EnsureTemporarySprites();
            var input = AssetDatabase.LoadAssetAtPath<InputActionAsset>(InputAssetPath);
            ValidateActions(input);
            var animator = EnsureAnimatorController();
            var ceroSprite = AssetDatabase.LoadAssetAtPath<Sprite>(CeroSpritePath);
            var kaelSprite = AssetDatabase.LoadAssetAtPath<Sprite>(KaelSpritePath);
            var whiteSprite = AssetDatabase.LoadAssetAtPath<Sprite>(WhiteSpritePath);
            var ceroPrefab = BuildCharacterPrefab("Cero", CharacterId.Cero, input, animator, ceroSprite, new Color(.42f, .88f, .72f), 6.5f, 52f, 74f, 3.15f, 2.6f, 12.5f, .16f, .62f, true);
            var kaelPrefab = BuildCharacterPrefab("Kael", CharacterId.Kael, input, animator, kaelSprite, new Color(.91f, .94f, .92f), 5.6f, 38f, 57f, 3.55f, 2.35f, 11.5f, .18f, .78f, false);
            BuildTestScene(ceroPrefab, kaelPrefab, whiteSprite);
            AddSceneToBuildSettings(ScenePath);
            if (SceneManager.GetActiveScene().path != ScenePath)
                EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            CharacterSwitchSceneBuilder.ConfigureScene(SceneManager.GetActiveScene());
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("Character movement test assets and SC_CharacterMovement were built or repaired.");
        }

        private static void EnsureFolders()
        {
            EnsureFolder(Root + "Art/Characters/", "TempMovement");
            EnsureFolder(Root + "Animations/", "CharacterMovement");
        }

        private static void EnsureFolder(string parent, string name)
        {
            string path = parent + name;
            if (!AssetDatabase.IsValidFolder(path)) AssetDatabase.CreateFolder(parent.TrimEnd('/'), name);
        }

        private static void ValidateActions(InputActionAsset input)
        {
            if (input == null) throw new System.InvalidOperationException("Missing InputActionAsset at " + InputAssetPath);
            foreach (string action in new[] { "Move", "Jump", "Dash" })
                if (input.FindAction("Gameplay/" + action, false) == null)
                    throw new System.InvalidOperationException("Missing Gameplay/" + action + " in InnerAbyss2D.inputactions.");
        }

        private static void EnsureTemporarySprites()
        {
            CreatePolygonSprite(CeroSpritePath, new Vector2[] { new Vector2(.5f, .96f), new Vector2(.92f, .5f), new Vector2(.5f, .04f), new Vector2(.08f, .5f) }, new Color32(95, 211, 166, 255), new Rect(.38f, .38f, .24f, .24f));
            CreatePolygonSprite(KaelSpritePath, new Vector2[] { new Vector2(.25f, .93f), new Vector2(.75f, .93f), new Vector2(.98f, .5f), new Vector2(.75f, .07f), new Vector2(.25f, .07f), new Vector2(.02f, .5f) }, new Color32(234, 240, 235, 255), new Rect(.18f, .43f, .64f, .14f), new Color32(210, 74, 88, 255));
            var whitePixels = new Color32[64 * 64];
            for (int i = 0; i < whitePixels.Length; i++) whitePixels[i] = Color.white;
            WritePng(WhiteSpritePath, 64, 64, whitePixels);
            AssetDatabase.Refresh();
            ConfigureSprite(CeroSpritePath, 64, 64);
            ConfigureSprite(KaelSpritePath, 64, 64);
            ConfigureSprite(WhiteSpritePath, 64, 64);
        }

        private static void CreatePolygonSprite(string path, Vector2[] polygon, Color32 fill, Rect inset, Color32 insetColor = default)
        {
            if (File.Exists(path)) return;
            const int size = 64;
            var pixels = new Color32[size * size];
            bool hasInset = insetColor.a > 0;
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                var p = new Vector2((x + .5f) / size, (y + .5f) / size);
                bool inside = PointInPolygon(p, polygon);
                if (!inside) continue;
                bool inInset = hasInset && p.x >= inset.xMin && p.x <= inset.xMax && p.y >= inset.yMin && p.y <= inset.yMax;
                pixels[y * size + x] = inInset ? insetColor : fill;
            }
            WritePng(path, size, size, pixels);
        }

        private static bool PointInPolygon(Vector2 p, Vector2[] polygon)
        {
            bool inside = false;
            for (int i = 0, j = polygon.Length - 1; i < polygon.Length; j = i++)
            {
                var a = polygon[i]; var b = polygon[j];
                bool crosses = (a.y > p.y) != (b.y > p.y) && p.x < (b.x - a.x) * (p.y - a.y) / (b.y - a.y) + a.x;
                if (crosses) inside = !inside;
            }
            return inside;
        }

        private static void WritePng(string path, int width, int height, Color32[] pixels)
        {
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
            texture.SetPixels32(pixels);
            texture.Apply();
            File.WriteAllBytes(path, texture.EncodeToPNG());
            Object.DestroyImmediate(texture);
        }

        private static void ConfigureSprite(string path, int width, int height)
        {
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null) return;
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.alphaIsTransparency = true;
            importer.filterMode = FilterMode.Bilinear;
            importer.spritePixelsPerUnit = 64;
            importer.maxTextureSize = Mathf.Max(width, height);
            importer.SaveAndReimport();
        }

        private static AnimatorController EnsureAnimatorController()
        {
            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(AnimatorPath);
            if (controller != null) return controller;
            controller = AnimatorController.CreateAnimatorControllerAtPath(AnimatorPath);
            controller.AddParameter("Speed", AnimatorControllerParameterType.Float);
            controller.AddParameter("VerticalSpeed", AnimatorControllerParameterType.Float);
            controller.AddParameter("IsGrounded", AnimatorControllerParameterType.Bool);
            controller.AddParameter("IsDashing", AnimatorControllerParameterType.Bool);
            var machine = controller.layers[0].stateMachine;
            var idle = machine.AddState("Idle", new Vector3(260, 60));
            var run = machine.AddState("Run", new Vector3(460, 60));
            var jump = machine.AddState("Jump", new Vector3(260, 200));
            var fall = machine.AddState("Fall", new Vector3(460, 200));
            var dash = machine.AddState("Dash", new Vector3(360, 340));
            machine.defaultState = idle;
            AddTransition(idle, run, AnimatorConditionMode.Greater, .05f, "Speed");
            AddTransition(run, idle, AnimatorConditionMode.Less, .05f, "Speed");
            AddGroundedVerticalTransition(idle, jump, AnimatorConditionMode.Greater, .05f);
            AddGroundedVerticalTransition(run, jump, AnimatorConditionMode.Greater, .05f);
            AddGroundedVerticalTransition(idle, fall, AnimatorConditionMode.Less, -.05f);
            AddGroundedVerticalTransition(run, fall, AnimatorConditionMode.Less, -.05f);
            AddTransition(jump, fall, AnimatorConditionMode.Less, 0, "VerticalSpeed");
            AddGroundedSpeedTransition(fall, idle, AnimatorConditionMode.Less, .05f);
            AddGroundedSpeedTransition(fall, run, AnimatorConditionMode.Greater, .05f);
            AddTransition(idle, dash, AnimatorConditionMode.If, 0, "IsDashing");
            AddTransition(run, dash, AnimatorConditionMode.If, 0, "IsDashing");
            AddTransition(jump, dash, AnimatorConditionMode.If, 0, "IsDashing");
            AddTransition(fall, dash, AnimatorConditionMode.If, 0, "IsDashing");
            AddTransition(dash, idle, AnimatorConditionMode.IfNot, 0, "IsDashing");
            return controller;
        }

        private static void AddTransition(AnimatorState from, AnimatorState to, AnimatorConditionMode mode, float threshold, string parameter)
        {
            var transition = from.AddTransition(to);
            transition.hasExitTime = false;
            transition.duration = 0.05f;
            transition.AddCondition(mode, threshold, parameter);
        }

        private static void AddGroundedVerticalTransition(AnimatorState from, AnimatorState to, AnimatorConditionMode mode, float threshold)
        {
            var transition = from.AddTransition(to);
            transition.hasExitTime = false;
            transition.duration = 0.05f;
            transition.AddCondition(AnimatorConditionMode.IfNot, 0, "IsGrounded");
            transition.AddCondition(mode, threshold, "VerticalSpeed");
        }

        private static void AddGroundedSpeedTransition(AnimatorState from, AnimatorState to, AnimatorConditionMode mode, float threshold)
        {
            var transition = from.AddTransition(to);
            transition.hasExitTime = false;
            transition.duration = 0.05f;
            transition.AddCondition(AnimatorConditionMode.If, 0, "IsGrounded");
            transition.AddCondition(mode, threshold, "Speed");
        }

        private static GameObject BuildCharacterPrefab(string characterName, CharacterId id, InputActionAsset input, AnimatorController animator, Sprite proxy, Color tint, float speed, float acceleration, float deceleration, float gravity, float jumpHeight, float dashSpeed, float dashDuration, float dashCooldown, bool receivesInput)
        {
            GameObject root = new GameObject(characterName);
            root.AddComponent<Rigidbody2D>();
            var capsule = root.AddComponent<CapsuleCollider2D>();
            capsule.direction = CapsuleDirection2D.Vertical;
            capsule.size = new Vector2(.72f, 1.4f);
            capsule.offset = new Vector2(0f, .7f);
            var identity = root.AddComponent<CharacterIdentity2D>();
            var motor = root.AddComponent<CharacterMotor2D>();
            root.AddComponent<CompanionFollower2D>();
            root.AddComponent<CharacterActiveIndicator>();

            var visual = new GameObject("CharacterVisualRoot");
            visual.transform.SetParent(root.transform, false);
            visual.transform.localPosition = new Vector3(0f, .72f, 0f);
            visual.transform.localScale = new Vector3(.9f, 1.15f, 1f);
            var renderer = visual.AddComponent<SpriteRenderer>();
            renderer.sprite = proxy;
            renderer.color = tint;
            renderer.sortingOrder = 2;
            var animatorComponent = visual.AddComponent<Animator>();
            animatorComponent.runtimeAnimatorController = animator;

            var anchor = new GameObject("AbilityAnchor");
            anchor.transform.SetParent(root.transform, false);
            anchor.transform.localPosition = new Vector3(0f, 1.2f, 0f);

            var soIdentity = new SerializedObject(identity);
            soIdentity.FindProperty("characterId").enumValueIndex = (int)id;
            soIdentity.FindProperty("abilityAnchor").objectReferenceValue = anchor.transform;
            soIdentity.ApplyModifiedPropertiesWithoutUndo();

            var soMotor = new SerializedObject(motor);
            soMotor.FindProperty("gameplayActions").objectReferenceValue = input;
            soMotor.FindProperty("receivesInput").boolValue = receivesInput;
            soMotor.FindProperty("maxSpeed").floatValue = speed;
            soMotor.FindProperty("acceleration").floatValue = acceleration;
            soMotor.FindProperty("deceleration").floatValue = deceleration;
            soMotor.FindProperty("gravityScale").floatValue = gravity;
            soMotor.FindProperty("maxFallSpeed").floatValue = 18f;
            soMotor.FindProperty("jumpHeight").floatValue = jumpHeight;
            soMotor.FindProperty("dashSpeed").floatValue = dashSpeed;
            soMotor.FindProperty("dashDuration").floatValue = dashDuration;
            soMotor.FindProperty("dashCooldown").floatValue = dashCooldown;
            soMotor.FindProperty("groundLayers").intValue = ~0;
            soMotor.FindProperty("visualRoot").objectReferenceValue = visual.transform;
            soMotor.FindProperty("animator").objectReferenceValue = animatorComponent;
            soMotor.ApplyModifiedPropertiesWithoutUndo();

            var prefab = PrefabUtility.SaveAsPrefabAsset(root, id == CharacterId.Cero ? CeroPrefabPath : KaelPrefabPath);
            Object.DestroyImmediate(root);
            return prefab;
        }

        private static void BuildTestScene(GameObject ceroPrefab, GameObject kaelPrefab, Sprite blockSprite)
        {
            Scene scene;
            bool closeWhenBuilt = false;
            var loadedScene = SceneManager.GetSceneByPath(ScenePath);
            if (loadedScene.IsValid() && loadedScene.isLoaded)
                scene = loadedScene;
            else if (File.Exists(ScenePath))
            {
                scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);
                closeWhenBuilt = true;
            }
            else
            {
                scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
                closeWhenBuilt = true;
            }

            var existing = GameObject.Find("[Movement Test] Generated Content");
            if (existing != null && existing.scene == scene) Object.DestroyImmediate(existing);
            var root = new GameObject("[Movement Test] Generated Content");
            SceneManager.MoveGameObjectToScene(root, scene);

            CreatePlatform(root.transform, "Floor - Ground and collision test", new Vector2(0f, -3.5f), new Vector2(24f, .7f), blockSprite, new Color(.13f, .25f, .28f));
            CreatePlatform(root.transform, "Platform 01 - Low jump", new Vector2(-5f, -1.65f), new Vector2(3.2f, .45f), blockSprite, new Color(.2f, .42f, .43f));
            CreatePlatform(root.transform, "Platform 02 - Mid jump", new Vector2(-.6f, -.15f), new Vector2(3.2f, .45f), blockSprite, new Color(.2f, .42f, .43f));
            CreatePlatform(root.transform, "Platform 03 - High jump", new Vector2(4.2f, 1.35f), new Vector2(3.2f, .45f), blockSprite, new Color(.2f, .42f, .43f));
            CreatePlatform(root.transform, "Platform 04 - Fall and land", new Vector2(8.8f, -1.2f), new Vector2(3.4f, .45f), blockSprite, new Color(.23f, .34f, .4f));

            var cero = (GameObject)PrefabUtility.InstantiatePrefab(ceroPrefab, scene);
            cero.transform.SetParent(root.transform, true);
            cero.name = "TEMP Cero Proxy (Input enabled in Inspector)";
            cero.transform.position = new Vector3(-8f, -3.1f, 0f);
            var kael = (GameObject)PrefabUtility.InstantiatePrefab(kaelPrefab, scene);
            kael.transform.SetParent(root.transform, true);
            kael.name = "TEMP Kael Proxy (Input disabled in Inspector)";
            kael.transform.position = new Vector3(-4.5f, -3.1f, 0f);

            var cameraObject = new GameObject("Main Camera - Static Movement Test");
            SceneManager.MoveGameObjectToScene(cameraObject, scene);
            cameraObject.transform.SetParent(root.transform, true);
            cameraObject.tag = "MainCamera";
            cameraObject.transform.position = new Vector3(0f, 0f, -10f);
            var camera = cameraObject.AddComponent<Camera>();
            camera.orthographic = true;
            camera.orthographicSize = 7.5f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(.012f, .035f, .052f, 1f);
            cameraObject.AddComponent<AudioListener>();

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ScenePath);
            if (closeWhenBuilt) EditorSceneManager.CloseScene(scene, true);
        }

        private static void CreatePlatform(Transform parent, string name, Vector2 position, Vector2 size, Sprite sprite, Color color)
        {
            var go = new GameObject("TEMP " + name);
            go.transform.SetParent(parent, false);
            go.transform.position = position;
            go.transform.localScale = new Vector3(size.x, size.y, 1f);
            var renderer = go.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.color = color;
            renderer.sortingOrder = 0;
            var collider = go.AddComponent<BoxCollider2D>();
            collider.size = Vector2.one;
        }

        private static void AddSceneToBuildSettings(string path)
        {
            var scenes = EditorBuildSettings.scenes;
            foreach (var scene in scenes)
                if (scene.path == path) return;
            var updated = new EditorBuildSettingsScene[scenes.Length + 1];
            scenes.CopyTo(updated, 0);
            updated[scenes.Length] = new EditorBuildSettingsScene(path, true);
            EditorBuildSettings.scenes = updated;
        }
    }
}
