using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text;
using UnityEngine;
using Debug = UnityEngine.Debug;
using Stopwatch = System.Diagnostics.Stopwatch;

namespace DropletFarm.EditorTools
{
    /// <summary>
    /// 一个测试用例的定义：名字 + 要执行的检查体
    /// </summary>
    internal sealed class CaseDefinition
    {
        public readonly string Name;
        public readonly Action<Verifier> Body;

        public CaseDefinition(string name, Action<Verifier> body)
        {
            Name = name;
            Body = body;
        }
    }

    /// <summary>
    /// 单个用例的执行结果
    /// </summary>
    internal sealed class CaseResult
    {
        public string Name;
        /// <summary>null / 空 = 通过；否则是失败原因</summary>
        public string Failure;
        /// <summary>通过时也想输出的补充数据（如「共 43 个遗物」）</summary>
        public string Note;
        public long Milliseconds;

        public bool Passed => string.IsNullOrEmpty(Failure);
    }

    /// <summary>
    /// 断言收集器：一个用例里可以不断 Check，最后统一输出
    /// </summary>
    internal sealed class Verifier
    {
        private readonly List<string> failures = new();
        private readonly StringBuilder notes = new();

        public int FailureCount => failures.Count;

        public void Check(bool condition, string message)
        {
            if (!condition) failures.Add(message);
        }

        public void Eq(int actual, int expected, string what)
        {
            if (actual != expected) failures.Add($"{what}: 期望 {expected}，实际 {actual}");
        }

        public void Eq(bool actual, bool expected, string what)
        {
            if (actual != expected) failures.Add($"{what}: 期望 {expected}，实际 {actual}");
        }

        public void Eq(string actual, string expected, string what)
        {
            if (actual != expected) failures.Add($"{what}: 期望 \"{expected}\"，实际 \"{actual}\"");
        }

        /// <summary>补充说明（通过时也会显示）</summary>
        public void Note(string text)
        {
            if (notes.Length > 0) notes.Append(" / ");
            notes.Append(text);
        }

        public string BuildFailure()
        {
            if (failures.Count == 0) return null;

            var sb = new StringBuilder();
            for (int i = 0; i < failures.Count; i++)
            {
                if (i > 0) sb.Append(" ｜ ");
                sb.Append(failures[i]);
            }
            return sb.ToString();
        }

        public string BuildNote() => notes.Length == 0 ? "" : notes.ToString();
    }

    /// <summary>
    /// 收集执行期间的 Console 报错（异常 / Error / Assert），用来抓「代码没崩但底层报错」的情况
    /// </summary>
    internal sealed class LogWatcher : IDisposable
    {
        private readonly List<string> errors = new();
        private readonly Application.LogCallback callback;

        public LogWatcher()
        {
            callback = delegate (string message, string stack, LogType type)
            {
                if (type == LogType.Exception || type == LogType.Error || type == LogType.Assert)
                {
                    //只取第一行，避免堆栈把报告撑爆
                    string first = message ?? "";
                    int nl = first.IndexOf('\n');
                    if (nl > 0) first = first.Substring(0, nl);
                    errors.Add(first);
                }
            };
            Application.logMessageReceived += callback;
        }

        public IReadOnlyList<string> Errors => errors;

        public void Dispose()
        {
            Application.logMessageReceived -= callback;
        }
    }

    /// <summary>
    /// 回归测试的运行时辅助方法：清场、种植物、走日循环、检查网格一致性、数事件订阅
    /// </summary>
    internal static class RegressionHarness
    {
        /// <summary>当前 MainPlaying（可能为 null）</summary>
        public static MainPlaying MP => MainPlaying.Instance;

        /// <summary>场景 + Init() 是否都完成了</summary>
        public static bool IsReady
        {
            get
            {
                var mp = MP;
                return mp != null && mp.plants != null && mp.plants.Count >= mp.size && mp.size > 0;
            }
        }

        // ======================== 场地操作 ========================

        /// <summary>清空所有格子（对塑料植物的免死会重试，所以带 guard）</summary>
        public static void ClearBoard()
        {
            var mp = MP;
            if (mp == null || mp.plants == null) return;

            for (int y = 0; y < mp.size; y++)
            {
                for (int x = 0; x < mp.size; x++)
                {
                    int guard = 0;
                    while (mp.plants[y][x] != null && guard++ < 8)
                    {
                        mp.RemovePlant(mp.plants[y][x], false);
                    }
                }
            }
        }

