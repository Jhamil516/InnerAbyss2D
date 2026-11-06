using InnerAbyss2D.Characters;
using Unity.Cinemachine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace InnerAbyss2D.Editor
{
    public static class CharacterSwitchSceneBuilder
    {
        private const string ScenePath = "Assets/_InnerAbyss2D/Scenes/Gameplay/SC_CharacterMovement.unity";
        private const string CeroPrefabPath = "Assets/_InnerAbyss2D/Prefabs/Characters/PF_Cero.prefab";
        private const string KaelPrefabPath = "Assets/_InnerAbyss2D/Prefabs/Characters/PF_Kael.prefab";
        private const string RootName = "[Movement Test] Generated Content";
        private const string InputAssetPath = "Assets/_InnerAbyss2D/Input/InnerAbyss2D.inputactions";
        private const string GroundLayerName = "Ground";
        private const string CharacterLayerName = "Character";

        [MenuItem("Inner Abyss/Build Character Switch Test Setup")]
        public static void Build()
        {
            EnsurePhysicsLayers();
            EnsurePrefabComponents(CeroPrefabPath);
            EnsurePrefabComponents(KaelPrefabPath);

            Scene scene = SceneManager.GetSceneByPath(ScenePath);
            bool closeWhenDone = !scene.IsValid() || !scene.isLoaded;
            if (closeWhenDone)
                scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);

            ConfigureScene(scene);
            if (closeWhenDone && scene.IsValid() && scene.isLoaded)
                EditorSceneManager.CloseScene(scene, true);

            AssetDatabase.SaveAssets();
            Debug.Log("Character switching, companion, active markers and Cinemachine were repaired in SC_CharacterMovement.");
        }

        private static void EnsurePrefabComponents(string path)
        {
            var prefabRoot = PrefabUtility.LoadPrefabContents(path);
            if (prefabRoot == null)
                throw new System.InvalidOperationException("Character prefab was not found at " + path);
            try
            {
                int groundLayer = LayerMask.NameToLayer(GroundLayerName);
                int characterLayer = LayerMask.NameToLayer(CharacterLayerName);
                if (groundLayer < 0 || characterLayer < 0)
                    throw new System.InvalidOperationException("Ground and Character physics layers could not be configured.");
                prefabRoot.layer = characterLayer;
                var motor = GetOrAdd<CharacterMotor2D>(prefabRoot);
                var motorData = new SerializedObject(motor);
                motorData.FindProperty("groundLayers").intValue = 1 << groundLayer;
                motorData.ApplyModifiedPropertiesWithoutUndo();
                var follower = GetOrAdd<CompanionFollower2D>(prefabRoot);
                var followerData = new SerializedObject(follower);
                followerData.FindProperty("groundLayers").intValue = 1 << groundLayer;
                followerData.FindProperty("obstacleLayers").intValue = 1 << groundLayer;
                followerData.ApplyModifiedPropertiesWithoutUndo();
                GetOrAdd<CharacterActiveIndicator>(prefabRoot);
                PrefabUtility.SaveAsPrefabAsset(prefabRoot, path);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(prefabRoot);
            }
        }

        public static void ConfigureScene(Scene scene)
        {
            if (!scene.IsValid() || !scene.isLoaded) return;

            GameObject generatedRoot = FindGeneratedRoot(scene);
            if (generatedRoot == null)
            {
                Debug.LogError("SC_CharacterMovement is missing its generated content root.");
                return;
            }

            CharacterMotor2D cero = null;
            CharacterMotor2D kael = null;
            CompanionFollower2D ceroFollower = null;
            CompanionFollower2D kaelFollower = null;
            CharacterActiveIndicator ceroIndicator = null;
            CharacterActiveIndicator kaelIndicator = null;

            var motors = generatedRoot.GetComponentsInChildren<CharacterMotor2D>(true);
            foreach (var motor in motors)
            {
                var identity = motor.GetComponent<CharacterIdentity2D>();
                if (identity == null) continue;
                if (identity.Id == CharacterId.Cero)
                {
                    cero = motor;
                    ceroFollower = GetOrAdd<CompanionFollower2D>(motor.gameObject);
                    ceroIndicator = GetOrAdd<CharacterActiveIndicator>(motor.gameObject);
                }
                else if (identity.Id == CharacterId.Kael)
                {
                    kael = motor;
                    kaelFollower = GetOrAdd<CompanionFollower2D>(motor.gameObject);
                    kaelIndicator = GetOrAdd<CharacterActiveIndicator>(motor.gameObject);
                }
            }

            if (cero == null || kael == null)
            {
                Debug.LogError("SC_CharacterMovement must contain exactly one Cero and one Kael motor.");
                return;
            }

            int groundLayer = LayerMask.NameToLayer(GroundLayerName);
            int characterLayer = LayerMask.NameToLayer(CharacterLayerName);
            if (groundLayer < 0 || characterLayer < 0)
            {
                Debug.LogError("Ground and Character layers are missing. Run Build Character Switch Test Setup again.");
                return;
            }
            foreach (var motor in motors)
            {
                motor.gameObject.layer = characterLayer;
                SetLayerMasks(motor, groundLayer);
                SetLayerMasks(motor.GetComponent<CompanionFollower2D>(), groundLayer);
            }
            foreach (var root in scene.GetRootGameObjects())
            {
                if (!root.name.StartsWith("TEMP Floor") && !root.name.StartsWith("TEMP Platform")) continue;
                root.layer = groundLayer;
            }

            var input = AssetDatabase.LoadAssetAtPath<InputActionAsset>(InputAssetPath);
            if (input == null || input.FindAction("Gameplay/SwitchCharacter", false) == null)
            {
                Debug.LogError("InnerAbyss2D.inputactions is missing Gameplay/SwitchCharacter.");
                return;
            }

            Transform targetTransform = EnsureChild(generatedRoot.transform, "TEMP Camera Target");
            targetTransform.position = cero.transform.position;
            var target = GetOrAdd<CharacterCameraTarget2D>(targetTransform.gameObject);

            Camera mainCamera = null;
            foreach (var camera in generatedRoot.GetComponentsInChildren<Camera>(true))
                if (camera.CompareTag("MainCamera")) { mainCamera = camera; break; }
            if (mainCamera == null)
            {
                Debug.LogError("SC_CharacterMovement is missing its MainCamera camera.");
                return;
            }
            GetOrAdd<CinemachineBrain>(mainCamera.gameObject);

            Transform virtualCameraTransform = EnsureChild(generatedRoot.transform, "CM Character Follow Camera");
            virtualCameraTransform.position = new Vector3(0f, 0f, -10f);
            virtualCameraTransform.rotation = Quaternion.identity;
            var virtualCamera = GetOrAdd<CinemachineCamera>(virtualCameraTransform.gameObject);
            virtualCamera.Follow = targetTransform;
            virtualCamera.Lens = LensSettings.Default;
            virtualCamera.Lens.ModeOverride = LensSettings.OverrideModes.Orthographic;
            virtualCamera.Lens.OrthographicSize = mainCamera.orthographicSize;
            virtualCamera.Lens.NearClipPlane = mainCamera.nearClipPlane;
            virtualCamera.Lens.FarClipPlane = mainCamera.farClipPlane;

            var composer = GetOrAdd<CinemachinePositionComposer>(virtualCameraTransform.gameObject);
            composer.CameraDistance = 10f;
            composer.TargetOffset = Vector3.zero;
            composer.Damping = new Vector3(.65f, .55f, 0f);
            composer.CenterOnActivate = false;

            var switcher = GetOrAdd<CharacterSwitcher2D>(generatedRoot);
            var switcherData = new SerializedObject(switcher);
            switcherData.FindProperty("cero").objectReferenceValue = cero;
            switcherData.FindProperty("kael").objectReferenceValue = kael;
            switcherData.FindProperty("ceroFollower").objectReferenceValue = ceroFollower;
            switcherData.FindProperty("kaelFollower").objectReferenceValue = kaelFollower;
            switcherData.FindProperty("ceroIndicator").objectReferenceValue = ceroIndicator;
            switcherData.FindProperty("kaelIndicator").objectReferenceValue = kaelIndicator;
            switcherData.FindProperty("gameplayActions").objectReferenceValue = input;
            switcherData.FindProperty("cameraTarget").objectReferenceValue = target;
            switcherData.FindProperty("switchingAllowed").boolValue = true;
            switcherData.ApplyModifiedPropertiesWithoutUndo();

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }

        private static GameObject FindGeneratedRoot(Scene scene)
        {
            foreach (var root in scene.GetRootGameObjects())
                if (root.name == RootName) return root;
            return null;
        }

        private static Transform EnsureChild(Transform parent, string childName)
        {
            Transform child = parent.Find(childName);
            if (child != null) return child;
            var gameObject = new GameObject(childName);
            gameObject.transform.SetParent(parent, false);
            return gameObject.transform;
        }

        private static T GetOrAdd<T>(GameObject gameObject) where T : Component
        {
            var component = gameObject.GetComponent<T>();
            return component != null ? component : gameObject.AddComponent<T>();
        }

        private static void SetLayerMasks(CharacterMotor2D motor, int groundLayer)
        {
            var data = new SerializedObject(motor);
            var property = data.FindProperty("groundLayers");
            if (property != null) property.intValue = 1 << groundLayer;
            data.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void SetLayerMasks(CompanionFollower2D follower, int groundLayer)
        {
            if (follower == null) return;
            var data = new SerializedObject(follower);
            var ground = data.FindProperty("groundLayers");
            var obstacles = data.FindProperty("obstacleLayers");
            if (ground != null) ground.intValue = 1 << groundLayer;
            if (obstacles != null) obstacles.intValue = 1 << groundLayer;
            data.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void EnsurePhysicsLayers()
        {
            var settings = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0];
            var serialized = new SerializedObject(settings);
            var layers = serialized.FindProperty("layers");
            EnsureLayer(layers, GroundLayerName, 8);
            EnsureLayer(layers, CharacterLayerName, 9);
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void EnsureLayer(SerializedProperty layers, string name, int preferredIndex)
        {
            for (int i = 8; i < layers.arraySize; i++)
                if (layers.GetArrayElementAtIndex(i).stringValue == name) return;
            if (string.IsNullOrEmpty(layers.GetArrayElementAtIndex(preferredIndex).stringValue))
            {
                layers.GetArrayElementAtIndex(preferredIndex).stringValue = name;
                return;
            }
            for (int i = 8; i < layers.arraySize; i++)
            {
                if (string.IsNullOrEmpty(layers.GetArrayElementAtIndex(i).stringValue))
                {
                    layers.GetArrayElementAtIndex(i).stringValue = name;
                    return;
                }
            }
            throw new System.InvalidOperationException("No free user-defined physics layer remains for " + name);
        }
    }
}
