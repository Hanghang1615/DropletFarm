using System.Collections;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace DropletFarm.EditorTools
{
    /// <summary>
    /// 回归测试入口<br/>
    /// <b>整个工具只存在于 Assets/Editor 下，打包后不会进入游戏</b><br/>
    /// <br/>
    /// 用法：菜单 <c>Tools/Droplet Farm/回归测试/运行全部</c><c>%#r</c><br/>
    /// 流程：自动进入播放模式 → 跑完所有用例 → 写报告 → 自动退出播放模式<br/>
    /// <br/>
    /// 为什么自动进出播放模式：退出播放模式时 Unity 会丢弃所有运行时修改，
    /// 所以测试过程怎么折腾都不会污染你的场景/预制体。
    /// </summary>
    [InitializeOnLoad]
    internal static class RegressionLauncher
    {
        private const string MenuRoot = "Tools/Droplet Farm/回归测试/";

        internal const string PendingKey = "DropletFarm.Regression.Pending";
        internal const string FilterKey = "DropletFarm.Regression.Filter";
        internal const string ReportKey = "DropletFarm.Regression.Report";
        private const string RunnerName = "~RegressionRunner";

        internal const string FilterAll = "all";
        internal const string FilterLeafUmbrella = "leaf";

        static RegressionLauncher()
        {
            EditorApplication.playModeStateChanged += OnPlayModeStateChanged;
            EditorApplication.delayCall += FlushPendingReport;
        }

        // ==================================================================

        [MenuItem(MenuRoot + "运行全部 %#r", priority = 0)]
        private static void RunAll()
        {
            StartRun(FilterAll);
        }

        [MenuItem(MenuRoot + "运行叶子伞专项", priority = 1)]
        private static void RunLeafUmbrella()
        {
            StartRun(FilterLeafUmbrella);
        }

        [MenuItem(MenuRoot + "打开上次报告", priority = 20)]
        private static void OpenReport()
        {
            string path = RegressionRunner.ReportPath;
            if (!System.IO.File.Exists(path))
            {
                EditorUtility.DisplayDialog("回归测试", "还没有报告。先跑一次测试吧。", "好");
                return;
            }

            EditorUtility.RevealInFinder(path);
        }

        // ==================================================================

        private static void StartRun(string filter)
        {
            if (EditorApplication.isPlaying)
            {
                bool confirmed = EditorUtility.DisplayDialog(
                    "回归测试",
                    "当前已在播放模式（可能正在游玩）。\n\n" +
                    "测试会清空当前场地、遗物与灾难。\n" +
                    "退出播放模式后这些都会还原，但测试期间你会看到一个被清空的棋盘。\n\n" +
                    "继续吗？",
                    "开始测试", "取消");

                if (!confirmed) return;

                SessionState.SetString(FilterKey, filter);
                SpawnRunner();
                return;
            }

            SessionState.SetString(FilterKey, filter);
            SessionState.SetBool(PendingKey, true);
            EditorApplication.EnterPlaymode();
        }

        private static void OnPlayModeStateChanged(PlayModeStateChange state)
        {
            if (state == PlayModeStateChange.EnteredPlayMode)
            {
                if (!SessionState.GetBool(PendingKey, false)) return;

                //立刻清掉标记：只跑一次，避免域重载后重复触发
                SessionState.SetBool(PendingKey, false);
                SpawnRunner();
            }
            else if (state == PlayModeStateChange.EnteredEditMode)
            {
                //退出播放模式后再把汇总打一遍，防止播放期间的日志被淹没
                FlushPendingReport();
            }
        }

        private static void SpawnRunner()
        {
            if (GameObject.Find(RunnerName) != null) return;

            var go = new GameObject(RunnerName);
            Object.DontDestroyOnLoad(go);
            go.AddComponent<RegressionRunner>();
        }

        private static void FlushPendingReport()
        {
            string report = SessionState.GetString(ReportKey, "");
            if (string.IsNullOrEmpty(report)) return;

            SessionState.SetString(ReportKey, "");

            if (report.Contains("✘"))
            {
                Debug.LogError(report);
            }
            else
            {
                Debug.Log(report);
            }

            Debug.Log($"[回归测试] 完整报告已写入: {RegressionRunner.ReportPath}");
        }
    }

    /// <summary>
    /// 在播放模式里逐帧跑完所有用例，然后自动退出播放模式
    /// </summary>
    internal sealed class RegressionRunner : MonoBehaviour
    {
        /// <summary>报告文件路径（菜单「打开上次报告」也用它）</summary>
        public static string ReportPath =>
            System.IO.Path.GetFullPath(
                System.IO.Path.Combine(Application.dataPath, "..", "Logs", "RegressionReport.txt"));

        private const float ReadyTimeoutSeconds = 15f;

        private void Start()
        {
            StartCoroutine(RunRoutine());
        }

        private IEnumerator RunRoutine()
        {
            //等场景加载 + MainPlaying.Init() 完成
            float waited = 0f;
            while (waited < ReadyTimeoutSeconds && !RegressionHarness.IsReady)
            {
                waited += Time.unscaledDeltaTime;
                yield return null;
            }

            if (!RegressionHarness.IsReady)
            {
                Finish("✘ 找不到就绪的 MainPlaying（当前场景没加载 / Init 未完成），测试中止。\n" +
                       "请确认打开的是 SampleScene。");
                yield break;
            }

            //再等一帧，确保 Init 里的 UI/商店刷新都落地
            yield return null;

            string filter = UnityEditor.SessionState.GetString(RegressionLauncher.FilterKey, RegressionLauncher.FilterAll);

            List<CaseDefinition> cases = RegressionSuite.AllCases();
            if (filter == RegressionLauncher.FilterLeafUmbrella)
            {
                cases = cases.FindAll(c => c.Name.StartsWith("E"));
            }

            var results = new List<CaseResult>();
            for (int i = 0; i < cases.Count; i++)
            {
                results.Add(RegressionHarness.RunCase(cases[i]));
                yield return null;   //每个用例之间让编辑器刷一帧，避免长时间无响应
            }

            try
            {
                RegressionHarness.Cleanup();
            }
            catch (System.Exception ex)
            {
                Debug.LogWarning($"[回归测试] 收尾清理失败（不影响结果）: {ex.Message}");
            }

            Finish(RegressionHarness.BuildReport(results));
        }

        /// <summary>写报告 → 存到 SessionState → 退出播放模式</summary>
        private void Finish(string report)
        {
            RegressionHarness.WriteReport(report);

            UnityEditor.SessionState.SetString(RegressionLauncher.ReportKey, report);

            ExitPlayMode();
        }

        private static void ExitPlayMode()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.ExitPlaymode();
#endif
        }
    }
}
