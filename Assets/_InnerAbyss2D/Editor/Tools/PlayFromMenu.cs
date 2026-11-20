using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.TestTools.TestRunner.Api;
using UnityEngine;

namespace InnerAbyss2D.EditorTools
{
    /// <summary>
    /// Pressing Play from any open scene starts the game from its real entry point (SC_Boot, which
    /// loads the main menu), the same way a build starts. The open scene is restored when Play Mode
    /// ends. Disabled while tests run (they load their own scenes) and in batch mode; it can be turned
    /// off from "Inner Abyss/Play Starts From Menu".
    /// </summary>
    [InitializeOnLoad]
    public static class PlayFromMenu
    {
        private const string BootScene = "Assets/_InnerAbyss2D/Scenes/Boot/SC_Boot.unity";
        private const string MenuPath = "Inner Abyss/Play Starts From Menu";
        private const string PrefKey = "InnerAbyss2D.PlayStartsFromMenu";
        private static bool testsRunning;

        private static bool Enabled
        {
            get => EditorPrefs.GetBool(PrefKey, true);
            set => EditorPrefs.SetBool(PrefKey, value);
        }

        static PlayFromMenu()
        {
            EditorApplication.playModeStateChanged -= OnPlayModeChanged;
            EditorApplication.playModeStateChanged += OnPlayModeChanged;
            ScriptableObject.CreateInstance<TestRunnerApi>().RegisterCallbacks(new TestWatcher());
            EditorApplication.delayCall += Apply;
        }

        [MenuItem(MenuPath)]
        private static void Toggle()
        {
            Enabled = !Enabled;
            Apply();
        }

        [MenuItem(MenuPath, true)]
        private static bool ToggleValidate()
        {
            Menu.SetChecked(MenuPath, Enabled);
            return true;
        }

        private static void OnPlayModeChanged(PlayModeStateChange change)
        {
            if (change == PlayModeStateChange.ExitingEditMode) Apply();
        }

        private static void Apply()
        {
            if (!Enabled || testsRunning || Application.isBatchMode)
            {
                EditorSceneManager.playModeStartScene = null;
                return;
            }
            var boot = AssetDatabase.LoadAssetAtPath<SceneAsset>(BootScene);
            if (boot == null) Debug.LogWarning($"[PlayFromMenu] {BootScene} not found: Play starts from the open scene.");
            EditorSceneManager.playModeStartScene = boot;
        }

        private sealed class TestWatcher : ICallbacks
        {
            public void RunStarted(ITestAdaptor testsToRun)
            {
                testsRunning = true;
                EditorSceneManager.playModeStartScene = null;
            }

            public void RunFinished(ITestResultAdaptor result)
            {
                testsRunning = false;
                Apply();
            }

            public void TestStarted(ITestAdaptor test) { }
            public void TestFinished(ITestResultAdaptor result) { }
        }
    }
}