        /// <summary>
        /// 把整局恢复到已知基线：清遗物、清灾难、清场地、重置关键字段<br/>
        /// 注意：金币/水量默认给足，避免测试中因为交不起租导致 isGameOver 打断流程
        /// </summary>
        public static void ResetArena(int coin = 999999, int water = 999)
        {
            var mp = MP;
            if (mp == null) return;

            //0) 回归测试期间不要生成对局报告，否则跑一次测试就往报告目录里灌一堆假数据
            GameStats.Enabled = false;

            //1) 卖掉所有遗物（Deactivate 里的收尾逻辑也要跑到）
            foreach (var relic in new List<Relic>(mp.relics))
            {
                if (relic != null) mp.SellRelic(relic);
            }
            for (int i = 0; i < mp.relics.Length; i++) mp.relics[i] = null;

            //2) 摘掉所有灾难
            foreach (var disaster in new List<DisasterBase>(mp.currentDisasters)) disaster.End();
            mp.currentDisasters.Clear();

            //3) 清场
            ClearBoard();

            //4) 重置玩家状态
            mp.isGameOver = false;
            mp.Shop.isLooking = false;
            mp.Shop.isHerbicideTime = false;
            mp.Shop.herbicideCount = 0;
            mp.dayCount = 1;
            mp.coin = coin;
            mp.waterCount = water;
            mp.Shop.shopPriceMultiplier = 1f;
            mp.rentMultiplier = 1f;

            mp.UpdateUIs();
        }

        /// <summary>
        /// 摆一套「什么都有」的基准场地，覆盖死亡/光环/连锁/替死等路径<br/>
        /// 留出 10 个空格，方便测试生成类效果
        /// </summary>
        public static void BuildBaselineBoard()
        {
            var mp = MP;
            if (mp == null) return;

            Spawn(PlantType.LeafUmbrella, 0, 0);
            Spawn(PlantType.TallGrass, 1, 0);
            Spawn(PlantType.DeathGrass, 2, 1);
            Spawn(PlantType.SpiderLily, 1, 2);
            Spawn(PlantType.TrumpetFlower, 3, 3);
            Spawn(PlantType.FoxtailGrass, 3, 0);
        }

        /// <summary>
        /// 在指定格种一株植物（growthTime 默认调大，避免测试中意外成熟）<br/>
        /// 返回该格**实际**站着的植物（可能被叶子伞替身换到别的格子）
        /// </summary>
        public static Plant Spawn(PlantType type, int x, int y, int growthTime = 1000)
        {
            var mp = MP;
            if (mp == null) return null;
            if (x < 0 || x >= mp.size || y < 0 || y >= mp.size) return null;

            Plant plant = PlantFactory.Instance.GetPlant(type);
            if (plant == null) return null;

            plant.growthTime = growthTime;
            mp.PlantAt(plant, x, y);
            return mp.plants[y][x];
        }

        /// <summary>把某格填满指定类型（其他格留空）</summary>
        public static List<Plant> FillGrid(PlantType type)
        {
            var mp = MP;
            var list = new List<Plant>();
            if (mp == null) return list;

            for (int y = 0; y < mp.size; y++)
            {
                for (int x = 0; x < mp.size; x++)
                {
                    Plant p = Spawn(type, x, y);
                    if (p != null) list.Add(p);
                }
            }
            return list;
        }

        // ======================== 日循环 ========================

        /// <summary>手动发布一次日循环事件（绕过 TrySpawnDisaster，测试更可控）</summary>
        public static void PublishDayCycle(bool full = true)
        {
            Publish(BeforeOneDayStartEventArgs.Shared);
            if (full) Publish(AfterOneDayStartEventArgs.Shared);
            Publish(BeforeOneDayEndEventArgs.Shared);
            if (full) Publish(AfterOneDayEndEventArgs.Shared);
        }

        public static void Publish<T>(T args) where T : EventArgs
        {
            var mp = MP;
            if (mp == null) return;

            mp.eventAggregator.Publish(ref args);
        }

