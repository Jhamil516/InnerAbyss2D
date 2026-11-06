using System;
using System.Collections.Generic;
using System.IO;
using InnerAbyss2D.Core;
using InnerAbyss2D.UI;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public static class ProjectSetupBuilder
{
    const string Root = "Assets/_InnerAbyss2D/";
    const string InputActionsPath = Root + "Input/InnerAbyss2D.inputactions";
    const string UIReferencesPath = Root + "Input/UIReferences/";
    static InputActionAsset inputActions;

    [MenuItem("Inner Abyss/Build Setup Scenes and Assets")]
    public static void Build()
    {
        EnsureTmpResources();
        inputActions = AssetDatabase.LoadAssetAtPath<InputActionAsset>(InputActionsPath);
        if (!inputActions) throw new InvalidOperationException("Input Actions asset is missing or not imported: " + InputActionsPath);
        ValidateRequiredUIActions();
        Directory.CreateDirectory(UIReferencesPath);
        AssetDatabase.Refresh();
        SetupSortingLayers();
        SetupSpriteMaterials();
        var pipeline = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>("Assets/Settings/UniversalRP.asset");
        if (pipeline) { GraphicsSettings.defaultRenderPipeline = pipeline; QualitySettings.renderPipeline = pipeline; }

        var originalScene = EditorSceneManager.GetActiveScene();
        RepairScene("SC_Boot", Root + "Scenes/Boot/SC_Boot.unity", SceneKind.Boot);
        RepairScene("SC_MainMenu", Root + "Scenes/Menus/SC_MainMenu.unity", SceneKind.Menu);
        RepairScene("SC_GameplayBase", Root + "Scenes/Gameplay/SC_GameplayBase.unity", SceneKind.Gameplay);
        if (originalScene.IsValid() && originalScene.isLoaded) EditorSceneManager.SetActiveScene(originalScene);

        ConfigureBuildScenes();
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("Inner Abyss setup scenes and assets repaired successfully.");
    }

    enum SceneKind { Boot, Menu, Gameplay }

    static void RepairScene(string name, string path, SceneKind kind)
    {
        var scene = SceneManager.GetSceneByPath(path);
        bool closeAfter = false;
        var previousGlobalLights = new List<KeyValuePair<Light2D, bool>>();
        foreach (var light in UnityEngine.Object.FindObjectsByType<Light2D>())
        {
            if (light.lightType != Light2D.LightType.Global || light.gameObject.scene.path == path) continue;
            previousGlobalLights.Add(new KeyValuePair<Light2D, bool>(light, light.enabled));
            light.enabled = false;
        }
        try
        {
            if (!scene.IsValid() || !scene.isLoaded)
            {
                if (File.Exists(path)) scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
                else { scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive); scene.name = name; }
                closeAfter = true;
            }
            EditorSceneManager.SetActiveScene(scene);
            RemoveMissingScripts(scene);

            if (kind == SceneKind.Boot) RepairBoot(scene);
            else if (kind == SceneKind.Menu) RepairMenu(scene);
            else RepairGameplay(scene);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, path);
        }
        finally
        {
            if (closeAfter && scene.IsValid() && scene.isLoaded) EditorSceneManager.CloseScene(scene, true);
            foreach (var state in previousGlobalLights) if (state.Key) state.Key.enabled = state.Value;
        }
    }

    static void RemoveMissingScripts(Scene scene)
    {
        foreach (var root in scene.GetRootGameObjects())
            if (root.name == "Main Menu Canvas" || root.name == "Gameplay Canvas" || root.name == "Boot Flow")
                GameObjectUtility.RemoveMonoBehavioursWithMissingScript(root);
    }

    static void RepairBoot(Scene scene)
    {
        EnsureSceneCamera(scene, false);
        var boot = GetOrCreateRoot(scene, "Boot Flow");
        var flow = GetOrAdd<BootToMenu>(boot);
        flow.SetAutoLoad(true);
    }

    static void RepairGameplay(Scene scene)
    {
        var cameraRoot = EnsureSceneCamera(scene, true);
        GetOrAdd<AudioListener>(cameraRoot);
        GetOrAdd<Unity.Cinemachine.CinemachineBrain>(cameraRoot);

        foreach (var root in scene.GetRootGameObjects())
            if (root.name == "Directional Light") UnityEngine.Object.DestroyImmediate(root);

        foreach (var rootName in new[] { "World", "Characters", "Environment", "Effects", "UI" }) GetOrCreateRoot(scene, rootName);

        var lightRoot = GetOrCreateRoot(scene, "Global Light 2D");
        var light = GetOrAdd<Light2D>(lightRoot);
        light.lightType = Light2D.LightType.Global;
        light.intensity = .8f;

        var volumeRoot = GetOrCreateRoot(scene, "Global Volume");
        var volume = GetOrAdd<Volume>(volumeRoot);
        volume.isGlobal = true;
        var profilePath = Root + "Settings/Act01_BaseVolumeProfile.asset";
        var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(profilePath);
        if (!profile)
        {
            profile = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(profile, profilePath);
        }
        if (!profile.TryGet<Bloom>(out var bloom)) bloom = profile.Add<Bloom>(true);
        bloom.threshold.value = 1.1f;
        bloom.intensity.value = .2f;
        if (!profile.TryGet<ColorAdjustments>(out _)) profile.Add<ColorAdjustments>(true);
        volume.sharedProfile = profile;

        var canvas = EnsureCanvas(scene, "Gameplay Canvas");
        var back = MakeButton("Main Menu", canvas.transform, new Vector2(145, -45), new Vector2(230, 58));
        var backRect = back.GetComponent<RectTransform>();
        backRect.anchorMin = backRect.anchorMax = Vector2.one;
        backRect.pivot = Vector2.one;
        backRect.anchoredPosition = new Vector2(-36, -32);
        var navigation = GetOrAdd<BootToMenu>(canvas.gameObject);
        navigation.SetAutoLoad(false);
        AddPersistentListener(back.onClick, navigation.LoadMainMenu);
        RepairEventSystem(scene);
    }

    static void RepairMenu(Scene scene)
    {
        EnsureSceneCamera(scene, false);
        var canvas = EnsureCanvas(scene, "Main Menu Canvas");
        EnsureEventSystem(scene);
        var backdrop = UIObject("Abyss Backdrop", canvas.transform, typeof(Image));
        backdrop.GetComponent<Image>().color = new Color(.012f, .035f, .052f, 1);
        Stretch(backdrop.GetComponent<RectTransform>());
        var jade = UIObject("Jade Bloom", canvas.transform, typeof(Image));
        jade.GetComponent<Image>().color = new Color(.035f, .19f, .17f, .72f);
        SetAnchors(jade.GetComponent<RectTransform>(), new Vector2(.02f, .08f), new Vector2(.57f, .93f));
        var red = UIObject("Distant Ember", canvas.transform, typeof(Image));
        red.GetComponent<Image>().color = new Color(.2f, .045f, .065f, .42f);
        SetAnchors(red.GetComponent<RectTransform>(), new Vector2(.04f, .05f), new Vector2(.38f, .38f));

        var art = MakePanel("Illustration Placeholder", canvas.transform, new Vector2(.08f, .12f), new Vector2(.56f, .76f), new Color(.02f, .08f, .1f, .66f), true);
        MakeText("ARTWORK PLACEHOLDER", art.transform, 22, new Vector2(.5f, .5f), new Color(.45f, .68f, .63f));
        MakeText("A LIVING WORLD BELOW", canvas.transform, 17, new Vector2(.18f, .91f), new Color(.74f, .47f, .39f));
        MakeText("INNER ABYSS", canvas.transform, 68, new Vector2(.76f, .82f), new Color(.9f, .96f, .9f), FontStyles.Bold);
        MakeText("A tale beneath the living world", canvas.transform, 22, new Vector2(.76f, .74f), new Color(.52f, .75f, .7f));

        var main = MakePanel("Main Menu Panel", canvas.transform, new Vector2(.59f, .19f), new Vector2(.93f, .68f), new Color(.015f, .055f, .07f, .78f), false);
        var options = MakePanel("Options Panel", canvas.transform, new Vector2(.59f, .15f), new Vector2(.93f, .72f), new Color(.015f, .055f, .07f, .96f), false);
        var credits = MakePanel("Credits Panel", canvas.transform, new Vector2(.59f, .19f), new Vector2(.93f, .68f), new Color(.015f, .055f, .07f, .96f), false);
        options.SetActive(false);
        credits.SetActive(false);

        var controller = GetOrAdd<MainMenuController>(canvas.gameObject);
        var menu = MakeStack(main.transform, new Vector2(.5f, .5f), new Vector2(520, 560), 16);
        AddMenuButton("NEW GAME", menu.transform, controller.NewGame, true);
        AddMenuButton("CONTINUE", menu.transform, null, false);
        AddMenuButton("OPTIONS", menu.transform, controller.ShowOptions, true);
        AddMenuButton("CREDITS", menu.transform, controller.ShowCredits, true);
        AddMenuButton("QUIT", menu.transform, controller.Quit, true);
        MakeText("Continue is unavailable until a save exists.", main.transform, 16, new Vector2(.5f, .08f), new Color(.53f, .62f, .61f));

        var optionsContent = MakeStack(options.transform, new Vector2(.5f, .5f), new Vector2(560, 650), 12);
        MakeText("OPTIONS", optionsContent.transform, 38, new Vector2(.5f, .5f), new Color(.87f, .94f, .89f), FontStyles.Bold);
        var master = MakeSettingSlider(optionsContent.transform, "MASTER VOLUME");
        var music = MakeSettingSlider(optionsContent.transform, "MUSIC");
        var sfx = MakeSettingSlider(optionsContent.transform, "SOUND EFFECTS");
        var resolution = MakeResolutionDropdown(optionsContent.transform);
        var fullscreen = MakeFullscreenToggle(optionsContent.transform);
        AddMenuButton("BACK", optionsContent.transform, controller.ShowMain, true);

        var creditContent = MakeStack(credits.transform, new Vector2(.5f, .5f), new Vector2(560, 520), 18);
        MakeText("CREDITS", creditContent.transform, 38, new Vector2(.5f, .5f), new Color(.87f, .94f, .89f), FontStyles.Bold);
        MakeText("INNER ABYSS 2D\nA new world in preparation", creditContent.transform, 23, new Vector2(.5f, .5f), new Color(.57f, .75f, .7f));
        AddMenuButton("BACK", creditContent.transform, controller.ShowMain, true);

        AddPersistentListener(master.onValueChanged, controller.SetMaster);
        AddPersistentListener(music.onValueChanged, controller.SetMusic);
        AddPersistentListener(sfx.onValueChanged, controller.SetSfx);
        AddPersistentListener(fullscreen.onValueChanged, controller.SetFullscreen);
        AddPersistentListener(resolution.onValueChanged, controller.SetResolution);
        controller.Configure(main.GetComponent<CanvasGroup>(), options.GetComponent<CanvasGroup>(), credits.GetComponent<CanvasGroup>(), master, music, sfx, fullscreen, resolution);
    }

    static GameObject EnsureSceneCamera(Scene scene, bool withCinemachine)
    {
        var cameraRoot = GetOrCreateRoot(scene, "Main Camera");
        var camera = GetOrAdd<Camera>(cameraRoot);
        cameraRoot.tag = "MainCamera";
        camera.orthographic = true;
        camera.orthographicSize = 5;
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = new Color(.012f, .035f, .052f, 1);
        camera.transform.position = new Vector3(0, 0, -10);
        if (withCinemachine) GetOrAdd<Unity.Cinemachine.CinemachineBrain>(cameraRoot);
        return cameraRoot;
    }

    static void RepairEventSystem(Scene scene) => EnsureEventSystem(scene);

    static Canvas EnsureCanvas(Scene scene, string name)
    {
        var go = FindRoot(scene, name) ?? GetOrCreateRoot(scene, name);
        var canvas = GetOrAdd<Canvas>(go);
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = GetOrAdd<CanvasScaler>(go);
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = .5f;
        GetOrAdd<GraphicRaycaster>(go);
        return canvas;
    }

    static void EnsureEventSystem(Scene scene)
    {
        GameObject go = null;
        foreach (var root in scene.GetRootGameObjects())
        {
            var found = root.GetComponentInChildren<EventSystem>(true);
            if (found) { go = found.gameObject; break; }
        }
        if (!go) go = GetOrCreateRoot(scene, "EventSystem");
        GetOrAdd<EventSystem>(go);
        var standalone = go.GetComponent<StandaloneInputModule>();
        if (standalone) UnityEngine.Object.DestroyImmediate(standalone);
        var module = GetOrAdd<InputSystemUIInputModule>(go);
        AssignPersistentUIActions(module);
    }

    static void AssignPersistentUIActions(InputSystemUIInputModule module)
    {
        if (!inputActions) throw new InvalidOperationException("Cannot configure UI module without the project's InputActionAsset.");
        module.actionsAsset = inputActions;
        module.point = GetActionReference("UI/Point");
        module.move = GetActionReference("UI/Navigate");
        module.submit = GetActionReference("UI/Submit");
        module.cancel = GetActionReference("UI/Cancel");
        module.leftClick = GetActionReference("UI/Click");
        module.rightClick = GetActionReference("UI/RightClick");
        module.middleClick = GetActionReference("UI/MiddleClick");
        module.scrollWheel = GetActionReference("UI/ScrollWheel");
        module.trackedDevicePosition = GetActionReference("UI/TrackedDevicePosition");
        module.trackedDeviceOrientation = GetActionReference("UI/TrackedDeviceOrientation");
    }

    static InputActionReference GetActionReference(string actionPath)
    {
        var action = inputActions.FindAction(actionPath, true);
        if (action.actionMap == null || action.actionMap.asset != inputActions)
            throw new InvalidOperationException("Input action is not owned by the project's InputActionAsset: " + actionPath);
        var fileName = actionPath.Replace('/', '_');
        var path = UIReferencesPath + fileName + ".asset";
        var reference = AssetDatabase.LoadAssetAtPath<InputActionReference>(path);
        if (reference && reference.asset == inputActions && reference.action == action) return reference;
        if (reference) AssetDatabase.DeleteAsset(path);
        reference = InputActionReference.Create(action);
        AssetDatabase.CreateAsset(reference, path);
        return reference;
    }

    static void ValidateRequiredUIActions()
    {
        foreach (var path in new[] { "UI/Point", "UI/Click", "UI/Navigate", "UI/Submit", "UI/Cancel", "UI/RightClick", "UI/MiddleClick", "UI/ScrollWheel", "UI/TrackedDevicePosition", "UI/TrackedDeviceOrientation" })
        {
            var action = inputActions.FindAction(path, false);
            if (action == null) throw new InvalidOperationException("Required UI input action is missing from InnerAbyss2D.inputactions: " + path);
            if (action.actionMap.asset != inputActions) throw new InvalidOperationException("Invalid action asset ownership: " + path);
        }
    }

    static void EnsureTmpResources()
    {
        if (TMP_Settings.instance != null && TMP_Settings.defaultFontAsset != null) return;
        var packages = Directory.GetDirectories("Library/PackageCache", "com.unity.ugui@*");
        var package = packages.Length > 0 ? Path.Combine(packages[0], "Package Resources", "TMP Essential Resources.unitypackage") : null;
        if (!String.IsNullOrEmpty(package) && File.Exists(package))
        {
            AssetDatabase.ImportPackage(package, false);
            AssetDatabase.Refresh();
        }
        if (TMP_Settings.instance == null || TMP_Settings.defaultFontAsset == null)
            throw new InvalidOperationException("TextMeshPro essential resources are missing or the default TMP font is unset. Import them with Window > TextMeshPro > Import TMP Essential Resources, then run the generator again.");
    }

    static void ConfigureBuildScenes()
    {
        var orderedPaths = new[] { Root + "Scenes/Boot/SC_Boot.unity", Root + "Scenes/Menus/SC_MainMenu.unity", Root + "Scenes/Gameplay/SC_GameplayBase.unity" };
        var scenes = new List<EditorBuildSettingsScene>();
        foreach (var path in orderedPaths) scenes.Add(new EditorBuildSettingsScene(path, true));
        foreach (var existing in EditorBuildSettings.scenes)
            if (!scenes.Exists(s => s.path == existing.path)) scenes.Add(existing);
        EditorBuildSettings.scenes = scenes.ToArray();
    }

    static void SetupSortingLayers()
    {
        var assets = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset");
        if (assets.Length == 0) throw new InvalidOperationException("TagManager.asset not found.");
        var tag = new SerializedObject(assets[0]);
        var layers = tag.FindProperty("m_SortingLayers");
        foreach (var name in new[] { "Background", "Environment", "Characters", "Effects", "Foreground", "UI" })
        {
            bool found = false;
            for (int i = 0; i < layers.arraySize; i++)
                if (layers.GetArrayElementAtIndex(i).FindPropertyRelative("name").stringValue == name) { found = true; break; }
            if (found) continue;
            int index = layers.arraySize;
            layers.InsertArrayElementAtIndex(index);
            var item = layers.GetArrayElementAtIndex(index);
            item.FindPropertyRelative("name").stringValue = name;
            item.FindPropertyRelative("uniqueID").intValue = Animator.StringToHash(name);
            item.FindPropertyRelative("locked").boolValue = false;
        }
        tag.ApplyModifiedProperties();
    }

    static void SetupSpriteMaterials()
    {
        CreateSpriteMaterial("SpriteLit_Base.mat", "Universal Render Pipeline/2D/Sprite-Lit-Default");
        CreateSpriteMaterial("SpriteUnlit_Base.mat", "Universal Render Pipeline/2D/Sprite-Unlit-Default");
    }

    static void CreateSpriteMaterial(string name, string shaderName)
    {
        var path = Root + "Materials/" + name;
        if (AssetDatabase.LoadAssetAtPath<Material>(path)) return;
        var shader = Shader.Find(shaderName);
        if (!shader) { Debug.LogWarning("Could not find shader: " + shaderName); return; }
        AssetDatabase.CreateAsset(new Material(shader) { name = Path.GetFileNameWithoutExtension(name) }, path);
    }

    static void AddPersistentListener(UnityEvent unityEvent, UnityAction action)
    {
        for (int i = 0; i < unityEvent.GetPersistentEventCount(); i++)
            if (unityEvent.GetPersistentTarget(i) == action.Target as UnityEngine.Object && unityEvent.GetPersistentMethodName(i) == action.Method.Name) return;
        UnityEventTools.AddPersistentListener(unityEvent, action);
    }

    static void AddPersistentListener<T>(UnityEvent<T> unityEvent, UnityAction<T> action)
    {
        for (int i = 0; i < unityEvent.GetPersistentEventCount(); i++)
            if (unityEvent.GetPersistentTarget(i) == action.Target as UnityEngine.Object && unityEvent.GetPersistentMethodName(i) == action.Method.Name) return;
        UnityEventTools.AddPersistentListener(unityEvent, action);
    }

    static GameObject GetOrCreateRoot(Scene scene, string name)
    {
        var go = FindRoot(scene, name);
        if (go) return go;
        go = new GameObject(name);
        SceneManager.MoveGameObjectToScene(go, scene);
        return go;
    }

    static GameObject FindRoot(Scene scene, string name)
    {
        foreach (var root in scene.GetRootGameObjects()) if (root.name == name) return root;
        return null;
    }

    static T GetOrAdd<T>(GameObject go) where T : Component
    {
        var component = go.GetComponent<T>();
        return component ? component : go.AddComponent<T>();
    }

    static GameObject UIObject(string name, Transform parent, params Type[] types)
    {
        var child = parent.Find(name);
        GameObject go = child ? child.gameObject : new GameObject(name, types);
        if (!child) go.transform.SetParent(parent, false);
        foreach (var type in types) if (!go.GetComponent(type)) go.AddComponent(type);
        return go;
    }

    static GameObject MakePanel(string name, Transform parent, Vector2 min, Vector2 max, Color color, bool outline)
    {
        var panel = UIObject(name, parent, typeof(Image), typeof(CanvasGroup));
        panel.GetComponent<Image>().color = color;
        SetAnchors(panel.GetComponent<RectTransform>(), min, max);
        if (outline)
        {
            var edge = UIObject("Jade Edge", panel.transform, typeof(Image));
            edge.GetComponent<Image>().color = new Color(.23f, .59f, .48f, .4f);
            var er = edge.GetComponent<RectTransform>(); er.anchorMin = new Vector2(0, 0); er.anchorMax = new Vector2(1, 0); er.sizeDelta = new Vector2(0, 2); er.anchoredPosition = Vector2.zero;
        }
        return panel;
    }

    static GameObject MakeStack(Transform parent, Vector2 anchor, Vector2 size, float spacing)
    {
        var go = UIObject("Content", parent, typeof(VerticalLayoutGroup));
        var rt = go.GetComponent<RectTransform>(); rt.anchorMin = rt.anchorMax = anchor; rt.sizeDelta = size; rt.anchoredPosition = Vector2.zero;
        var layout = go.GetComponent<VerticalLayoutGroup>(); layout.spacing = spacing; layout.childAlignment = TextAnchor.MiddleCenter; layout.childControlHeight = false; layout.childControlWidth = false; layout.childForceExpandHeight = false; layout.childForceExpandWidth = false;
        return go;
    }

    static TMP_Text MakeText(string value, Transform parent, float size, Vector2 anchor, Color color, FontStyles style = FontStyles.Normal)
    {
        var go = UIObject("Text - " + value, parent, typeof(TextMeshProUGUI));
        var rt = go.GetComponent<RectTransform>(); rt.anchorMin = rt.anchorMax = anchor; rt.sizeDelta = new Vector2(900, 90); rt.anchoredPosition = Vector2.zero;
        var text = go.GetComponent<TextMeshProUGUI>(); text.text = value; text.fontSize = size; text.alignment = TextAlignmentOptions.Center; text.color = color; text.fontStyle = style; text.textWrappingMode = TextWrappingModes.Normal; text.raycastTarget = false;
        return text;
    }

    static void Stretch(RectTransform rt) { rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero; }
    static void SetAnchors(RectTransform rt, Vector2 min, Vector2 max) { rt.anchorMin = min; rt.anchorMax = max; rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero; }

    static Button AddMenuButton(string label, Transform parent, UnityAction action, bool enabled)
    {
        var button = MakeButton(label, parent, Vector2.zero, new Vector2(420, 62));
        button.interactable = enabled;
        if (action != null) AddPersistentListener(button.onClick, action);
        return button;
    }

    static Button MakeButton(string label, Transform parent, Vector2 position, Vector2 size)
    {
        var go = UIObject(label, parent, typeof(Image), typeof(Button), typeof(MenuButtonEffects));
        var rt = go.GetComponent<RectTransform>(); rt.anchorMin = rt.anchorMax = new Vector2(.5f, .5f); rt.anchoredPosition = position; rt.sizeDelta = size;
        var image = go.GetComponent<Image>(); image.color = new Color(.055f, .17f, .17f, .94f);
        var button = go.GetComponent<Button>(); button.targetGraphic = image; button.transition = Selectable.Transition.ColorTint;
        button.colors = new ColorBlock { normalColor = new Color(1, 1, 1, .86f), highlightedColor = new Color(.55f, 1, .81f, 1), pressedColor = new Color(.82f, .55f, .48f, 1), selectedColor = Color.white, disabledColor = new Color(.4f, .45f, .44f, .5f), colorMultiplier = 1, fadeDuration = .12f };
        var text = MakeText(label, go.transform, 23, new Vector2(.5f, .5f), new Color(.88f, .95f, .9f), FontStyles.Bold);
        Stretch(text.rectTransform);
        return button;
    }

    static Slider MakeSettingSlider(Transform parent, string label)
    {
        var row = UIObject(label, parent, typeof(HorizontalLayoutGroup)); row.GetComponent<RectTransform>().sizeDelta = new Vector2(500, 56);
        var layout = row.GetComponent<HorizontalLayoutGroup>(); layout.spacing = 12; layout.childAlignment = TextAnchor.MiddleCenter; layout.childControlHeight = false; layout.childControlWidth = false; layout.childForceExpandHeight = false; layout.childForceExpandWidth = false;
        var labelText = UIObject(label + " Label", row.transform, typeof(TextMeshProUGUI)).GetComponent<TextMeshProUGUI>(); labelText.text = label; labelText.fontSize = 17; labelText.color = new Color(.7f, .84f, .79f); labelText.alignment = TextAlignmentOptions.Left; labelText.raycastTarget = false; labelText.rectTransform.sizeDelta = new Vector2(220, 42);
        var sliderGo = UIObject(label + " Slider", row.transform, typeof(Slider)); sliderGo.GetComponent<RectTransform>().sizeDelta = new Vector2(250, 36);
        var slider = sliderGo.GetComponent<Slider>();
        var track = UIObject("Track", sliderGo.transform, typeof(Image)); track.GetComponent<Image>().color = new Color(.11f, .22f, .22f); Stretch(track.GetComponent<RectTransform>());
        var fill = UIObject("Fill", track.transform, typeof(Image)); fill.GetComponent<Image>().color = new Color(.3f, .72f, .56f); Stretch(fill.GetComponent<RectTransform>());
        var handle = UIObject("Handle", sliderGo.transform, typeof(Image)); handle.GetComponent<Image>().color = new Color(.86f, .94f, .87f); var handleRect = handle.GetComponent<RectTransform>(); handleRect.sizeDelta = new Vector2(18, 30);
        slider.fillRect = fill.GetComponent<RectTransform>(); slider.handleRect = handleRect; slider.targetGraphic = handle.GetComponent<Image>(); slider.minValue = 0; slider.maxValue = 1;
        return slider;
    }

    static TMP_Dropdown MakeResolutionDropdown(Transform parent)
    {
        var go = UIObject("Resolution", parent, typeof(TMP_Dropdown), typeof(Image)); go.GetComponent<RectTransform>().sizeDelta = new Vector2(430, 52); go.GetComponent<Image>().color = new Color(.08f, .18f, .19f);
        var dropdown = go.GetComponent<TMP_Dropdown>();
        var caption = UIObject("Label", go.transform, typeof(TextMeshProUGUI)).GetComponent<TextMeshProUGUI>(); caption.text = "Resolution"; caption.fontSize = 18; caption.color = Color.white; caption.raycastTarget = false; Stretch(caption.rectTransform); caption.rectTransform.offsetMin = new Vector2(12, 0); caption.rectTransform.offsetMax = new Vector2(-36, 0); dropdown.captionText = caption;
        var template = UIObject("Template", go.transform, typeof(Image), typeof(ScrollRect)); var templateRect = template.GetComponent<RectTransform>(); templateRect.anchorMin = new Vector2(0, 0); templateRect.anchorMax = new Vector2(1, 0); templateRect.pivot = new Vector2(.5f, 1); templateRect.anchoredPosition = new Vector2(0, -2); templateRect.sizeDelta = new Vector2(0, 220); template.GetComponent<Image>().color = new Color(.02f, .06f, .07f, .98f);
        var scroll = template.GetComponent<ScrollRect>();
        var viewport = UIObject("Viewport", template.transform, typeof(Image), typeof(Mask)); viewport.GetComponent<Image>().color = Color.white; viewport.GetComponent<Mask>().showMaskGraphic = false; Stretch(viewport.GetComponent<RectTransform>());
        var content = UIObject("Content", viewport.transform, typeof(VerticalLayoutGroup), typeof(ContentSizeFitter)); var contentRect = content.GetComponent<RectTransform>(); contentRect.anchorMin = new Vector2(0, 1); contentRect.anchorMax = Vector2.one; contentRect.pivot = new Vector2(.5f, 1); contentRect.sizeDelta = Vector2.zero;
        var vertical = content.GetComponent<VerticalLayoutGroup>(); vertical.childControlHeight = true; vertical.childControlWidth = true; vertical.childForceExpandHeight = false; vertical.childForceExpandWidth = true; content.GetComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        var item = UIObject("Item", content.transform, typeof(Toggle), typeof(Image), typeof(LayoutElement)); item.GetComponent<LayoutElement>().preferredHeight = 36;
        var itemText = UIObject("Item Label", item.transform, typeof(TextMeshProUGUI)).GetComponent<TextMeshProUGUI>(); itemText.fontSize = 18; itemText.color = Color.white; itemText.alignment = TextAlignmentOptions.Left; itemText.raycastTarget = false; Stretch(itemText.rectTransform);
        item.GetComponent<Toggle>().targetGraphic = item.GetComponent<Image>(); scroll.content = contentRect; scroll.viewport = viewport.GetComponent<RectTransform>(); scroll.horizontal = false;
        dropdown.template = templateRect; dropdown.itemText = itemText; dropdown.itemImage = item.GetComponent<Image>(); template.SetActive(false);
        return dropdown;
    }

    static Toggle MakeFullscreenToggle(Transform parent)
    {
        var go = UIObject("Fullscreen", parent, typeof(Toggle)); go.GetComponent<RectTransform>().sizeDelta = new Vector2(430, 46);
        var bg = UIObject("Checkbox", go.transform, typeof(Image)); bg.GetComponent<Image>().color = new Color(.1f, .22f, .21f); var bgRect = bg.GetComponent<RectTransform>(); bgRect.anchorMin = new Vector2(1, .5f); bgRect.anchorMax = bgRect.anchorMin; bgRect.sizeDelta = new Vector2(28, 28); bgRect.anchoredPosition = new Vector2(-35, 0);
        var check = UIObject("Check", bg.transform, typeof(Image)); check.GetComponent<Image>().color = new Color(.35f, .82f, .61f); Stretch(check.GetComponent<RectTransform>());
        var label = UIObject("Label", go.transform, typeof(TextMeshProUGUI)).GetComponent<TextMeshProUGUI>(); label.text = "FULLSCREEN"; label.fontSize = 17; label.color = new Color(.7f, .84f, .79f); label.raycastTarget = false; label.rectTransform.anchorMin = Vector2.zero; label.rectTransform.anchorMax = Vector2.one; label.rectTransform.offsetMin = new Vector2(8, 0); label.rectTransform.offsetMax = new Vector2(-70, 0);
        var toggle = go.GetComponent<Toggle>(); toggle.targetGraphic = bg.GetComponent<Image>(); toggle.graphic = check.GetComponent<Image>();
        return toggle;
    }
}
