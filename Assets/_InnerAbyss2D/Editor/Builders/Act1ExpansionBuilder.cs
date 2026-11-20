using System;
using System.IO;
using InnerAbyss2D.Characters;
using InnerAbyss2D.Gameplay;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;

namespace InnerAbyss2D.Editor
{
    /// <summary>Idempotently extends the existing Act I prototype without rebuilding or replacing it.</summary>
    public static class Act1ExpansionBuilder
    {
        private const string Root = "Assets/_InnerAbyss2D/";
        private const string ScenePath = Root + "Scenes/Gameplay/SC_Act1_Prototype.unity";
        private const string InputPath = Root + "Input/InnerAbyss2D.inputactions";
        private const string TissuePath = Root + "Art/Environments/Act1/Act1_TissuePlatform.png";
        private const string FragmentSpritePath = Root + "Resources/Enemies/Waves/CorruptedFragment_Test.png";
        private const string TrackerSpritePath = Root + "Resources/Enemies/Waves/MacrophageTracker_Test.png";
        private const string SporeSpritePath = Root + "Resources/Enemies/Waves/SporeWisp_Test.png";
        private const string CeroPulsePath = Root + "Art/VFX/Powers/Cero_MutagenicPulse_Test.png";
        private const string KaelWardPath = Root + "Art/VFX/Powers/Kael_ProtectiveWard_Test.png";
        private const string ProjectileSpritePath = Root + "Art/Characters/TempMovement/TEMP_WhiteBlock.png";
        private const string Marker = "Library/InnerAbyss_Act1Expansion.request";
        private const string FragmentPrefabPath = Root + "Prefabs/Enemies/Waves/PF_CorruptedFragment.prefab";
        private const string TrackerPrefabPath = Root + "Prefabs/Enemies/Waves/PF_MacrophageTracker.prefab";
        private const string SporePrefabPath = Root + "Prefabs/Enemies/Waves/PF_SporeWisp.prefab";

        private static bool applying;
        private static bool requestFailed;

        [InitializeOnLoadMethod]
        private static void RegisterRequestPoller()
        {
            EditorApplication.update -= PollRequest;
            EditorApplication.update += PollRequest;
        }

        private static void PollRequest()
        {
            if (applying || requestFailed || !File.Exists(Marker) || EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling)
                return;
            applying = true;
            EditorApplication.delayCall += () =>
            {
                try
                {
                    Apply();
                    if (File.Exists(Marker)) File.Delete(Marker);
                    Debug.Log("Inner Abyss Act I expansion, combat waves, abilities and themed HUD were integrated.");
                }
                catch (Exception exception)
                {
                    Debug.LogException(exception);
                    Debug.LogError("Act I expansion did not finish; request marker was kept for retry.");
                    requestFailed = true;
                }
                finally { applying = false; }
            };
        }

