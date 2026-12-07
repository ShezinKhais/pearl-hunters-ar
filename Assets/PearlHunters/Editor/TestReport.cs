using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.TestTools.TestRunner.Api;
using UnityEngine;

namespace PearlHunters.EditorTools
{
    /// <summary>Runs the EditMode tests and writes a plain-text summary to Docs/test-results.txt.</summary>
    public static class TestReport
    {
        [MenuItem("Pearl Hunters/Run Tests (EditMode)", priority = 50)]
        public static void Run()
        {
            var api = ScriptableObject.CreateInstance<TestRunnerApi>();
            api.RegisterCallbacks(new Writer());
            api.Execute(new ExecutionSettings(new Filter { testMode = TestMode.EditMode, assemblyNames = new[] { "PearlHunters.Tests" } }));
        }

        class Writer : ICallbacks
        {
            public void RunStarted(ITestAdaptor testsToRun) { }
            public void TestStarted(ITestAdaptor test) { }
            public void TestFinished(ITestResultAdaptor result) { }

            public void RunFinished(ITestResultAdaptor result)
            {
                var sb = new StringBuilder();
                sb.AppendLine($"Pearl Hunters EditMode tests: {result.PassCount} passed, {result.FailCount} failed, {result.SkipCount} skipped");
                Collect(result, sb);
                var dir = Path.Combine(Path.GetDirectoryName(Application.dataPath), "Docs");
                Directory.CreateDirectory(dir);
                File.WriteAllText(Path.Combine(dir, "test-results.txt"), sb.ToString());
                Debug.Log(sb.ToString());
            }

            static void Collect(ITestResultAdaptor r, StringBuilder sb)
            {
                if (!r.HasChildren)
                {
                    sb.AppendLine($"  [{r.TestStatus}] {r.Test.FullName}" + (r.TestStatus == TestStatus.Failed ? $"  -> {r.Message}" : ""));
                    return;
                }
                foreach (var c in r.Children) Collect(c, sb);
            }
        }
    }
}
