using System;
using System.IO;
using InnerAbyss2D.Characters;
using InnerAbyss2D.Gameplay;
using InnerAbyss2D.UI;
using TMPro;
using Unity.Cinemachine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace InnerAbyss2D.Editor
{
    public static class Act1VerticalSlicePolisher
    {
        private const string Root = "Assets/_InnerAbyss2D/";
        private const string ActScenePath = Root + "Scenes/Gameplay/SC_Act1_Prototype.unity";
        private const string MenuScenePath = Root + "Scenes/Menus/SC_MainMenu.unity";
        private const string InputPath = Root + "Input/InnerAbyss2D.inputactions";
        private const string BackgroundPath = Root + "Art/Environments/Act1/Act1_CrimsonSea_Background.png";
        private const string DistantPath = Root + "Art/Environments/Act1/Act1_CrimsonSea_DistantLayer.png";
        private const string PlatformPath = Root + "Art/Environments/Act1/Act1_TissuePlatform.png";
        private const string SentinelSpritePath = Root + "Art/Enemies/Sentinel/CrimsonSentinel_Test.png";
        private const string SentinelPrefabPath = Root + "Prefabs/Enemies/PF_CrimsonSentinel.prefab";
        private const string CeroWeaponPath = Root + "Art/Weapons/Act1/Cero_SisterSword.png";
        private const string KaelWeaponPath = Root + "Art/Weapons/Act1/Kael_SisterSword.png";
        private const string Marker = "Library/InnerAbyss_Act1Polish.request";
        private static bool applying;
        private static bool requestFailed;

        [InitializeOnLoadMethod]
        private static void RegisterPolishRequestPoller()
        {
            EditorApplication.update -= PollPolishRequest;
            EditorApplication.update += PollPolishRequest;
        }

        private static void PollPolishRequest()
        {
            if (applying || requestFailed || !File.Exists(Marker) || EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling)
                return;
            applying = true;
            EditorApplication.delayCall += () =>
            {
                try
                {
                    Apply();
                    Debug.Log("Inner Abyss Act I vertical layout, environmental art, menu route and audio were integrated.");
                }
                catch (Exception exception)
                {
                    Debug.LogException(exception);
                    Debug.LogError("Act I polish did not finish; request marker was kept for retry.");
                    requestFailed = true;
                }
                finally { applying = false; }
            };
        }

        [MenuItem("Inner Abyss/Apply Act I Vertical Slice Polish")]
        public static void Apply()
        {
            if (TMP_Settings.instance == null || TMP_Settings.defaultFontAsset == null)
                throw new InvalidOperationException("TMP settings/default font missing. Import Window > TextMeshPro > Import TMP Essential Resources first.");

            PrepareSprite(BackgroundPath, false);
            PrepareSprite(DistantPath, false);
            PrepareSprite(PlatformPath, true);
            PrepareSprite(CeroWeaponPath, true, 100f, new Vector2(.045f, .5f));
            PrepareSprite(KaelWeaponPath, true, 100f, new Vector2(.045f, .5f));
            PrepareSprite(SentinelSpritePath, true, 512f, new Vector2(.5f, .035f));

            var detailed = AssetDatabase.LoadAssetAtPath<Sprite>(BackgroundPath);
            var distant = AssetDatabase.LoadAssetAtPath<Sprite>(DistantPath);
            var tissue = AssetDatabase.LoadAssetAtPath<Sprite>(PlatformPath);
            var ceroWeapon = AssetDatabase.LoadAssetAtPath<Sprite>(CeroWeaponPath);
            var kaelWeapon = AssetDatabase.LoadAssetAtPath<Sprite>(KaelWeaponPath);
            var sentinelSprite = AssetDatabase.LoadAssetAtPath<Sprite>(SentinelSpritePath);
            var actions = AssetDatabase.LoadAssetAtPath<UnityEngine.InputSystem.InputActionAsset>(InputPath);
            if (detailed == null || distant == null || tissue == null || ceroWeapon == null || kaelWeapon == null || sentinelSprite == null || actions == null)
                throw new InvalidOperationException("Act I art, character/enemy sprites or persistent InputActionAsset did not import.");

            IntegrateWeapon("Assets/_InnerAbyss2D/Prefabs/Characters/PF_Cero.prefab", ceroWeapon, new Color(.85f, 1f, .92f, 1f));
            IntegrateWeapon("Assets/_InnerAbyss2D/Prefabs/Characters/PF_Kael.prefab", kaelWeapon, new Color(1f, .9f, .9f, 1f));
            KeepWeaponVisibleInAttack("Assets/_InnerAbyss2D/Animations/Characters/Cero/Clips/Cero_Attack1.anim", true);
            KeepWeaponVisibleInAttack("Assets/_InnerAbyss2D/Animations/Characters/Kael/Clips/Kael_Attack1.anim", false);
            IntegrateSentinelSprite(SentinelPrefabPath, sentinelSprite);

            Scene act = GetOrOpenScene(ActScenePath);
            PolishActScene(act, detailed, distant, tissue, actions);
            EditorSceneManager.MarkSceneDirty(act);
            if (!EditorSceneManager.SaveScene(act)) throw new IOException("Could not save Act I prototype scene.");

            Scene menu = GetOrOpenScene(MenuScenePath);
            PolishMenuAudio(menu, actions);
            EditorSceneManager.MarkSceneDirty(menu);
            if (!EditorSceneManager.SaveScene(menu)) throw new IOException("Could not save the existing Main Menu scene.");
            if (menu.IsValid() && menu.isLoaded && menu.handle != act.handle)
            {
                SceneManager.SetActiveScene(act);
                EditorSceneManager.CloseScene(menu, true);
            }
            if (act.IsValid() && act.isLoaded) SceneManager.SetActiveScene(act);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            if (File.Exists(Marker)) File.Delete(Marker);
            requestFailed = false;
        }

        private static void PolishActScene(Scene scene, Sprite detailed, Sprite distant, Sprite tissue,
            UnityEngine.InputSystem.InputActionAsset actions)
        {
            var root = Find(scene, "Act I - Crimson Sea");
            if (root == null) throw new InvalidOperationException("SC_Act1_Prototype is missing its generated environment root.");
            var floor = Find(scene, "Act I Floor - Continuous safe route");
            if (floor == null) floor = Find(scene, "Zone 1 - Awakening membrane floor");
            if (floor == null) throw new InvalidOperationException("Act I start floor was not found.");
            var camera = FindComponent<Camera>(scene);
            var cine = FindComponent<CinemachineCamera>(scene);
            if (camera == null || cine == null) throw new InvalidOperationException("Act I camera/Cinemachine reference is missing.");

            // The original scene has four generated ledges. Reposition them to form a reachable climb.
            ConfigureExistingPlatform(scene, "Zone A - First rise", "Zone 1 - First membrane rise", 4.5f, -1.72f, 4.8f, tissue);
            ConfigureExistingPlatform(scene, "Zone B - Tissue ledge one", "Zone 2 - Conduct step 2", 8.7f, -.27f, 4.8f, tissue);
            ConfigureExistingPlatform(scene, "Zone B - Tissue ledge two", "Zone 2 - Conduct step 3", 12.9f, 1.18f, 4.8f, tissue);
            ConfigureExistingPlatform(scene, "Zone B - Return shelf", "Zone 2 - Conduct step 4", 17.1f, 2.63f, 4.8f, tissue);

            floor.name = "Zone 1 - Awakening membrane floor";
            floor.transform.position = new Vector3(3f, -3.5f, 0f);
            floor.transform.localScale = Vector3.one;
            PrepareSolidFloor(floor, tissue, 11f);

            var polish = Find(scene, "Act I Polish - Vertical Route and Visuals");
            if (polish != null) UnityEngine.Object.DestroyImmediate(polish);
            polish = new GameObject("Act I Polish - Vertical Route and Visuals");
            SceneManager.MoveGameObjectToScene(polish, scene);
            var route = new GameObject("Reachable drops and combat route");
            route.transform.SetParent(polish.transform, false);

            CreatePlatform(route.transform, tissue, "Zone 2 - Summit membrane", 21.3f, 4.08f, 4.8f, true);
            CreatePlatform(route.transform, tissue, "Zone 2 - Descent shelf A", 25.3f, 2.38f, 4.8f, true);
            CreatePlatform(route.transform, tissue, "Zone 2 - Descent shelf B", 29.2f, .55f, 4.8f, true);
            CreatePlatform(route.transform, tissue, "Zone 3 - Sentinel side ledge", 41.5f, -1.65f, 4.2f, true);

            ConfigureSolidPlatform(scene, "Zone C - Jumpable tissue obstacle", 44.1f, -2.92f, new Vector2(1.6f, .42f), tissue);
            ConfigureSolidPlatform(scene, "Zone C - Low cover", 47f, -2.93f, new Vector2(2.4f, .38f), tissue);

            var endFloor = Find(scene, "Zone 3 - Sentinel floor");
            if (endFloor == null)
            {
                endFloor = new GameObject("Zone 3 - Sentinel floor");
                endFloor.layer = LayerMask.NameToLayer("Ground");
                endFloor.transform.SetParent(route.transform, false);
                endFloor.AddComponent<BoxCollider2D>();
                endFloor.AddComponent<SpriteRenderer>();
            }
            endFloor.transform.position = new Vector3(39f, -3.5f, 0f);
            endFloor.transform.localScale = Vector3.one;
            PrepareSolidFloor(endFloor, tissue, 27f);

            var sample = Find(scene, "Biological Sample - collect");
            if (sample != null) sample.transform.position = new Vector3(21.35f, 4.75f, 0f);
            var marker = Find(scene, "Zone B - Membrane trace");
            if (marker != null) marker.transform.position = new Vector3(10f, .45f, 0f);
            var sentinel = Find(scene, "Sentinel - Crimson Guard");
            if (sentinel != null) sentinel.transform.position = new Vector3(38f, -3.15f, 0f);
            var exit = Find(scene, "Act I Exit - sealed aperture");
            if (exit != null) exit.transform.position = new Vector3(50f, -2.2f, 0f);

            ConfigureBoundary(scene, "Left boundary", new Vector2(-4f, 0f), new Vector2(.6f, 30f));
            ConfigureBoundary(scene, "Right boundary", new Vector2(54f, 0f), new Vector2(.6f, 30f));
            CreateOrMoveBoundary(route.transform, "Bottom safety boundary", new Vector2(24f, -13f), new Vector2(70f, 1f));

            camera.orthographic = true;
            camera.orthographicSize = 4.5f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(.018f, .075f, .09f, 1f);
            camera.enabled = true;
            var cameraTarget = FindComponent<CharacterCameraTarget2D>(scene);
            if (cameraTarget != null)
            {
                var identities = FindComponents<CharacterIdentity2D>(scene);
                foreach (var identity in identities)
                {
                    if (identity.Id != CharacterId.Cero) continue;
                    cameraTarget.transform.position = identity.transform.position + new Vector3(0f, .35f, 0f);
                    break;
                }
                cine.Follow = cameraTarget.transform;
            }
            var startCameraPosition = cameraTarget != null ? cameraTarget.transform.position : new Vector3(0f, -2f, 0f);
            cine.transform.position = new Vector3(startCameraPosition.x, startCameraPosition.y, -10f);
            camera.transform.position = new Vector3(startCameraPosition.x, startCameraPosition.y, -10f);
            ConfigureCinemachinePriority(cine);
            BuildPresentation(scene, polish.transform, detailed, distant, camera);
            BuildZoneGuidance(scene, polish.transform);
            InstallAudio(scene, actions);
            AddControlHint(scene);
            FixHudLayout(scene);
        }

        private static void IntegrateWeapon(string prefabPath, Sprite sprite, Color tint)
        {
            var root = PrefabUtility.LoadPrefabContents(prefabPath);
            try
            {
                var anchor = FindChild(root.transform, "VisualRoot/AnimatedArt/WeaponAnchor");
                if (anchor == null) anchor = FindChild(root.transform, "CharacterVisualRoot/AnimatedArt/WeaponAnchor");
                if (anchor == null) throw new InvalidOperationException("WeaponAnchor missing in " + prefabPath);
                var blade = anchor.Find("WeaponBlade");
                if (blade == null) throw new InvalidOperationException("WeaponBlade missing in " + prefabPath);
                var renderer = GetOrAddComponent<SpriteRenderer>(blade.gameObject);
                renderer.sprite = sprite;
                renderer.color = tint;
                renderer.sortingOrder = 5;
                anchor.localRotation = Quaternion.Euler(0f, 0f, -62f);
                anchor.localPosition = new Vector3(.22f, .16f, -.02f);
                // The import pivot is at the grip so the blade grows out from the character's hand.
                blade.localPosition = Vector3.zero;
                float length = 1.08f;
                float uniformScale = length / Mathf.Max(.001f, sprite.bounds.size.x);
                blade.localScale = Vector3.one * uniformScale;
                renderer.sortingOrder = 20;
                PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }

        private static void IntegrateSentinelSprite(string prefabPath, Sprite sprite)
        {
            var root = PrefabUtility.LoadPrefabContents(prefabPath);
            try
            {
                var visual = root.transform.Find("Visual");
                if (visual == null) throw new InvalidOperationException("Sentinel Visual child missing in " + prefabPath);
                var renderer = GetOrAddComponent<SpriteRenderer>(visual.gameObject);
                renderer.sprite = sprite;
                renderer.color = Color.white;
                renderer.sortingOrder = 4;
                float uniformScale = 1.42f / Mathf.Max(.001f, sprite.bounds.size.y);
                visual.localPosition = new Vector3(0f, .015f, -.02f);
                visual.localScale = Vector3.one * uniformScale;
                PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }

        private static void KeepWeaponVisibleInAttack(string clipPath, bool cero)
        {
            var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(clipPath);
            if (clip == null) throw new InvalidOperationException("Attack clip missing: " + clipPath);
            var binding = EditorCurveBinding.FloatCurve("WeaponAnchor/WeaponBlade", typeof(SpriteRenderer), "m_Color.a");
            float duration = cero ? .54f : .66f;
            var curve = new AnimationCurve(new Keyframe(0f, 1f), new Keyframe(duration, 1f));
            AnimationUtility.SetEditorCurve(clip, binding, curve);
            var swing = EditorCurveBinding.FloatCurve("WeaponAnchor", typeof(Transform), "localEulerAnglesRaw.z");
            var keys = cero
                ? new[] { new Keyframe(0f, -62f), new Keyframe(.12f, -105f), new Keyframe(.24f, 28f), new Keyframe(.36f, 58f), new Keyframe(.46f, 18f), new Keyframe(duration, -62f) }
                : new[] { new Keyframe(0f, -62f), new Keyframe(.16f, -112f), new Keyframe(.31f, 18f), new Keyframe(.44f, 52f), new Keyframe(.56f, 12f), new Keyframe(duration, -62f) };
            AnimationUtility.SetEditorCurve(clip, swing, new AnimationCurve(keys));
            EditorUtility.SetDirty(clip);
        }

        private static Transform FindChild(Transform root, string path)
        {
            var child = root.Find(path);
            return child;
        }

        private static void FixHudLayout(Scene scene)
        {
            var header = Find(scene, "HUD - Character and Objective");
            var title = Find(scene, "Act Title");
            var headerRect = header != null ? header.GetComponent<RectTransform>() : null;
            var titleRect = title != null ? title.GetComponent<RectTransform>() : null;
            if (headerRect != null)
            {
                headerRect.anchorMin = new Vector2(.025f, .83f);
                headerRect.anchorMax = new Vector2(.62f, .975f);
            }
            if (titleRect != null)
            {
                titleRect.anchorMin = new Vector2(.66f, .91f);
                titleRect.anchorMax = new Vector2(.975f, .985f);
            }
        }

        private static void ConfigureCinemachinePriority(CinemachineCamera cine)
        {
            var serialized = new SerializedObject(cine);
            var priority = serialized.FindProperty("Priority");
            if (priority != null)
            {
                var enabled = priority.FindPropertyRelative("Enabled");
                var value = priority.FindPropertyRelative("m_Value");
                if (enabled != null) enabled.boolValue = true;
                if (value != null) value.intValue = 100;
            }
            var lens = serialized.FindProperty("Lens");
            var orthoSize = lens != null ? lens.FindPropertyRelative("OrthographicSize") : null;
            if (orthoSize != null) orthoSize.floatValue = 4.5f;
            serialized.ApplyModifiedPropertiesWithoutUndo();

            var composer = cine.GetComponent<CinemachinePositionComposer>();
            if (composer != null)
            {
                var composerSerialized = new SerializedObject(composer);
                var centerOnActivate = composerSerialized.FindProperty("CenterOnActivate");
                if (centerOnActivate != null) centerOnActivate.boolValue = true;
                composerSerialized.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        private static void PrepareSolidFloor(GameObject floor, Sprite art, float width)
        {
            var collider = GetOrAddComponent<BoxCollider2D>(floor);
            collider.size = new Vector2(width, .7f);
            collider.offset = Vector2.zero;
            var effector = floor.GetComponent<PlatformEffector2D>();
            if (effector != null)
            {
                collider.usedByEffector = false;
                UnityEngine.Object.DestroyImmediate(effector);
            }
            var renderer = floor.GetComponent<SpriteRenderer>();
            if (renderer != null) renderer.enabled = false;
            var artObject = GetOrCreateChild(floor.transform, "Organic membrane surface");
            SetSprite(artObject, art, width, collider.size.y * .5f - GetAlphaTopOffset(art, width), 1);
        }

        private static void ConfigureExistingPlatform(Scene scene, string objectName, string newName, float x, float y, float width, Sprite art)
        {
            var platform = Find(scene, objectName);
            if (platform == null) platform = Find(scene, newName);
            if (platform == null) throw new InvalidOperationException("Expected generated ledge missing: " + objectName);
            platform.name = newName;
            platform.layer = LayerMask.NameToLayer("Ground");
            platform.transform.position = new Vector3(x, y, 0f);
            platform.transform.localScale = Vector3.one;
            var collider = GetOrAddComponent<BoxCollider2D>(platform);
            collider.offset = Vector2.zero;
            collider.size = new Vector2(width, .3f);
            ConfigureEffector(platform);
            collider.usedByEffector = true;
            var renderer = platform.GetComponent<SpriteRenderer>();
            if (renderer != null) renderer.enabled = false;
            var artObject = GetOrCreateChild(platform.transform, "Organic membrane surface");
            SetSprite(artObject, art, width, collider.size.y * .5f - GetAlphaTopOffset(art, width), 1);
        }

        private static void CreatePlatform(Transform parent, Sprite art, string name, float x, float y, float width, bool oneWay)
        {
            var platform = new GameObject(name);
            platform.layer = LayerMask.NameToLayer("Ground");
            platform.transform.SetParent(parent, false);
            platform.transform.position = new Vector3(x, y, 0f);
            var collider = platform.AddComponent<BoxCollider2D>();
            collider.size = new Vector2(width, .3f);
            if (oneWay) ConfigureEffector(platform);
            if (oneWay) collider.usedByEffector = true;
            var artObject = new GameObject("Organic membrane surface");
            artObject.transform.SetParent(platform.transform, false);
            SetSprite(artObject, art, width, collider.size.y * .5f - GetAlphaTopOffset(art, width), 1);
        }

        private static void ConfigureEffector(GameObject platform)
        {
            var effector = platform.GetComponent<PlatformEffector2D>();
            // UnityEngine.Object overloads == for destroyed/fake-null components; C# ?? does not.
            if (effector == null) effector = platform.AddComponent<PlatformEffector2D>();
            if (effector == null)
                throw new InvalidOperationException("Unity could not add PlatformEffector2D to " + platform.name);
            effector.useOneWay = true;
            effector.useSideFriction = false;
            effector.useSideBounce = false;
            effector.surfaceArc = 180f;
        }

        private static T GetOrAddComponent<T>(GameObject gameObject) where T : Component
        {
            var component = gameObject.GetComponent<T>();
            if (component == null) component = gameObject.AddComponent<T>();
            if (component == null)
                throw new InvalidOperationException("Unity could not add " + typeof(T).Name + " to " + gameObject.name);
            return component;
        }

        private static void ConfigureSolidPlatform(Scene scene, string name, float x, float y, Vector2 size, Sprite art)
        {
            var go = Find(scene, name);
            if (go == null) return;
            go.transform.position = new Vector3(x, y, 0f);
            go.transform.localScale = Vector3.one;
            var collider = go.GetComponent<BoxCollider2D>();
            var effector = go.GetComponent<PlatformEffector2D>();
            if (collider != null) { collider.size = size; collider.offset = Vector2.zero; }
            if (effector != null)
            {
                if (collider != null) collider.usedByEffector = false;
                UnityEngine.Object.DestroyImmediate(effector);
            }
            var renderer = go.GetComponent<SpriteRenderer>();
            if (renderer != null) renderer.enabled = false;
            var visual = GetOrCreateChild(go.transform, "Organic obstacle surface");
            SetSprite(visual, art, size.x, size.y * .5f - GetAlphaTopOffset(art, size.x), 1);
        }

        private static void BuildPresentation(Scene scene, Transform parent, Sprite detailed, Sprite distant, Camera camera)
        {
            foreach (var oldBackdrop in new[] { Find(scene, "Distant vessel silhouette"), Find(scene, "Pulsing tissue shelf") })
            {
                var oldRenderer = oldBackdrop != null ? oldBackdrop.GetComponent<SpriteRenderer>() : null;
                if (oldRenderer != null) oldRenderer.enabled = false;
            }
            var backgrounds = new GameObject("Parallax - Organic chamber layers");
            backgrounds.transform.SetParent(parent, false);
            CreateBackgroundLayer(backgrounds.transform, "Far vessels and cell walls", distant, camera, .18f,
                new Vector3(25f, .25f, 10f), 59f, 20f, new Color(.76f, .8f, .87f, 1f), -100);
            CreateBackgroundLayer(backgrounds.transform, "Mid membrane and bioluminescence", detailed, camera, .52f,
                new Vector3(25f, .25f, 9f), 59f, 20f, Color.white, -90);

            AddGlobalLight(parent, "Act I - Living tissue ambient light", new Color(.72f, .88f, 1f, 1f), 1.15f);

            CreateLabel(parent, "Zone 1 - Awakening", "01  ·  DESPERTAR", new Vector3(.1f, 1.8f, 0f));
            CreateLabel(parent, "Zone 2 - Crimson conduits", "02  ·  CONDUCTOS CARMESÍES", new Vector3(10f, 5.4f, 0f));
            CreateLabel(parent, "Zone 3 - Hostile territory", "03  ·  TERRITORIO HOSTIL", new Vector3(33f, -.7f, 0f));
            CreateLabel(parent, "Zone 4 - Exit", "04  ·  APERTURA", new Vector3(47f, .2f, 0f));

            AddPointLight(parent, "Jade cell glow - awakening", new Vector3(5f, 1f, 0f), new Color(.28f, 1f, .88f), .95f, 7f);
            AddPointLight(parent, "Crimson cell glow - summit", new Vector3(21f, 5.3f, 0f), new Color(1f, .38f, .45f), .9f, 6.5f);
            AddPointLight(parent, "Jade cell glow - descent", new Vector3(29f, 1.4f, 0f), new Color(.38f, 1f, .73f), .82f, 6.2f);
            AddPointLight(parent, "Crimson cell glow - sentinel", new Vector3(39f, -.3f, 0f), new Color(1f, .3f, .36f), 1f, 7f);
        }

        private static void CreateBackgroundLayer(Transform parent, string name, Sprite sprite, Camera camera, float factor,
            Vector3 position, float width, float height, Color color, int sortingOrder)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = position;
            float scale = Mathf.Max(width / sprite.bounds.size.x, height / sprite.bounds.size.y);
            go.transform.localScale = new Vector3(scale, scale, 1f);
            var renderer = go.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.color = color;
            renderer.sortingOrder = sortingOrder;
            go.AddComponent<ParallaxLayer2D>().Configure(camera, factor);
        }

        private static void CreateLabel(Transform parent, string name, string value, Vector3 position)
        {
            if (Find(parent.gameObject.scene, name) != null) return;
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = position;
            var text = go.AddComponent<TextMeshPro>();
            text.font = TMP_Settings.defaultFontAsset;
            text.text = value;
            text.fontSize = .48f;
            text.color = new Color(1f, .78f, .76f, .92f);
            text.alignment = TextAlignmentOptions.Left;
            var meshRenderer = go.GetComponent<MeshRenderer>();
            if (meshRenderer != null) meshRenderer.sortingOrder = 10;
        }

        private static void AddPointLight(Transform parent, string name, Vector3 position, Color color, float intensity, float radius)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = position;
            var light = go.AddComponent<Light2D>();
            light.lightType = Light2D.LightType.Point;
            light.color = color;
            light.intensity = intensity;
            light.pointLightOuterRadius = radius;
            light.pointLightInnerRadius = radius * .35f;
            light.falloffIntensity = .7f;
        }

        private static void AddGlobalLight(Transform parent, string name, Color color, float intensity)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var light = go.AddComponent<Light2D>();
            light.lightType = Light2D.LightType.Global;
            light.color = color;
            light.intensity = intensity;
        }

        private static void BuildZoneGuidance(Scene scene, Transform parent)
        {
            CreateZone(scene, parent, "Zone 1 trigger", new Vector2(0f, -1f), new Vector2(7f, 8f),
                "El Mar Carmesí se abre ante ustedes. A/D para avanzar, Espacio para saltar y Tab para alternar entre Cero y Kael.");
            CreateZone(scene, parent, "Zone 2 trigger", new Vector2(13f, 1.5f), new Vector2(23f, 13f),
                "Los conductos ascienden y descienden. S + Espacio permite atravesar las membranas semisólidas desde arriba.");
            CreateZone(scene, parent, "Zone 3 trigger", new Vector2(38f, -1f), new Vector2(18f, 9f),
                "El centinela protege la muestra. J o clic izquierdo ataca; espera a que termine su golpe para responder.");
            CreateZone(scene, parent, "Zone 4 trigger", new Vector2(49f, -1f), new Vector2(5f, 8f),
                "La apertura responde a la muestra y al centinela vencido.");
        }

        private static void CreateZone(Scene scene, Transform parent, string name, Vector2 position, Vector2 size, string message)
        {
            if (Find(scene, name) != null) return;
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = position;
            var collider = go.AddComponent<BoxCollider2D>();
            collider.isTrigger = true;
            collider.size = size;
            var zone = go.AddComponent<Act1ZoneIntro2D>();
            var serialized = new SerializedObject(zone);
            serialized.FindProperty("message").stringValue = message;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void InstallAudio(Scene scene, UnityEngine.InputSystem.InputActionAsset actions)
        {
            var go = Find(scene, "Act1 Game Systems");
            if (go == null) throw new InvalidOperationException("Act1 Game Systems was not found.");
            var audio = GetOrAddComponent<Act1ProceduralAudio2D>(go);
            var serialized = new SerializedObject(audio);
            serialized.FindProperty("actions").objectReferenceValue = actions;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void PolishMenuAudio(Scene scene, UnityEngine.InputSystem.InputActionAsset actions)
        {
            var controller = FindComponent<MainMenuController>(scene);
            if (controller == null) throw new InvalidOperationException("The existing main menu controller was not found; menu scene left without a rebuild.");
            var audio = GetOrAddComponent<Act1ProceduralAudio2D>(controller.gameObject);
            var serialized = new SerializedObject(audio);
            serialized.FindProperty("actions").objectReferenceValue = actions;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            foreach (var button in FindComponents<Button>(scene))
                if (button.GetComponent<MenuButtonAudioFeedback2D>() == null)
                    button.gameObject.AddComponent<MenuButtonAudioFeedback2D>();
        }

        private static void AddControlHint(Scene scene)
        {
            var hint = Find(scene, "Controls Hint");
            if (hint == null) return;
            var text = hint.GetComponent<TMP_Text>();
            if (text != null) text.text = "A / D MOVER     ESPACIO SALTAR     S + ESPACIO BAJAR     SHIFT DASH     TAB CAMBIAR     J ATACAR     E INTERACTUAR";
        }

        private static void SetSprite(GameObject go, Sprite sprite, float width, float yOffset, int sortingOrder)
        {
            go.transform.localScale = Vector3.one * (width / sprite.bounds.size.x);
            go.transform.localPosition = new Vector3(0f, yOffset, 0f);
            var renderer = GetOrAddComponent<SpriteRenderer>(go);
            renderer.sprite = sprite;
            renderer.color = Color.white;
            renderer.sortingOrder = sortingOrder;
        }

        private static float GetAlphaTopOffset(Sprite sprite, float desiredWidth)
        {
            // The generated tissue PNG's opaque silhouette begins at 28.7% of image height.
            float normalizedTopOffset = .213f * sprite.bounds.size.y;
            return normalizedTopOffset * (desiredWidth / sprite.bounds.size.x);
        }

        private static GameObject GetOrCreateChild(Transform parent, string name)
        {
            var child = parent.Find(name);
            if (child != null) return child.gameObject;
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            return go;
        }

        private static void ConfigureBoundary(Scene scene, string name, Vector2 position, Vector2 size)
        {
            var go = Find(scene, name);
            if (go == null)
            {
                go = new GameObject(name);
                go.AddComponent<BoxCollider2D>();
            }
            go.transform.position = position;
            var collider = go.GetComponent<BoxCollider2D>();
            if (collider != null) collider.size = size;
        }

        private static void CreateOrMoveBoundary(Transform parent, string name, Vector2 position, Vector2 size)
        {
            var existing = parent.Find(name);
            var go = existing != null ? existing.gameObject : new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = position;
            var collider = GetOrAddComponent<BoxCollider2D>(go);
            collider.size = size;
            collider.isTrigger = true;
        }

        private static void PrepareSprite(string path, bool alpha, float pixelsPerUnit = 100f, Vector2? customPivot = null)
        {
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null)
            {
                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
                importer = AssetImporter.GetAtPath(path) as TextureImporter;
            }
            if (importer == null) throw new InvalidOperationException("Texture importer unavailable for " + path);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = pixelsPerUnit;
            if (customPivot.HasValue)
            {
                var spriteSettings = new TextureImporterSettings();
                importer.ReadTextureSettings(spriteSettings);
                spriteSettings.spriteAlignment = (int)SpriteAlignment.Custom;
                spriteSettings.spritePivot = customPivot.Value;
                importer.SetTextureSettings(spriteSettings);
            }
            importer.filterMode = FilterMode.Bilinear;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.maxTextureSize = 4096;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = alpha;
            importer.SaveAndReimport();
        }

        private static Scene GetOrOpenScene(string path)
        {
            var scene = SceneManager.GetSceneByPath(path);
            if (scene.IsValid() && scene.isLoaded) return scene;
            return EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
        }

        private static GameObject Find(Scene scene, string name)
        {
            if (!scene.IsValid() || !scene.isLoaded) return null;
            foreach (var root in scene.GetRootGameObjects())
            {
                if (root.name == name) return root;
                foreach (var transform in root.GetComponentsInChildren<Transform>(true))
                    if (transform.name == name) return transform.gameObject;
            }
            return null;
        }

        private static T FindComponent<T>(Scene scene) where T : Component
        {
            if (!scene.IsValid() || !scene.isLoaded) return null;
            foreach (var root in scene.GetRootGameObjects())
            {
                var value = root.GetComponentInChildren<T>(true);
                if (value != null) return value;
            }
            return null;
        }

        private static T[] FindComponents<T>(Scene scene) where T : Component
        {
            var values = new System.Collections.Generic.List<T>();
            if (scene.IsValid() && scene.isLoaded)
                foreach (var root in scene.GetRootGameObjects()) values.AddRange(root.GetComponentsInChildren<T>(true));
            return values.ToArray();
        }
    }
}
