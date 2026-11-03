using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace DropletFarm.EditorTools
{
    /// <summary>
    /// 存档清理工具<br/>
    /// <br/>
    /// 把 <see cref="Application.persistentDataPath"/> 下所有 <c>*.json</c> 移走，
    /// 让游戏回到「全新玩家」状态（图鉴 0 解锁、只有开局自动种下的玉米和杂草）。<br/>
    /// <br/>
    /// <b>自动执行</b>：<see cref="SaveDataResetPreprocessor"/> 会在每次打包前调用它；<br/>
    /// 用菜单 <c>Tools/Droplet Farm/存档/打包时自动清空存档</c> 可以关掉。<br/>
    /// <br/>
    /// <b>为什么扫全部 json 而不是写死 playerdata.json</b>：以后新增别的存档文件也能一起清掉。<br/>
    /// <br/>
    /// ⚠ <b>边界说明</b>：这里清的是**开发机**上的 persistentDataPath。
    /// 玩家自己电脑上的存档位于他们自己的用户目录，这里碰不到 ——
    /// 所以每次打包都清档，效果是「你自己拿到的包永远是全新开局」，
    /// 而玩家升级版本时不会被抹掉进度。若要在版本更新时重置玩家存档，
    /// 需要在 <see cref="PlayerSaveData.version"/> 上加运行时的版本迁移逻辑，不是这里的事。
    /// </summary>
    internal static class SaveDataReset
    {
        private const string MenuRoot = "Tools/Droplet Farm/存档/";

        /// <summary>「打包时自动清空存档」的 EditorPrefs 开关，默认开</summary>
        private const string AutoResetKey = "DropletFarm.SaveDataReset.OnBuild";

        /// <summary>
        /// 备份目录名。<br/>
        /// 特意放在存档目录的**父级**（…/LocalLow/DefaultCompany/_DropletFarmSaveBackup），
        /// 这样它不在 persistentDataPath 内，既不会被 <c>*.json</c> 扫描误删，
        /// 也不会被游戏读到。
        /// </summary>
        private const string BackupFolderName = "_DropletFarmSaveBackup";

        /// <summary>游戏数据目录（编辑器和打包产物指向同一个位置）</summary>
        private static string SaveFolder => Application.persistentDataPath;

        // ==================================================================
        // 对外
        // ==================================================================

        /// <summary>打包时是否自动清空存档（默认开）</summary>
        public static bool AutoResetOnBuild
        {
            get => EditorPrefs.GetBool(AutoResetKey, true);
            set => EditorPrefs.SetBool(AutoResetKey, value);
        }

        /// <summary>存档文件总数（清空前统计用）</summary>
        public static int CountJsonFiles() => CollectJsonFiles().Count;

        /// <summary>
        /// 清空全部 json 存档，并把编辑器内存里的图鉴数据一并重置
        /// </summary>
        /// <param name="backupDir">备份到了哪里；<paramref name="deletePermanently"/> 为 true 时为 null</param>
        /// <param name="deletePermanently">true = 直接删除；false = 先移到备份目录</param>
        /// <returns>处理掉的文件数</returns>
        public static int ResetAll(out string backupDir, bool deletePermanently = false)
        {
            backupDir = null;

            List<string> files = CollectJsonFiles();

            //先备份（默认行为），备份失败就退化成直接删
            if (!deletePermanently && files.Count > 0)
            {
                try
                {
                    backupDir = BuildBackupDir();
                    Directory.CreateDirectory(backupDir);

                    for (int i = 0; i < files.Count; i++)
                    {
                        string dest = Path.Combine(backupDir, Path.GetFileName(files[i]));

                        //不同子目录可能有同名 json，加序号避免 Move 覆盖
                        if (File.Exists(dest))
                            dest = Path.Combine(backupDir, i + "_" + Path.GetFileName(files[i]));

                        File.Move(files[i], dest);
                    }
                }
                catch (Exception ex)
                {
                    Debug.LogError($"[存档] 备份失败，改为直接删除：{ex.Message}");
                    backupDir = null;
                    deletePermanently = true;
                }
            }

            if (deletePermanently)
            {
                foreach (string f in files)
                {
                    try { File.Delete(f); }
                    catch (Exception ex) { Debug.LogError($"[存档] 删除失败 {f}：{ex.Message}"); }
                }
            }

            ResetInMemory();

            return files.Count;
        }

        // ==================================================================
        // 内部
        // ==================================================================

        private static string BuildBackupDir()
        {
            string parent = Path.GetDirectoryName(SaveFolder.TrimEnd('/', '\\'));

            if (string.IsNullOrEmpty(parent))
                parent = SaveFolder;   //理论上不会发生，兜底

            return Path.Combine(parent, BackupFolderName, DateTime.Now.ToString("yyyyMMdd_HHmmss"));
        }

        /// <summary>
        /// 找出存档目录下所有 json（<b>含子目录</b>）。<br/>
        /// 之所以扫全部而不写死 <c>playerdata.json</c>：以后增加别的存档也能一起清掉。
        /// </summary>
        private static List<string> CollectJsonFiles()
        {
            var list = new List<string>();

            if (!Directory.Exists(SaveFolder)) return list;

            try
            {
                list.AddRange(Directory.GetFiles(SaveFolder, "*.json", SearchOption.AllDirectories));
            }
            catch (Exception ex)
            {
                Debug.LogError($"[存档] 扫描存档目录失败：{ex.Message}");
            }

            return list;
        }

        /// <summary>
        /// 让编辑器里的 CodexManager 丢掉内存状态<br/>
        /// 不重置的话，当前这次编辑器会话里图鉴还显示旧的解锁数
        /// </summary>
        private static void ResetInMemory()
        {
            try
            {
                //ResetAll 会清内存 + 写一个空存档 + 触发 Changed 让图鉴 UI 立刻刷新
                CodexManager.Instance.ResetAll();
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[存档] 重置内存中的图鉴数据失败：{ex.Message}");
            }
        }

        // ==================================================================
        // 菜单
        // ==================================================================

        [MenuItem(MenuRoot + "清空本地存档（恢复新玩家）", priority = 0)]
        private static void MenuResetWithBackup()
        {
            int count = CountJsonFiles();

            if (count == 0)
            {
                EditorUtility.DisplayDialog("存档", "没找到 json 存档，已经是全新玩家状态了。", "好");
                return;
            }

            if (!EditorUtility.DisplayDialog(
                    "清空本地存档",
                    $"找到 {count} 个 json 存档。\n\n" +
                    "它们会被移到备份文件夹，图鉴恢复为全新玩家状态。\n\n继续？",
                    "清空", "取消"))
                return;

            string backupDir;
            int n = ResetAll(out backupDir);

            EditorUtility.DisplayDialog(
                "清空本地存档",
                $"已清空 {n} 个存档文件。\n\n备份位置：\n{backupDir}",
                "好");
        }

        [MenuItem(MenuRoot + "打包时自动清空存档", priority = 20)]
        private static void MenuToggleAutoReset()
        {
            AutoResetOnBuild = !AutoResetOnBuild;
            Debug.Log($"[存档] 打包时自动清空存档：{(AutoResetOnBuild ? "开" : "关")}");
        }

        [MenuItem(MenuRoot + "打包时自动清空存档", validate = true)]
        private static bool MenuToggleAutoResetValidate()
        {
            Menu.SetChecked(MenuRoot + "打包时自动清空存档", AutoResetOnBuild);
            return true;
        }

        [MenuItem(MenuRoot + "打开存档文件夹", priority = 30)]
        private static void MenuOpenSaveFolder()
        {
            if (!Directory.Exists(SaveFolder)) Directory.CreateDirectory(SaveFolder);
            OpenDirectory(SaveFolder);
        }

        [MenuItem(MenuRoot + "打开存档备份文件夹", priority = 31)]
        private static void MenuOpenBackupFolder()
        {
            string parent = Path.GetDirectoryName(SaveFolder.TrimEnd('/', '\\'));
            string backupRoot = Path.Combine(parent ?? SaveFolder, BackupFolderName);

            if (!Directory.Exists(backupRoot))
            {
                EditorUtility.DisplayDialog("存档", "还没有任何备份。", "好");
                return;
            }

            OpenDirectory(backupRoot);
        }

        /// <summary>
        /// 直接进入某个目录<br/>
        /// 具体坑见 <see cref="FolderOpener"/>（这里只是编辑器侧的薄封装）
        /// </summary>
        internal static void OpenDirectory(string folder)
        {
            FolderOpener.Open(folder);
        }
    }

    /// <summary>
    /// 对局报告的菜单项（和存档分开一个子目录，避免和存档操作混淆）
    /// </summary>
    internal static class ReportMenu
    {
        private const string MenuRoot = "Tools/Droplet Farm/对局报告/";

        [MenuItem(MenuRoot + "打开报告文件夹", priority = 0)]
        private static void MenuOpenReportFolder()
        {
            GameReportWriter.OpenFolder();
        }

        [MenuItem(MenuRoot + "一键删除所有对局记录", priority = 20)]
        private static void MenuDeleteAllReports()
        {
            int count = GameReportWriter.CountReports();

            if (count == 0)
            {
                EditorUtility.DisplayDialog("对局报告", "报告文件夹里没有对局记录。", "好");
                return;
            }

            if (!EditorUtility.DisplayDialog(
                    "删除所有对局记录",
                    $"报告文件夹里有 {count} 份对局记录，将全部删除（json 和 txt 一起）。\n\n" +
                    "这些文件只用于事后查看，删掉不会影响游戏存档和图鉴。\n\n继续？",
                    "删除", "取消"))
                return;

            int deleted = GameReportWriter.DeleteAllReports();

            EditorUtility.DisplayDialog("删除所有对局记录", $"已删除 {deleted} 个文件。", "好");
        }
    }

    /// <summary>
    /// 打包前自动清空存档<br/>
    /// 保证每次打出来的包在开发机上都是「全新玩家」状态，不用手动删文件。<br/>
    /// <br/>
    /// 实现的是 Unity 的打包钩子 <see cref="IPreprocessBuildWithReport"/>，
    /// 在 Build / Build and Run 开始前执行。<br/>
    /// 不想清的时候用菜单 <c>Tools/Droplet Farm/存档/打包时自动清空存档</c> 关掉。
    /// </summary>
    public class SaveDataResetPreprocessor : IPreprocessBuildWithReport
    {
        /// <summary>尽量排在最前面，避免别的 preprocess 提前读到旧存档</summary>
        public int callbackOrder => -1000;

        public void OnPreprocessBuild(BuildReport report)
        {
            if (!SaveDataReset.AutoResetOnBuild)
            {
                Debug.Log("[存档] 「打包时自动清空存档」已关闭，跳过。");
                return;
            }

            //⚠ preprocess 阶段 summary.outputPath 可能还是空字符串，别直接拿它拼
            string target = string.IsNullOrEmpty(report.summary.outputPath)
                ? report.summary.platform.ToString()
                : $"{report.summary.platform} → {report.summary.outputPath}";

            int count = SaveDataReset.CountJsonFiles();

            if (count == 0)
            {
                Debug.Log($"[存档] 打包前检查（{target}）：没有 json 存档，已是全新玩家状态。");
                return;
            }

            string backupDir;
            int n = SaveDataReset.ResetAll(out backupDir);

            Debug.Log($"[存档] 打包前已清空 {n} 个存档文件（{target}）" +
                      (string.IsNullOrEmpty(backupDir)
                          ? "，未保留备份"
                          : $"\n[存档] 备份在：{backupDir}"));
        }
    }
}