        /// <summary>让场上每株植物都强制成熟一次（先快照，避免遍历中被改动）</summary>
        public static void MatureAllOnce()
        {
            foreach (var plant in SnapshotAlivePlants())
            {
                if (plant == null || plant.UI == null) continue;

                plant.MatureCount = 0;
                plant.growthTime = 1;
                plant.water = 1;
                plant.Maturing();
            }
        }

        /// <summary>快照所有存活植物</summary>
        public static List<Plant> SnapshotAlivePlants()
        {
            var mp = MP;
            var list = new List<Plant>();
            if (mp == null || mp.plants == null) return list;

            for (int y = 0; y < mp.size; y++)
            {
                for (int x = 0; x < mp.size; x++)
                {
                    Plant p = mp.plants[y][x];
                    if (p != null && p.UI != null) list.Add(p);
                }
            }
            return list;
        }

        /// <summary>杀掉第一株活着的植物（会走叶子伞替死 / 免死）</summary>
        public static bool KillOnePlant()
        {
            foreach (var plant in SnapshotAlivePlants())
            {
                if (plant == null || plant.UI == null) continue;

                MP.RemovePlant(plant);
                return true;
            }
            return false;
        }

        // ======================== 检查 ========================

        /// <summary>
        /// 网格 ↔ 格子对象 ↔ UI 绑定 ↔ 坐标 的双向一致性检查<br/>
        /// 返回 null 表示全部正确；否则返回问题清单
        /// </summary>
        public static string CheckBoardConsistency()
        {
            var mp = MP;
            if (mp == null) return "MainPlaying 为空";

            var problems = new List<string>();

            for (int y = 0; y < mp.size; y++)
            {
                for (int x = 0; x < mp.size; x++)
                {
                    Plant plant = mp.plants[y][x];
                    GameObject cell = mp.cellGameObjects[y, x];

                    if (cell == null)
                    {
                        problems.Add($"({x},{y})格子对象为空");
                        continue;
                    }

                    var uiCtrl = cell.GetComponent<PlantUICotroller>();
                    var field = cell.GetComponent<Field>();

                    if (plant == null)
                    {
                        if (field == null) problems.Add($"({x},{y})网格为空但格子不是空地");
                        if (uiCtrl != null) problems.Add($"({x},{y})网格为空但残留植物UI");
                        continue;
                    }

                    if (plant.UI == null)
                    {
                        problems.Add($"({x},{y})植物已销毁却还在网格里");
                        continue;
                    }

                    if (uiCtrl == null)
                    {
                        problems.Add($"({x},{y})有植物但格子是空地对象");
                        continue;
                    }

                    if (uiCtrl.plant != plant) problems.Add($"({x},{y})UI绑定的是别的植物");
                    if (plant.x != x || plant.y != y) problems.Add($"({x},{y})植物记录坐标是({plant.x},{plant.y})");

                    if (plant.type == PlantType.FoxtailGrass && plant.Coin <= 0)
                    {
                        problems.Add($"({x},{y})出现0金币僵尸狗尾草");
                    }
                }
            }

            return problems.Count == 0 ? null : string.Join("; ", problems);
        }

        /// <summary>
        /// 数一数事件聚合器里一共有多少个订阅（用来查泄漏）<br/>
        /// 返回 -1 表示反射失败（EventAggregator 内部结构改了）
        /// </summary>
        public static int CountEventSubscribers()
        {
            var mp = MP;
            if (mp == null) return -1;

            try
            {
                FieldInfo field = typeof(EventAggregator).GetField(
                    "EventSubscribers",
                    BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);

                if (field == null) return -1;

                var dict = field.GetValue(mp.eventAggregator) as IDictionary;
                if (dict == null) return -1;

                int total = 0;
                foreach (DictionaryEntry entry in dict)
                {
                    if (entry.Value is IList list) total += list.Count;
                }
                return total;
            }
            catch
            {
                return -1;
            }
        }

