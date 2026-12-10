using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.TestTools.TestRunner.Api;
using UnityEngine;

namespace InnerAbyss2D.EditorTools
{
    /// <summary>
    /// Runs the INNER ABYSS EditMode tests when the marker Library/InnerAbyss_RunTests.request exists
    /// and the Editor is idle (not compiling, not in Play Mode), or from the menu. Results are written
    /// to Logs/InnerAbyss_TestResults.txt. It never opens or saves scenes.
    /// </summary>
    [InitializeOnLoad]
    public static class InnerAbyssTestRunner
    {
        private const string Marker = "Library/InnerAbyss_RunTests.request";
        private const string ResultPath = "Logs/InnerAbyss_TestResults.txt";
        private static bool running;

        static InnerAbyssTestRunner()
        {
            EditorApplication.update -= Poll;
            EditorApplication.update += Poll;
        }

        [MenuItem("Inner Abyss/Run Core Tests (EditMode)")]
        public static void RunFromMenu() => Run();

        private static void Poll()
        {
            if (running || !File.Exists(Marker)) return;
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || EditorApplication.isUpdating) return;
            // the marker may carry a test-name regex (one line); empty = the whole INNER ABYSS suite
            string pattern = File.ReadAllText(Marker).Trim();
            File.Delete(Marker);
            Run(string.IsNullOrEmpty(pattern) ? null : pattern);
        }

        private static void Run(string pattern = null)
        {
            running = true;
            var api = ScriptableObject.CreateInstance<TestRunnerApi>();
            api.RegisterCallbacks(new Callbacks(api));
            var filter = new Filter { testMode = TestMode.EditMode, groupNames = new[] { pattern ?? "^InnerAbyss2D\\." } };
            api.Execute(new ExecutionSettings(filter));
        }

        private sealed class Callbacks : ICallbacks
        {
            private readonly TestRunnerApi api;
            private readonly StringBuilder log = new StringBuilder();
            public Callbacks(TestRunnerApi api) => this.api = api;

            public void RunStarted(ITestAdaptor testsToRun) =>
                log.AppendLine($"INNER ABYSS EditMode tests — started {System.DateTime.Now:yyyy-MM-dd HH:mm:ss}");

            public void TestStarted(ITestAdaptor test) { }

            public void TestFinished(ITestResultAdaptor result)
            {
                if (result.Test.IsSuite) return;
                log.AppendLine($"[{result.TestStatus}] {result.Test.FullName} ({result.Duration:0.000}s)");
                if (result.TestStatus == TestStatus.Failed)
                {
                    log.AppendLine("    " + result.Message?.Trim());
                    log.AppendLine("    " + result.StackTrace?.Trim().Replace("\n", "\n    "));
                    log.AppendLine("    output: " + result.Output?.Trim().Replace("\n", "\n    "));
                }
            }

            public void RunFinished(ITestResultAdaptor result)
            {
                log.AppendLine($"SUMMARY passed={result.PassCount} failed={result.FailCount} skipped={result.SkipCount} inconclusive={result.InconclusiveCount}");
                Directory.CreateDirectory("Logs");
                File.WriteAllText(ResultPath, log.ToString());
                Debug.Log($"[InnerAbyss tests] {result.PassCount} passed, {result.FailCount} failed. See {ResultPath}");
                running = false;
                api.UnregisterCallbacks(this);
            }
        }
    }
}