        [MenuItem("Inner Abyss/Apply Act I Expansion (waves, powers, map and HUD)")]
        public static void Apply()
        {
            // Fail before touching prefabs or scenes when TMP's official resources are absent.
            // The exception stays visible in Console so the user can import the package resources.
            if (TMP_Settings.instance == null || TMP_Settings.defaultFontAsset == null)
                throw new InvalidOperationException("TextMeshPro resources are missing. In Unity use Window > TextMeshPro > Import TMP Essential Resources, wait for import, then run this builder again.");

            PrepareSprite(TissuePath, 100f, new Vector2(.5f, .5f), 4096);
            PrepareSprite(FragmentSpritePath, 512f, new Vector2(.5f, .08f));
            PrepareSprite(TrackerSpritePath, 512f, new Vector2(.5f, .5f));
            PrepareSprite(SporeSpritePath, 512f, new Vector2(.5f, .5f));
            PrepareSprite(CeroPulsePath, 512f, new Vector2(.5f, .5f));
            PrepareSprite(KaelWardPath, 512f, new Vector2(.5f, .5f));

            var actions = AssetDatabase.LoadAssetAtPath<InputActionAsset>(InputPath);
            var tissue = AssetDatabase.LoadAssetAtPath<Sprite>(TissuePath);
            var fragmentSprite = AssetDatabase.LoadAssetAtPath<Sprite>(FragmentSpritePath);
            var trackerSprite = AssetDatabase.LoadAssetAtPath<Sprite>(TrackerSpritePath);
            var sporeSprite = AssetDatabase.LoadAssetAtPath<Sprite>(SporeSpritePath);
            var ceroPulse = AssetDatabase.LoadAssetAtPath<Sprite>(CeroPulsePath);
            var kaelWard = AssetDatabase.LoadAssetAtPath<Sprite>(KaelWardPath);
            var projectileSprite = AssetDatabase.LoadAssetAtPath<Sprite>(ProjectileSpritePath);
            if (actions == null || tissue == null || fragmentSprite == null || trackerSprite == null || sporeSprite == null || ceroPulse == null || kaelWard == null || projectileSprite == null)
                throw new InvalidOperationException("An Act I expansion sprite or the persistent Gameplay/Ability input asset is missing.");

            EnsureFolder(Root + "Prefabs/Enemies/Waves");
            var fragmentPrefab = CreateEnemyPrefab(FragmentPrefabPath, "PF_CorruptedFragment", fragmentSprite, projectileSprite, WaveEnemyKind2D.CorruptedFragment, new Vector2(.9f, 1.15f), new Vector2(0f, .57f), 5, 1.2f, 1.35f);
            var trackerPrefab = CreateEnemyPrefab(TrackerPrefabPath, "PF_MacrophageTracker", trackerSprite, projectileSprite, WaveEnemyKind2D.MacrophageTracker, new Vector2(.95f, 1.35f), Vector2.zero, 7, 2.15f, 2.55f);
            var sporePrefab = CreateEnemyPrefab(SporePrefabPath, "PF_SporeWisp", sporeSprite, projectileSprite, WaveEnemyKind2D.SporeWisp, new Vector2(.72f, .72f), Vector2.zero, 4, 1.7f, 1.95f);

            ConfigurePlayerPower(Root + "Prefabs/Characters/PF_Cero.prefab", actions, ceroPulse, kaelWard);
            ConfigurePlayerPower(Root + "Prefabs/Characters/PF_Kael.prefab", actions, ceroPulse, kaelWard);

            Scene scene = GetOrOpenScene(ScenePath);
            if (!scene.IsValid() || !scene.isLoaded) throw new InvalidOperationException("SC_Act1_Prototype could not be opened.");
            ExpandLevel(scene, tissue, fragmentPrefab, trackerPrefab, sporePrefab, actions, ceroPulse, kaelWard);
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene)) throw new IOException("Could not save the expanded Act I scene.");
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
        }

        private static void PrepareSprite(string path, float pixelsPerUnit, Vector2 pivot, int maxTextureSize = 2048)
        {
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null) throw new InvalidOperationException("TextureImporter missing: " + path);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.filterMode = FilterMode.Bilinear;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.maxTextureSize = maxTextureSize;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.spriteAlignment = (int)SpriteAlignment.Custom;
            settings.spritePivot = pivot;
            settings.spritePixelsPerUnit = pixelsPerUnit;
            importer.SetTextureSettings(settings);
            importer.SaveAndReimport();
        }

        private static GameObject CreateEnemyPrefab(string path, string objectName, Sprite sprite, Sprite projectile,
            WaveEnemyKind2D kind, Vector2 colliderSize, Vector2 colliderOffset, int healthPoints, float visualHeight, float healthBarOffset)
        {
            bool existing = AssetDatabase.LoadAssetAtPath<GameObject>(path) != null;
            GameObject root = existing ? PrefabUtility.LoadPrefabContents(path) : new GameObject(objectName);
            try
            {
                root.name = objectName;
                var body = GetOrAdd<Rigidbody2D>(root);
                body.gravityScale = kind == WaveEnemyKind2D.CorruptedFragment ? 2.6f : 0f;
                body.freezeRotation = true;
                body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
                body.interpolation = RigidbodyInterpolation2D.Interpolate;
                var collider = GetOrAdd<CapsuleCollider2D>(root);
                collider.size = colliderSize;
                collider.offset = colliderOffset;
                collider.isTrigger = false;
                var health = GetOrAdd<CombatHealth2D>(root);
                SetEnum(health, "team", (int)CombatTeam2D.Hostile);
                SetInt(health, "maximumHealth", healthPoints);
                SetFloat(health, "invulnerabilitySeconds", .3f);
                var brain = GetOrAdd<WaveEnemy2D>(root);
                SetEnum(brain, "kind", (int)kind);
                SetObject(brain, "projectileSprite", projectile);
                SetFloat(brain, "detectRange", kind == WaveEnemyKind2D.SporeWisp ? 12f : 8f);
                var visual = root.transform.Find("Visual");
                if (visual == null)
                {
                    var visualObject = new GameObject("Visual");
                    visual = visualObject.transform;
                    visual.SetParent(root.transform, false);
                }
                visual.localPosition = kind == WaveEnemyKind2D.CorruptedFragment ? colliderOffset : Vector3.zero;
                float uniformScale = visualHeight / Mathf.Max(.01f, sprite.bounds.size.y);
                visual.localScale = Vector3.one * uniformScale;
                var renderer = GetOrAdd<SpriteRenderer>(visual.gameObject);
                renderer.sprite = sprite;
                renderer.color = Color.white;
                renderer.sortingOrder = 14;
                var bar = GetOrAdd<WorldHealthBar2D>(root);
                SetFloat(bar, "verticalOffset", healthBarOffset);
                PrefabUtility.SaveAsPrefabAsset(root, path);
                return AssetDatabase.LoadAssetAtPath<GameObject>(path);
            }
            finally
            {
                if (existing) PrefabUtility.UnloadPrefabContents(root);
                else UnityEngine.Object.DestroyImmediate(root);
            }
        }

        private static void ConfigurePlayerPower(string prefabPath, InputActionAsset actions, Sprite pulse, Sprite ward)
        {
            var root = PrefabUtility.LoadPrefabContents(prefabPath);
            try
            {
                var power = GetOrAdd<CharacterPower2D>(root);
                SetObject(power, "gameplayActions", actions);
                SetObject(power, "motor", root.GetComponent<CharacterMotor2D>());
                SetObject(power, "identity", root.GetComponent<CharacterIdentity2D>());
                SetObject(power, "ceroPulseSprite", pulse);
                SetObject(power, "kaelWardSprite", ward);
                SetFloat(power, "cooldown", 4f);
                SetFloat(power, "wardDuration", 1.35f);
                SetFloat(power, "pulseRadius", 2.65f);
                PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }

        private static void ExpandLevel(Scene scene, Sprite tissue, GameObject fragment, GameObject tracker, GameObject spore,
            InputActionAsset actions, Sprite ceroPulse, Sprite kaelWard)
        {
            var systems = Find(scene, "Act1 Game Systems");
            if (systems == null) throw new InvalidOperationException("Act1 Game Systems root is missing.");
            var switcher = FindComponent<CharacterSwitcher2D>(scene);
            if (switcher == null) throw new InvalidOperationException("CharacterSwitcher2D is missing from Act I.");

            var floor = Find(scene, "Zone 3 - Sentinel floor");
            if (floor == null) throw new InvalidOperationException("Zone 3 floor is missing.");
            floor.transform.position = new Vector3(56f, -3.5f, 0f);
            var floorCollider = floor.GetComponent<BoxCollider2D>();
            if (floorCollider == null) floorCollider = floor.AddComponent<BoxCollider2D>();
            float oldWidth = Mathf.Max(1f, floorCollider.size.x);
            floorCollider.size = new Vector2(61f, .7f);
            var floorArt = floor.transform.Find("Organic membrane surface");
            if (floorArt != null)
            {
                floorArt.localScale = new Vector3(floorArt.localScale.x * (61f / oldWidth), floorArt.localScale.y, floorArt.localScale.z);
                var renderer = floorArt.GetComponent<SpriteRenderer>();
                if (renderer != null) renderer.sprite = tissue;
            }

            var expansionRoot = Find(scene, "Act I Expansion - Upper tissue route and enemy waves");
            if (expansionRoot == null)
            {
                expansionRoot = new GameObject("Act I Expansion - Upper tissue route and enemy waves");
                SceneManager.MoveGameObjectToScene(expansionRoot, scene);
            }
            AddPlatform(expansionRoot.transform, tissue, "Zone 4 - Rising membrane 1", 53.5f, .05f, 4.4f);
            AddPlatform(expansionRoot.transform, tissue, "Zone 4 - Rising membrane 2", 57.3f, 1.5f, 4.2f);
            AddPlatform(expansionRoot.transform, tissue, "Zone 4 - Rising membrane 3", 61.1f, 2.95f, 4.2f);
            AddPlatform(expansionRoot.transform, tissue, "Zone 4 - Upper crossing", 64.9f, 4.4f, 4.3f);
            AddPlatform(expansionRoot.transform, tissue, "Zone 4 - Descending membrane 1", 68.7f, 2.95f, 4.3f);
            AddPlatform(expansionRoot.transform, tissue, "Zone 4 - Descending membrane 2", 72.5f, 1.5f, 4.3f);
            AddPlatform(expansionRoot.transform, tissue, "Zone 4 - Return shelf", 76.3f, .05f, 4.5f);

            ConfigureBoundary(scene, "Right boundary", new Vector2(90f, 0f), new Vector2(.6f, 44f));
            ConfigureBoundary(scene, "Bottom safety boundary", new Vector2(41f, -13f), new Vector2(100f, 1f));
            var exit = Find(scene, "Act I Exit - sealed aperture");
            if (exit != null) exit.transform.position = new Vector3(82f, -2.2f, 0f);
            var waveSpawners = GetOrAdd<EnemyWaveSpawner2D>(expansionRoot);
            ConfigureWaves(waveSpawners, switcher, fragment, tracker, spore);

            var deathObject = Find(scene, "Act I Death Zone - abyss fall");
            if (deathObject == null)
            {
                deathObject = new GameObject("Act I Death Zone - abyss fall");
                SceneManager.MoveGameObjectToScene(deathObject, scene);
            }
            deathObject.transform.position = new Vector3(41f, -9.85f, 0f);
            var deathCollider = GetOrAdd<BoxCollider2D>(deathObject);
            deathCollider.isTrigger = true;
            deathCollider.size = new Vector2(100f, 1.1f);
            GetOrAdd<FallDeathZone2D>(deathObject);

            BuildThemedHud(scene, switcher, systems.GetComponent<Act1GameFlow2D>(), actions, ceroPulse, kaelWard);
            var polish = Find(scene, "Act I Polish - Vertical Route and Visuals");
            if (polish != null)
            {
                foreach (var transform in polish.GetComponentsInChildren<Transform>(true))
                {
                    if (transform.name != "Far vessels and cell walls" && transform.name != "Mid membrane and bioluminescence") continue;
                    var renderer = transform.GetComponent<SpriteRenderer>();
                    if (renderer == null || renderer.sprite == null) continue;
                    transform.position = new Vector3(44f, .25f, transform.position.z);
                    float targetScale = Mathf.Max(92f / renderer.sprite.bounds.size.x, 25f / renderer.sprite.bounds.size.y);
                    transform.localScale = new Vector3(targetScale, targetScale, 1f);
                }
            }
        }

        private static void ConfigureWaves(EnemyWaveSpawner2D spawner, CharacterSwitcher2D switcher,
            GameObject fragment, GameObject tracker, GameObject spore)
        {
            var serialized = new SerializedObject(spawner);
            serialized.FindProperty("switcher").objectReferenceValue = switcher;
            var waves = serialized.FindProperty("waves");
            waves.arraySize = 4;
            ConfigureWave(waves.GetArrayElementAtIndex(0), 11.5f,
                new[] { (fragment, new Vector2(15.2f, 1.34f), 2, 1.2f) });
            ConfigureWave(waves.GetArrayElementAtIndex(1), 23.8f,
                new[] { (tracker, new Vector2(27f, 4.4f), 1, 1.2f), (fragment, new Vector2(29.2f, .85f), 2, 1.2f) });
            ConfigureWave(waves.GetArrayElementAtIndex(2), 39.5f,
                new[] { (spore, new Vector2(43.2f, 1.2f), 1, 1.2f), (tracker, new Vector2(47f, -2.2f), 1, 1.2f) });
            ConfigureWave(waves.GetArrayElementAtIndex(3), 63.5f,
                new[] { (fragment, new Vector2(68.5f, -3.15f), 2, 1.2f), (spore, new Vector2(74f, 3.1f), 1, 1.2f) });
            serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(spawner);
        }

        private static void ConfigureWave(SerializedProperty wave, float triggerX, (GameObject prefab, Vector2 position, int count, float spacing)[] entries)
        {
            wave.FindPropertyRelative("triggerX").floatValue = triggerX;
            var spawns = wave.FindPropertyRelative("spawns");
            spawns.arraySize = entries.Length;
            for (int i = 0; i < entries.Length; i++)
            {
                var item = spawns.GetArrayElementAtIndex(i);
                item.FindPropertyRelative("enemyPrefab").objectReferenceValue = entries[i].prefab;
                item.FindPropertyRelative("firstPosition").vector2Value = entries[i].position;
                item.FindPropertyRelative("count").intValue = entries[i].count;
                item.FindPropertyRelative("horizontalSpacing").floatValue = entries[i].spacing;
                item.FindPropertyRelative("spawnLeftToRight").boolValue = true;
            }
        }

        private static void BuildThemedHud(Scene scene, CharacterSwitcher2D switcher, Act1GameFlow2D flow,
            InputActionAsset actions, Sprite ceroPulse, Sprite kaelWard)
        {
            var hud = FindComponent<Act1Hud2D>(scene);
            var canvasObject = Find(scene, "Act1 Canvas");
            if (hud == null || canvasObject == null) throw new InvalidOperationException("Existing Act I HUD or Canvas is missing.");
            var header = Find(scene, "HUD - Character and Objective");
            if (header != null)
            {
                var image = header.GetComponent<Image>();
                if (image != null) image.color = new Color(.012f, .048f, .064f, .94f);
                var headerRect = header.GetComponent<RectTransform>();
                if (headerRect != null) { headerRect.anchorMin = new Vector2(.025f, .83f); headerRect.anchorMax = new Vector2(.62f, .98f); }
                var name = Find(scene, "Character name");
                var nameText = name != null ? name.GetComponent<TMP_Text>() : null;
                if (nameText != null) nameText.fontStyle = FontStyles.Bold;
                var nameRect = name != null ? name.GetComponent<RectTransform>() : null;
                if (nameRect != null) { nameRect.anchorMin = new Vector2(.04f, .4f); nameRect.anchorMax = new Vector2(.43f, .72f); }
                var brand = Find(scene, "INNER ABYSS - HUD wordmark");
                if (brand == null) brand = CreateText(header.transform, "INNER ABYSS - HUD wordmark", "INNER ABYSS  /  MAR CARMESÍ", new Vector2(.04f, .75f), new Vector2(.47f, .98f), 14f, new Color(.38f, .96f, .88f), TextAlignmentOptions.Left);

                var healthText = Find(scene, "Health text");
                if (healthText != null)
                {
                    var rect = healthText.GetComponent<RectTransform>();
                    if (rect != null) { rect.anchorMin = new Vector2(.04f, .04f); rect.anchorMax = new Vector2(.43f, .39f); }
                    var text = healthText.GetComponent<TMP_Text>();
                    if (text != null) text.color = new Color(1f, .76f, .82f);
                }
                var barBack = Find(scene, "Health bar background");
                if (barBack != null)
                {
                    var rect = barBack.GetComponent<RectTransform>();
                    if (rect != null) { rect.anchorMin = new Vector2(.44f, .08f); rect.anchorMax = new Vector2(.96f, .35f); }
                    var background = barBack.GetComponent<Image>();
                    if (background != null) background.color = new Color(.12f, .22f, .25f, 1f);
                }
                var objective = Find(scene, "Objective");
                var objectiveText = objective != null ? objective.GetComponent<TMP_Text>() : null;
                if (objectiveText != null) { objectiveText.color = new Color(.68f, 1f, .91f); objectiveText.fontStyle = FontStyles.Bold; }
            }

            var companion = Find(scene, "INNER ABYSS - Companion vitality");
            if (companion == null)
                companion = CreatePanel(canvasObject.transform, "INNER ABYSS - Companion vitality", new Vector2(.025f, .75f), new Vector2(.31f, .815f), new Color(.018f, .075f, .085f, .92f));
            EnsureText(companion.transform, "Companion identity", "VÍNCULO · COMPAÑERO", new Vector2(.06f, .56f), new Vector2(.94f, .96f), 13f, new Color(.48f, .96f, .86f), TextAlignmentOptions.Left);
            EnsureText(companion.transform, "Companion vitality text", "COMPAÑERO  6/6", new Vector2(.06f, .07f), new Vector2(.56f, .51f), 13f, Color.white, TextAlignmentOptions.Left);
            var companionBar = GetOrCreatePanel(companion.transform, "Companion vitality back", new Vector2(.58f, .16f), new Vector2(.94f, .43f), new Color(.08f, .16f, .18f, 1f));
            var companionFill = GetOrCreatePanel(companionBar.transform, "Companion vitality fill", Vector2.zero, Vector2.one, new Color(.27f, .91f, .69f));
            var companionFillImage = companionFill.GetComponent<Image>();
            companionFillImage.type = Image.Type.Filled; companionFillImage.fillMethod = Image.FillMethod.Horizontal; FillRect(companionFill.GetComponent<RectTransform>());
            SetObject(hud, "companionHealthLabel", Find(scene, "Companion vitality text").GetComponent<TMP_Text>());
            SetObject(hud, "companionHealthFill", Find(scene, "Companion vitality fill").GetComponent<Image>());

            var ability = Find(scene, "INNER ABYSS - Active power");
            if (ability == null)
                ability = CreatePanel(canvasObject.transform, "INNER ABYSS - Active power", new Vector2(.32f, .75f), new Vector2(.62f, .815f), new Color(.026f, .055f, .079f, .94f));
            var icon = GetOrCreatePanel(ability.transform, "Power sigil", new Vector2(.04f, .12f), new Vector2(.23f, .88f), Color.white);
            var iconImage = icon.GetComponent<Image>(); iconImage.sprite = ceroPulse; iconImage.preserveAspect = true;
            if (icon.GetComponent<HudPulseAnimation2D>() == null) icon.AddComponent<HudPulseAnimation2D>();
            EnsureText(ability.transform, "Active power label", "Q  ·  PULSO MUTAGÉNICO", new Vector2(.27f, .48f), new Vector2(.95f, .92f), 14f, new Color(.54f, 1f, .75f), TextAlignmentOptions.Left);
            var cooldownBack = GetOrCreatePanel(ability.transform, "Power cooldown back", new Vector2(.27f, .12f), new Vector2(.95f, .36f), new Color(.09f, .14f, .17f));
            var cooldownFill = GetOrCreatePanel(cooldownBack.transform, "Power cooldown fill", Vector2.zero, Vector2.one, new Color(.32f, .92f, .71f));
            var fillImage = cooldownFill.GetComponent<Image>(); fillImage.type = Image.Type.Filled; fillImage.fillMethod = Image.FillMethod.Horizontal; FillRect(cooldownFill.GetComponent<RectTransform>());
            SetObject(hud, "abilityLabel", Find(scene, "Active power label").GetComponent<TMP_Text>());
            SetObject(hud, "abilityFill", Find(scene, "Power cooldown fill").GetComponent<Image>());
            SetObject(hud, "abilityIcon", Find(scene, "Power sigil").GetComponent<Image>());
            SetObject(hud, "ceroAbilityIcon", ceroPulse);
            SetObject(hud, "kaelAbilityIcon", kaelWard);
            SetObject(hud, "switcher", switcher);

            var hint = Find(scene, "Controls Hint");
            var hintText = hint != null ? hint.GetComponent<TMP_Text>() : null;
            if (hintText != null) hintText.text = "A / D  MOVER      ESPACIO  SALTAR      SHIFT  DASH      TAB  CAMBIAR      Q  PODER      J  ESPADA      E  INTERACTUAR";
            var messagePanel = Find(scene, "Context Message Panel");
            var messageRect = messagePanel != null ? messagePanel.GetComponent<RectTransform>() : null;
            if (messageRect != null) { messageRect.anchorMin = new Vector2(.2f, .665f); messageRect.anchorMax = new Vector2(.8f, .735f); }
            if (flow != null)
            {
                SetObject(flow, "switcher", switcher);
                var defeatBodyObject = Find(scene, "Defeat Panel Body");
                if (defeatBodyObject != null) SetObject(flow, "defeatBody", defeatBodyObject.GetComponent<TMP_Text>());
            }
        }

        private static void AddPlatform(Transform parent, Sprite art, string name, float x, float y, float width)
        {
            var child = parent.Find(name);
            GameObject platform;
            if (child == null)
            {
                platform = new GameObject(name);
                platform.transform.SetParent(parent, false);
            }
            else platform = child.gameObject;
            platform.layer = LayerMask.NameToLayer("Ground");
            platform.transform.position = new Vector3(x, y, 0f);
            platform.transform.localScale = Vector3.one;
            var collider = GetOrAdd<BoxCollider2D>(platform);
            collider.size = new Vector2(width, .3f);
            collider.offset = Vector2.zero;
            var effector = GetOrAdd<PlatformEffector2D>(platform);
            effector.useOneWay = true;
            effector.useSideFriction = false;
            effector.useSideBounce = false;
            collider.usedByEffector = true;
            var visual = platform.transform.Find("Organic membrane surface");
            if (visual == null)
            {
                var visualObject = new GameObject("Organic membrane surface");
                visual = visualObject.transform;
                visual.SetParent(platform.transform, false);
            }
            float scale = width / Mathf.Max(.01f, art.bounds.size.x);
            visual.localScale = Vector3.one * scale;
            visual.localPosition = new Vector3(0f, .12f, 0f);
            var renderer = GetOrAdd<SpriteRenderer>(visual.gameObject);
            renderer.sprite = art;
            renderer.color = Color.white;
            renderer.sortingOrder = 2;
        }

        private static GameObject CreatePanel(Transform parent, string name, Vector2 anchorMin, Vector2 anchorMax, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            go.transform.SetParent(parent, false);
            var rect = go.GetComponent<RectTransform>();
            rect.anchorMin = anchorMin; rect.anchorMax = anchorMax; rect.offsetMin = Vector2.zero; rect.offsetMax = Vector2.zero;
            go.GetComponent<Image>().color = color;
            return go;
        }

        private static GameObject GetOrCreatePanel(Transform parent, string name, Vector2 anchorMin, Vector2 anchorMax, Color color)
        {
            var child = parent.Find(name);
            if (child != null)
            {
                var image = child.GetComponent<Image>();
                if (image == null) image = child.gameObject.AddComponent<Image>();
                image.color = color;
                var rect = child.GetComponent<RectTransform>();
                rect.anchorMin = anchorMin; rect.anchorMax = anchorMax; rect.offsetMin = Vector2.zero; rect.offsetMax = Vector2.zero;
                return child.gameObject;
            }
            return CreatePanel(parent, name, anchorMin, anchorMax, color);
        }

        private static GameObject EnsureText(Transform parent, string name, string value, Vector2 min, Vector2 max, float size, Color color, TextAlignmentOptions alignment)
        {
            var child = parent.Find(name);
            if (child == null) return CreateText(parent, name, value, min, max, size, color, alignment);
            var text = child.GetComponent<TMP_Text>();
            if (text == null) text = child.gameObject.AddComponent<TextMeshProUGUI>();
            text.text = value; text.font = TMP_Settings.defaultFontAsset; text.fontSize = size; text.color = color; text.alignment = alignment; text.raycastTarget = false;
            var rect = child.GetComponent<RectTransform>();
            rect.anchorMin = min; rect.anchorMax = max; rect.offsetMin = Vector2.zero; rect.offsetMax = Vector2.zero;
            return child.gameObject;
        }

        private static GameObject CreateText(Transform parent, string name, string value, Vector2 min, Vector2 max, float size, Color color, TextAlignmentOptions alignment)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
            go.transform.SetParent(parent, false);
            var rect = go.GetComponent<RectTransform>(); rect.anchorMin = min; rect.anchorMax = max; rect.offsetMin = Vector2.zero; rect.offsetMax = Vector2.zero;
            var text = go.GetComponent<TextMeshProUGUI>(); text.text = value; text.font = TMP_Settings.defaultFontAsset;
            if (text.font == null)
                throw new InvalidOperationException("TMP default font asset is missing while creating '" + name + "'. Import TMP Essential Resources and retry.");
            text.fontSize = size; text.color = color; text.alignment = alignment; text.raycastTarget = false;
            return go;
        }

        private static void FillRect(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one; rect.offsetMin = Vector2.zero; rect.offsetMax = Vector2.zero;
        }

        private static void ConfigureBoundary(Scene scene, string name, Vector2 position, Vector2 size)
        {
            var go = Find(scene, name);
            if (go == null) { go = new GameObject(name); SceneManager.MoveGameObjectToScene(go, scene); }
            go.transform.position = position;
            var collider = GetOrAdd<BoxCollider2D>(go); collider.size = size;
        }

        private static Scene GetOrOpenScene(string path)
        {
            var scene = SceneManager.GetSceneByPath(path);
            return scene.IsValid() && scene.isLoaded ? scene : EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
        }

        private static GameObject Find(Scene scene, string name)
        {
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
            foreach (var root in scene.GetRootGameObjects())
            {
                var component = root.GetComponentInChildren<T>(true);
                if (component != null) return component;
            }
            return null;
        }

        private static T GetOrAdd<T>(GameObject go) where T : Component
        {
            var component = go.GetComponent<T>();
            if (component == null) component = go.AddComponent<T>();
            return component;
        }

        private static void SetObject(UnityEngine.Object target, string property, UnityEngine.Object value)
        {
            var serialized = new SerializedObject(target);
            var field = serialized.FindProperty(property);
            if (field == null) throw new InvalidOperationException(target.GetType().Name + " does not have field " + property);
            field.objectReferenceValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(target);
        }

        private static void SetFloat(UnityEngine.Object target, string property, float value)
        {
            var serialized = new SerializedObject(target);
            var field = serialized.FindProperty(property);
            if (field == null) throw new InvalidOperationException(target.GetType().Name + " does not have field " + property);
            field.floatValue = value; serialized.ApplyModifiedPropertiesWithoutUndo(); EditorUtility.SetDirty(target);
        }

        private static void SetInt(UnityEngine.Object target, string property, int value)
        {
            var serialized = new SerializedObject(target);
            var field = serialized.FindProperty(property);
            if (field == null) throw new InvalidOperationException(target.GetType().Name + " does not have field " + property);
            field.intValue = value; serialized.ApplyModifiedPropertiesWithoutUndo(); EditorUtility.SetDirty(target);
        }

        private static void SetEnum(UnityEngine.Object target, string property, int value)
        {
            var serialized = new SerializedObject(target);
            var field = serialized.FindProperty(property);
            if (field == null) throw new InvalidOperationException(target.GetType().Name + " does not have field " + property);
            field.enumValueIndex = value; serialized.ApplyModifiedPropertiesWithoutUndo(); EditorUtility.SetDirty(target);
        }

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            int slash = path.LastIndexOf('/');
            string parent = path.Substring(0, slash);
            string name = path.Substring(slash + 1);
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, name);
        }
    }
}