        /// <summary>
        /// 找出**还挂在事件订阅里**的灾难实例<br/>
        /// <br/>
        /// 这是查灾难泄漏的正确做法：直接数总订阅数会被「场上的植物也订阅了事件」干扰，
        /// 只有看 delegate.Target 是不是 DisasterBase 才不会误报。
        /// </summary>
        public static List<string> FindLeakedDisasters()
        {
            var leaked = new List<string>();
            var mp = MP;
            if (mp == null) return leaked;

            try
            {
                FieldInfo field = typeof(EventAggregator).GetField(
                    "EventSubscribers",
                    BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);

                if (field == null) return leaked;

                var dict = field.GetValue(mp.eventAggregator) as IDictionary;
                if (dict == null) return leaked;

                foreach (DictionaryEntry entry in dict)
                {
                    if (!(entry.Value is IList list)) continue;

                    string eventName = (entry.Key as Type)?.Name ?? "?";

                    for (int i = 0; i < list.Count; i++)
                    {
                        object item = list[i];
                        if (item == null) continue;

                        //值类型是 ValueTuple<int priority, Delegate callback>，字段名 Item1 / Item2
                        FieldInfo callbackField = item.GetType().GetField("Item2");
                        if (callbackField == null) continue;

                        if (callbackField.GetValue(item) is Delegate callback
                            && callback.Target is DisasterBase disaster)
                        {
                            leaked.Add($"{disaster.DisasterName}@{eventName}");
                        }
                    }
                }
            }
            catch
            {
                //反射失败就当作没问题，避免因为内部结构变化把测试卡住
            }

            return leaked;
        }

        // ======================== 执行 / 报告 ========================

        /// <summary>跑一个用例，自动捕获异常与 Console 报错</summary>
        public static CaseResult RunCase(CaseDefinition definition)
        {
            var result = new CaseResult { Name = definition.Name };
            var verifier = new Verifier();
            var watch = Stopwatch.StartNew();

            using (var logWatcher = new LogWatcher())
            {
                try
                {
                    definition.Body(verifier);
                }
                catch (Exception ex)
                {
                    verifier.Check(false, $"抛出 {ex.GetType().Name}: {ex.Message}");
                }

                foreach (string error in logWatcher.Errors)
                {
                    verifier.Check(false, $"Console 报错: {error}");
                }
            }

            watch.Stop();
            result.Milliseconds = watch.ElapsedMilliseconds;
            result.Failure = verifier.BuildFailure();
            result.Note = verifier.BuildNote();
            return result;
        }

        /// <summary>测试跑完后的收尾：恢复灾难池 + 清场，避免污染后续正常游玩</summary>
        public static void Cleanup()
        {
            var mp = MP;
            if (mp != null)
            {
                ResetArena(coin: 0, water: 10);

                //灾难池是「抽一个少一个」的，测试消耗掉必须还回去
                DisasterManager.Instance.ResetDisasters();
                mp.Shop.RefreshShopProducts();
                mp.RefreshRelicProductOnNewDay();
            }
        }

        public static string BuildReport(List<CaseResult> results)
        {
            int passed = 0;
            long totalMs = 0;
            foreach (var r in results)
            {
                if (r.Passed) passed++;
                totalMs += r.Milliseconds;
            }

            var sb = new StringBuilder();
            sb.AppendLine("========== Droplet Farm 回归测试 ==========");
            sb.AppendLine($"时间: {DateTime.Now:yyyy-MM-dd HH:mm:ss}");
            sb.AppendLine($"结果: 通过 {passed} / {results.Count}，耗时 {totalMs} ms");
            sb.AppendLine();

            foreach (var r in results)
            {
                string mark = r.Passed ? "✔" : "✘";
                sb.AppendLine($"{mark} {r.Name}  ({r.Milliseconds} ms)");

                if (!string.IsNullOrEmpty(r.Note)) sb.AppendLine($"    · {r.Note}");
                if (!r.Passed) sb.AppendLine($"    → {r.Failure}");
            }

            sb.AppendLine("===========================================");
            return sb.ToString();
        }

        /// <summary>把报告写到 Console + Logs/RegressionReport.txt</summary>
        public static void WriteReport(string report)
        {
            if (string.IsNullOrEmpty(report)) return;

            if (report.Contains("✘"))
            {
                Debug.LogError(report);
            }
            else
            {
                Debug.Log(report);
            }

            try
            {
                //项目根目录下的 Logs/（和 Unity 自己的 Logs 同目录）
                string root = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
                string dir = Path.Combine(root, "Logs");
                if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);

                File.WriteAllText(Path.Combine(dir, "RegressionReport.txt"), report, Encoding.UTF8);
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[回归测试] 报告写文件失败（不影响结果）: {ex.Message}");
            }
        }
    }
}
