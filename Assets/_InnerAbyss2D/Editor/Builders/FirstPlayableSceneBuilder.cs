using System;
using System.IO;
using InnerAbyss2D.Characters;
using InnerAbyss2D.Gameplay;
using TMPro;
using Unity.Cinemachine;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace InnerAbyss2D.Editor
{
    public static class FirstPlayableSceneBuilder
    {
        private const string Root = "Assets/_InnerAbyss2D/";
        private const string SourceScene = Root + "Scenes/Gameplay/SC_CharacterMovement.unity";
        private const string OutputScene = Root + "Scenes/Gameplay/SC_Act1_Prototype.unity";
        private const string EnemyPrefab = Root + "Prefabs/Enemies/PF_CrimsonSentinel.prefab";
        private const string InputPath = Root + "Input/InnerAbyss2D.inputactions";
        private const string WhiteBlockPath = Root + "Art/Characters/TempMovement/TEMP_WhiteBlock.png";
        private const string Marker = "Library/InnerAbyss_FirstPlayableBuild.request";

        [InitializeOnLoadMethod]
        private static void RunRequestedBuild()
        {
            if (!File.Exists(Marker)) return;
            EditorApplication.delayCall += () =>
            {
                try
                {
                    Build();
                    File.Delete(Marker);
                    Debug.Log("Inner Abyss Act I prototype scene and Crimson Sentinel prefab were built successfully.");
                }
                catch (Exception exception)
                {
                    Debug.LogException(exception);
                    Debug.LogError("Act I prototype generation failed. The request marker was kept for retry.");
                }
            };
        }

        [MenuItem("Inner Abyss/Build Act I Playable Prototype")]
        public static void Build()
        {
            if (File.Exists(OutputScene) && !EditorUtility.DisplayDialog("Rebuild Act I prototype?", "This will regenerate SC_Act1_Prototype from SC_CharacterMovement. The existing prototype scene will be replaced.", "Rebuild", "Cancel"))
                return;
            EnsureTmpResources();
            var inputActions = AssetDatabase.LoadAssetAtPath<InputActionAsset>(InputPath);
            var block = AssetDatabase.LoadAssetAtPath<Sprite>(WhiteBlockPath);
            if (inputActions == null) throw new InvalidOperationException("InputActionAsset missing: " + InputPath);
            if (block == null) throw new InvalidOperationException("Temporary sprite missing: " + WhiteBlockPath);
            EnsurePlayerPrefab(Root + "Prefabs/Characters/PF_Cero.prefab", inputActions, 2, .34f);
            EnsurePlayerPrefab(Root + "Prefabs/Characters/PF_Kael.prefab", inputActions, 3, .52f);
            EnsureEnemyPrefab(block);

            var scene = EditorSceneManager.OpenScene(SourceScene, OpenSceneMode.Single);
            var generated = FindByName(scene, "[Movement Test] Generated Content");
            if (generated == null) throw new InvalidOperationException("Source movement scene has no generated-content root.");
            generated.name = "Act I - Crimson Sea";

            var mainCameraObject = FindByName(scene, "Main Camera - Static Movement Test");
            if (mainCameraObject != null) mainCameraObject.name = "Main Camera - Act I Prototype";
            var cameraTargetObject = FindByName(scene, "TEMP Camera Target");
            if (cameraTargetObject != null) cameraTargetObject.name = "Active Character Camera Target";

            var floor = FindByName(scene, "TEMP Floor - Ground and collision test");
            if (floor == null) throw new InvalidOperationException("Source movement scene has no floor.");
            floor.name = "Act I Floor - Continuous safe route";
            floor.transform.position = new Vector3(24f, -3.5f, 0f);
            floor.transform.localScale = new Vector3(56f, .7f, 1f);
            floor.GetComponent<SpriteRenderer>().color = new Color(.13f, .25f, .28f);

            RenameAndPlacePlatform(scene, "TEMP Platform 01 - Low jump", "Zone A - First rise", 6.2f, -2.2f, 3.2f);
            RenameAndPlacePlatform(scene, "TEMP Platform 02 - Mid jump", "Zone B - Tissue ledge one", 10.2f, -1.55f, 3.2f);
            RenameAndPlacePlatform(scene, "TEMP Platform 03 - High jump", "Zone B - Tissue ledge two", 14.5f, -.9f, 3.3f);
            RenameAndPlacePlatform(scene, "TEMP Platform 04 - Fall and land", "Zone B - Return shelf", 19.1f, -2.2f, 3.4f);

            var switcher = FindComponent<CharacterSwitcher2D>(scene);
            var cameraTarget = FindComponent<CharacterCameraTarget2D>(scene);
            var motors = FindComponents<CharacterMotor2D>(scene);
            CharacterMotor2D cero = null, kael = null;
            foreach (var motor in motors)
            {
                var identity = motor.GetComponent<CharacterIdentity2D>();
                if (identity == null) continue;
                if (identity.Id == CharacterId.Cero) cero = motor;
                else if (identity.Id == CharacterId.Kael) kael = motor;
            }
            if (switcher == null || cero == null || kael == null || cameraTarget == null)
                throw new InvalidOperationException("Movement scene is missing a character, switcher, or camera target reference.");
            cero.gameObject.name = "Cero";
            kael.gameObject.name = "Kael";

            var camera = FindComponent<Camera>(scene);
            var cinemachine = FindComponent<CinemachineCamera>(scene);
            if (camera == null || cinemachine == null) throw new InvalidOperationException("Cinemachine camera setup is missing.");
            camera.orthographic = true;
            camera.orthographicSize = 4.5f;
            cinemachine.Follow = cameraTarget.transform;

            var objectiveRoot = new GameObject("Act1 Game Systems");
            SceneManager.MoveGameObjectToScene(objectiveRoot, scene);
            var objectives = objectiveRoot.AddComponent<Act1ObjectiveController2D>();
            var flow = objectiveRoot.AddComponent<Act1GameFlow2D>();

            ConfigurePlayer(cero, inputActions, CombatTeam2D.Protagonists, 2, .34f);
            ConfigurePlayer(kael, inputActions, CombatTeam2D.Protagonists, 3, .52f);
            PlaceFeetAt(cero, .15f, -3.15f);
            PlaceFeetAt(kael, -.72f, -3.15f);

            var canvas = CreateCanvas(inputActions, scene);
            BuildHud(canvas, inputActions, switcher, objectives, flow);

            CreateBackdrop(generated.transform, block);
            CreatePlatform(generated.transform, block, "Zone C - Jumpable tissue obstacle", new Vector2(27.5f, -2.25f), new Vector2(1f, 1.8f), new Color(.37f, .16f, .26f), true);
            CreatePlatform(generated.transform, block, "Zone C - Low cover", new Vector2(31f, -2.8f), new Vector2(2.2f, .7f), new Color(.42f, .19f, .28f), true);

            CreateInteractable(generated.transform, block, "Zone B - Membrane trace", new Vector2(8.3f, -2.5f));
            CreateSample(generated.transform, block, objectives, new Vector2(22f, -2.45f));
            var enemy = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(EnemyPrefab), scene);
            enemy.name = "Sentinel - Crimson Guard";
            enemy.transform.position = new Vector3(36f, -3.15f, 0f);
            var sentinel = enemy.GetComponent<SentinelEnemy2D>();
            SetObjectReference(sentinel, "switcher", switcher);
            SetObjectReference(sentinel, "objectives", objectives);
            CreateExit(generated.transform, block, flow, new Vector2(47f, -2.2f));
            AddBoundary(generated.transform, "Left boundary", new Vector2(-4f, -1f), new Vector2(.6f, 8f));
            AddBoundary(generated.transform, "Right boundary", new Vector2(52f, -1f), new Vector2(.6f, 8f));

            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene, OutputScene)) throw new IOException("Could not save " + OutputScene);
            AddSceneToBuildSettings(OutputScene);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            EditorUtility.DisplayDialog("Act I Prototype", "SC_Act1_Prototype and PF_CrimsonSentinel are ready. Open the scene and press Play to test.", "OK");
        }

        private static void ConfigurePlayer(CharacterMotor2D motor, InputActionAsset actions, CombatTeam2D team, int damage, float cooldown)
        {
            SetObjectReference(motor, "animator", motor.transform.Find("VisualRoot")?.GetComponent<Animator>());
            var health = EnsureComponent<CombatHealth2D>(motor.gameObject);
            SetEnum(health, "team", (int)team);
            SetInt(health, "maximumHealth", 6);
            SetFloat(health, "invulnerabilitySeconds", .65f);

            var attack = EnsureComponent<MeleeAttack2D>(motor.gameObject);
            SetObjectReference(attack, "gameplayActions", actions);
            SetObjectReference(attack, "motor", motor);
            SetObjectReference(attack, "animator", motor.transform.Find("VisualRoot")?.GetComponent<Animator>());
            SetInt(attack, "damage", damage);
            SetFloat(attack, "cooldown", cooldown);

            var interaction = EnsureComponent<CharacterInteraction2D>(motor.gameObject);
            SetObjectReference(interaction, "gameplayActions", actions);
            SetObjectReference(interaction, "motor", motor);
        }

        private static void EnsurePlayerPrefab(string path, InputActionAsset actions, int damage, float cooldown)
        {
            var root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                var motor = root.GetComponent<CharacterMotor2D>();
                if (motor == null) throw new InvalidOperationException(path + " has no CharacterMotor2D.");
                var visual = root.transform.Find("VisualRoot") ?? root.transform.Find("CharacterVisualRoot");
                var animator = visual != null ? visual.GetComponent<Animator>() : null;
                var health = EnsureComponent<CombatHealth2D>(root);
                SetEnum(health, "team", (int)CombatTeam2D.Protagonists);
                SetInt(health, "maximumHealth", 6);
                SetFloat(health, "invulnerabilitySeconds", .65f);
                var attack = EnsureComponent<MeleeAttack2D>(root);
                SetObjectReference(attack, "gameplayActions", actions);
                SetObjectReference(attack, "motor", motor);
                SetObjectReference(attack, "animator", animator);
                SetInt(attack, "damage", damage);
                SetFloat(attack, "cooldown", cooldown);
                var interaction = EnsureComponent<CharacterInteraction2D>(root);
                SetObjectReference(interaction, "gameplayActions", actions);
                SetObjectReference(interaction, "motor", motor);
                PrefabUtility.SaveAsPrefabAsset(root, path);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private static void PlaceFeetAt(CharacterMotor2D motor, float x, float groundTop)
        {
            var collider = motor.GetComponent<Collider2D>();
            float bottomOffset = collider != null ? collider.bounds.min.y - motor.transform.position.y : 0f;
            motor.transform.position = new Vector3(x, groundTop - bottomOffset, 0f);
        }

        private static void BuildHud(Canvas canvas, InputActionAsset inputActions, CharacterSwitcher2D switcher, Act1ObjectiveController2D objectives, Act1GameFlow2D flow)
        {
            var hudObject = new GameObject("Act1 HUD");
            hudObject.transform.SetParent(canvas.transform, false);
            var hud = hudObject.AddComponent<Act1Hud2D>();

            var topPanel = MakePanel(canvas.transform, "HUD - Character and Objective", new Vector2(.025f, .83f), new Vector2(.48f, .975f), new Color(.015f, .055f, .075f, .86f));
            var name = MakeText(topPanel.transform, "Character name", "CERO", new Vector2(.04f, .5f), new Vector2(.3f, .96f), 24, Color.white, TextAlignmentOptions.Left);
            var healthText = MakeText(topPanel.transform, "Health text", "SALUD  6/6", new Vector2(.04f, .08f), new Vector2(.52f, .5f), 18, new Color(.95f, .78f, .8f), TextAlignmentOptions.Left);
            var barBack = MakePanel(topPanel.transform, "Health bar background", new Vector2(.54f, .2f), new Vector2(.96f, .42f), new Color(.12f, .16f, .19f, 1f));
            var fill = MakeImage(barBack.transform, "Health fill", new Color(.83f, .13f, .24f));
            fill.type = Image.Type.Filled;
            fill.fillMethod = Image.FillMethod.Horizontal;
            fill.fillOrigin = (int)Image.OriginHorizontal.Left;
            FillRect(fill.rectTransform);
            var objectiveText = MakeText(topPanel.transform, "Objective", "Encuentra la muestra biológica", new Vector2(.53f, .56f), new Vector2(.97f, .95f), 19, new Color(.78f, .94f, .95f), TextAlignmentOptions.Right);

            var titlePanel = MakePanel(canvas.transform, "Act Title", new Vector2(.34f, .91f), new Vector2(.66f, .985f), new Color(.015f, .055f, .075f, .78f));
            MakeText(titlePanel.transform, "Act Title Text", "ACTO I · MAR CARMESÍ", new Vector2(.02f, .05f), new Vector2(.98f, .95f), 18, new Color(1f, .75f, .78f), TextAlignmentOptions.Center);

            var hint = MakeText(canvas.transform, "Controls Hint", "A / D MOVER     ESPACIO SALTAR     SHIFT DASH     TAB CAMBIAR     J ATACAR     E INTERACTUAR", new Vector2(.06f, .015f), new Vector2(.94f, .075f), 16, new Color(.83f, .91f, .92f), TextAlignmentOptions.Center);
            var messagePanel = MakePanel(canvas.transform, "Context Message Panel", new Vector2(.2f, .73f), new Vector2(.8f, .83f), new Color(.02f, .07f, .09f, .88f));
            var message = MakeText(messagePanel.transform, "Context Message", string.Empty, new Vector2(.025f, .08f), new Vector2(.975f, .92f), 19, Color.white, TextAlignmentOptions.Center);

            var victory = CreateEndPanel(canvas.transform, "Victory Panel", "TRAMO COMPLETADO", "", "Jugar de nuevo", "Volver al menú", flow, true);
            var defeat = CreateEndPanel(canvas.transform, "Defeat Panel", "EL RASTRO SE INTERRUMPE", "Cero y Kael cayeron. Reagrúpate e inténtalo otra vez.", "Reintentar", "Volver al menú", flow, false);

            SetObjectReference(hud, "switcher", switcher);
            SetObjectReference(hud, "objectives", objectives);
            SetObjectReference(hud, "characterLabel", name);
            SetObjectReference(hud, "healthLabel", healthText);
            SetObjectReference(hud, "healthFill", fill);
            SetObjectReference(hud, "objectiveLabel", objectiveText);
            SetObjectReference(hud, "hintLabel", hint);
            SetObjectReference(hud, "messageLabel", message);
            SetObjectReference(flow, "switcher", switcher);
            SetObjectReference(flow, "objectives", objectives);
            SetObjectReference(flow, "victoryPanel", victory.panel);
            SetObjectReference(flow, "defeatPanel", defeat.panel);
            SetObjectReference(flow, "victoryBody", victory.body);
            foreach (var interaction in FindComponents<CharacterInteraction2D>(SceneManager.GetActiveScene()))
                SetObjectReference(interaction, "hud", hud);
        }

        private static (GameObject panel, TMP_Text body) CreateEndPanel(Transform parent, string objectName, string title, string bodyText, string primaryText, string secondaryText, Act1GameFlow2D flow, bool victory)
        {
            var panel = MakePanel(parent, objectName, new Vector2(.25f, .22f), new Vector2(.75f, .78f), new Color(.012f, .035f, .052f, .97f));
            MakeText(panel.transform, objectName + " Title", title, new Vector2(.06f, .73f), new Vector2(.94f, .93f), 32, new Color(1f, .73f, .78f), TextAlignmentOptions.Center);
            var body = MakeText(panel.transform, objectName + " Body", bodyText, new Vector2(.08f, .47f), new Vector2(.92f, .7f), 19, Color.white, TextAlignmentOptions.Center);
            var primary = MakeButton(panel.transform, primaryText, new Vector2(.16f, .15f), new Vector2(.48f, .38f));
            var secondary = MakeButton(panel.transform, secondaryText, new Vector2(.52f, .15f), new Vector2(.84f, .38f));
            UnityEventTools.AddPersistentListener(primary.onClick, flow.RestartLevel);
            UnityEventTools.AddPersistentListener(secondary.onClick, flow.ReturnToMenu);
            panel.SetActive(true);
            return (panel, body);
        }

        private static Canvas CreateCanvas(InputActionAsset inputActions, Scene scene)
        {
            var canvasObject = new GameObject("Act1 Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            SceneManager.MoveGameObjectToScene(canvasObject, scene);
            var canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = .5f;

            var eventSystemObject = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            SceneManager.MoveGameObjectToScene(eventSystemObject, scene);
            var module = eventSystemObject.GetComponent<InputSystemUIInputModule>();
            module.actionsAsset = inputActions;
            module.point = LoadUIReference("UI_Point");
            module.move = LoadUIReference("UI_Navigate");
            module.submit = LoadUIReference("UI_Submit");
            module.cancel = LoadUIReference("UI_Cancel");
            module.leftClick = LoadUIReference("UI_Click");
            module.rightClick = LoadUIReference("UI_RightClick");
            module.middleClick = LoadUIReference("UI_MiddleClick");
            module.scrollWheel = LoadUIReference("UI_ScrollWheel");
            module.trackedDevicePosition = LoadUIReference("UI_TrackedDevicePosition");
            module.trackedDeviceOrientation = LoadUIReference("UI_TrackedDeviceOrientation");
            return canvas;
        }

        private static InputActionReference LoadUIReference(string name)
        {
            var reference = AssetDatabase.LoadAssetAtPath<InputActionReference>(Root + "Input/UIReferences/" + name + ".asset");
            if (reference == null) throw new InvalidOperationException("Persistent UI InputActionReference is missing: " + name);
            return reference;
        }

        private static GameObject MakePanel(Transform parent, string name, Vector2 min, Vector2 max, Color color)
        {
            var image = MakeImage(parent, name, color);
            image.raycastTarget = false;
            SetAnchors(image.rectTransform, min, max);
            return image.gameObject;
        }

        private static TMP_Text MakeText(Transform parent, string name, string value, Vector2 min, Vector2 max, float size, Color color, TextAlignmentOptions alignment)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
            go.transform.SetParent(parent, false);
            var rect = go.GetComponent<RectTransform>();
            SetAnchors(rect, min, max);
            var text = go.GetComponent<TextMeshProUGUI>();
            text.text = value;
            text.font = TMP_Settings.defaultFontAsset;
            text.fontSize = size;
            text.color = color;
            text.alignment = alignment;
            text.raycastTarget = false;
            return text;
        }

        private static Image MakeImage(Transform parent, string name, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            go.transform.SetParent(parent, false);
            var image = go.GetComponent<Image>();
            image.color = color;
            return image;
        }

        private static Button MakeButton(Transform parent, string label, Vector2 min, Vector2 max)
        {
            var image = MakeImage(parent, "Button - " + label, new Color(.28f, .08f, .14f, 1f));
            SetAnchors(image.rectTransform, min, max);
            var button = image.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            var text = MakeText(image.transform, "Label", label, new Vector2(.03f, .04f), new Vector2(.97f, .96f), 19, Color.white, TextAlignmentOptions.Center);
            text.raycastTarget = false;
            return button;
        }

        private static void SetAnchors(RectTransform rect, Vector2 min, Vector2 max)
        {
            rect.anchorMin = min;
            rect.anchorMax = max;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }

        private static void FillRect(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }

        private static void CreateBackdrop(Transform parent, Sprite sprite)
        {
            CreateDecor(parent, sprite, "Distant vessel silhouette", new Vector3(14f, 1.5f, 5f), new Vector2(50f, 5f), new Color(.04f, .11f, .14f, .8f));
            CreateDecor(parent, sprite, "Pulsing tissue shelf", new Vector3(34f, 2.3f, 4.5f), new Vector2(18f, 1.2f), new Color(.15f, .045f, .075f, .7f));
        }

        private static void CreateDecor(Transform parent, Sprite sprite, string name, Vector3 position, Vector2 size, Color color)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = position;
            go.transform.localScale = new Vector3(size.x, size.y, 1f);
            var renderer = go.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.color = color;
            renderer.sortingOrder = -10;
        }

        private static void CreatePlatform(Transform parent, Sprite sprite, string name, Vector2 position, Vector2 size, Color color, bool collider)
        {
            var go = new GameObject(name);
            go.layer = LayerMask.NameToLayer("Ground");
            go.transform.SetParent(parent, false);
            go.transform.position = position;
            go.transform.localScale = new Vector3(size.x, size.y, 1f);
            var renderer = go.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.color = color;
            renderer.sortingOrder = 0;
            if (collider) go.AddComponent<BoxCollider2D>();
        }

        private static void CreateInteractable(Transform parent, Sprite sprite, string name, Vector2 position)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = position;
            var visual = new GameObject("Membrane marker");
            visual.transform.SetParent(go.transform, false);
            visual.transform.localScale = new Vector3(.55f, .9f, 1f);
            var renderer = visual.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.color = new Color(.3f, .64f, .67f, 1f);
            renderer.sortingOrder = 1;
            var trigger = go.AddComponent<CircleCollider2D>();
            trigger.isTrigger = true;
            trigger.radius = 1.35f;
            var interactable = go.AddComponent<InteractableMessage2D>();
            SetString(interactable, "message", "El tejido aún recuerda el ritmo de su antigua conexión. Una marca carmesí apunta hacia el interior.");
            var triggerOther = new GameObject("Interaction range");
            triggerOther.transform.SetParent(go.transform, false);
            var range = triggerOther.AddComponent<CircleCollider2D>();
            range.isTrigger = true;
            range.radius = 1.25f;
        }

        private static void CreateSample(Transform parent, Sprite sprite, Act1ObjectiveController2D objectives, Vector2 position)
        {
            var go = new GameObject("Biological Sample - collect");
            go.transform.SetParent(parent, false);
            go.transform.position = position;
            var visual = new GameObject("Sample crystal");
            visual.transform.SetParent(go.transform, false);
            visual.transform.localScale = new Vector3(.48f, .72f, 1f);
            visual.transform.localRotation = Quaternion.Euler(0, 0, 45f);
            var renderer = visual.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.color = new Color(.95f, .32f, .42f);
            renderer.sortingOrder = 2;
            var collider = go.AddComponent<CircleCollider2D>();
            collider.isTrigger = true;
            collider.radius = .48f;
            var sample = go.AddComponent<BiologicalSamplePickup2D>();
            SetObjectReference(sample, "objectives", objectives);
        }

        private static void CreateExit(Transform parent, Sprite sprite, Act1GameFlow2D flow, Vector2 position)
        {
            var go = new GameObject("Act I Exit - sealed aperture");
            go.transform.SetParent(parent, false);
            go.transform.position = position;
            var visual = new GameObject("Aperture");
            visual.transform.SetParent(go.transform, false);
            visual.transform.localPosition = new Vector3(0f, .85f, 0f);
            visual.transform.localScale = new Vector3(1.1f, 2.2f, 1f);
            var renderer = visual.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.color = new Color(.62f, .22f, .3f, .8f);
            renderer.sortingOrder = 1;
            var trigger = go.AddComponent<BoxCollider2D>();
            trigger.isTrigger = true;
            trigger.size = new Vector2(1.4f, 2.5f);
            var exit = go.AddComponent<Act1Exit2D>();
            SetObjectReference(exit, "gameFlow", flow);
        }

        private static void AddBoundary(Transform parent, string name, Vector2 position, Vector2 size)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = position;
            go.AddComponent<BoxCollider2D>().size = size;
        }

        private static void EnsureEnemyPrefab(Sprite sprite)
        {
            if (!AssetDatabase.IsValidFolder(Root + "Prefabs/Enemies")) AssetDatabase.CreateFolder(Root + "Prefabs", "Enemies");
            var existing = AssetDatabase.LoadAssetAtPath<GameObject>(EnemyPrefab);
            if (existing != null) return;
            var enemy = new GameObject("PF_CrimsonSentinel");
            var visual = new GameObject("Visual");
            visual.transform.SetParent(enemy.transform, false);
            visual.transform.localPosition = new Vector3(0f, .62f, 0f);
            visual.transform.localScale = new Vector3(.95f, 1.25f, 1f);
            var renderer = visual.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.color = new Color(.64f, .12f, .2f);
            renderer.sortingOrder = 3;
            var body = enemy.AddComponent<Rigidbody2D>();
            body.gravityScale = 2.5f;
            body.freezeRotation = true;
            body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            var collider = enemy.AddComponent<CapsuleCollider2D>();
            collider.size = new Vector2(.85f, 1.25f);
            collider.offset = new Vector2(0f, .625f);
            var health = enemy.AddComponent<CombatHealth2D>();
            SetEnum(health, "team", (int)CombatTeam2D.Hostile);
            SetInt(health, "maximumHealth", 7);
            var brain = enemy.AddComponent<SentinelEnemy2D>();
            SetFloat(brain, "patrolDistance", 2.1f);
            SetFloat(brain, "patrolSpeed", 1.1f);
            SetFloat(brain, "chaseRange", 7f);
            SetFloat(brain, "attackRange", 1.25f);
            SetFloat(brain, "chaseSpeed", 2.2f);
            SetInt(brain, "contactDamage", 1);
            SetFloat(brain, "attackCooldown", 1.1f);
            PrefabUtility.SaveAsPrefabAsset(enemy, EnemyPrefab);
            UnityEngine.Object.DestroyImmediate(enemy);
        }

        private static void EnsureTmpResources()
        {
            if (TMP_Settings.instance == null || TMP_Settings.defaultFontAsset == null)
                throw new InvalidOperationException("TextMeshPro resources or the default font are missing. Use Window > TextMeshPro > Import TMP Essential Resources, then run the Act I builder again.");
        }

        private static void RenameAndPlacePlatform(Scene scene, string original, string name, float x, float y, float width)
        {
            var go = FindByName(scene, original);
            if (go == null) throw new InvalidOperationException("Source platform missing: " + original);
            go.name = name;
            go.transform.position = new Vector3(x, y, 0f);
            go.transform.localScale = new Vector3(width, .45f, 1f);
            var renderer = go.GetComponent<SpriteRenderer>();
            if (renderer != null) renderer.color = new Color(.18f + (x % 3f) * .025f, .31f, .34f, 1f);
        }

        private static GameObject FindByName(Scene scene, string name)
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

        private static T[] FindComponents<T>(Scene scene) where T : Component
        {
            var result = new System.Collections.Generic.List<T>();
            foreach (var root in scene.GetRootGameObjects()) result.AddRange(root.GetComponentsInChildren<T>(true));
            return result.ToArray();
        }

        private static T EnsureComponent<T>(GameObject go) where T : Component
        {
            var component = go.GetComponent<T>();
            return component != null ? component : go.AddComponent<T>();
        }

        private static void SetObjectReference(UnityEngine.Object target, string property, UnityEngine.Object value)
        {
            if (target == null) return;
            var serialized = new SerializedObject(target);
            var field = serialized.FindProperty(property);
            if (field == null) throw new InvalidOperationException(target.GetType().Name + " is missing serialized field " + property);
            field.objectReferenceValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            if (PrefabUtility.IsPartOfPrefabInstance(target)) PrefabUtility.RecordPrefabInstancePropertyModifications(target);
            EditorUtility.SetDirty(target);
        }

        private static void SetString(UnityEngine.Object target, string property, string value)
        {
            var serialized = new SerializedObject(target);
            serialized.FindProperty(property).stringValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            if (PrefabUtility.IsPartOfPrefabInstance(target)) PrefabUtility.RecordPrefabInstancePropertyModifications(target);
            EditorUtility.SetDirty(target);
        }

        private static void SetFloat(UnityEngine.Object target, string property, float value)
        {
            var serialized = new SerializedObject(target);
            serialized.FindProperty(property).floatValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            if (PrefabUtility.IsPartOfPrefabInstance(target)) PrefabUtility.RecordPrefabInstancePropertyModifications(target);
            EditorUtility.SetDirty(target);
        }

        private static void SetInt(UnityEngine.Object target, string property, int value)
        {
            var serialized = new SerializedObject(target);
            serialized.FindProperty(property).intValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            if (PrefabUtility.IsPartOfPrefabInstance(target)) PrefabUtility.RecordPrefabInstancePropertyModifications(target);
            EditorUtility.SetDirty(target);
        }

        private static void SetEnum(UnityEngine.Object target, string property, int value)
        {
            var serialized = new SerializedObject(target);
            serialized.FindProperty(property).enumValueIndex = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            if (PrefabUtility.IsPartOfPrefabInstance(target)) PrefabUtility.RecordPrefabInstancePropertyModifications(target);
            EditorUtility.SetDirty(target);
        }

        private static void AddSceneToBuildSettings(string path)
        {
            foreach (var scene in EditorBuildSettings.scenes)
                if (scene.path == path) return;
            var scenes = new System.Collections.Generic.List<EditorBuildSettingsScene>(EditorBuildSettings.scenes)
            {
                new EditorBuildSettingsScene(path, true)
            };
            EditorBuildSettings.scenes = scenes.ToArray();
        }
    }
}
