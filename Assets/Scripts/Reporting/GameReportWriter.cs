using System;
using System.IO;
using System.Text;
using UnityEngine;

/// <summary>
/// 把 <see cref="RunReport"/> 落盘成 <b>json + txt</b> 两个文件<br/>
/// <br/>
/// <b>目录</b>：<c>Application.persistentDataPath/Reports/</c>
/// （Windows 编辑器下是
/// <c>C:\Users\&lt;用户名&gt;\AppData\LocalLow\DefaultCompany\Droplet Farm\Reports</c>）<br/>
/// 特意放在存档目录的<b>子文件夹</b>里：玩家想清报告时不会误删存档。<br/>
/// <br/>
/// <b>文件名</b>：<c>dropletFarm2026_11_1_13_26_31.json</c> / <c>.txt</c>（月/日/时/分/秒都不补零）
/// </summary>
public static class GameReportWriter
{
    /// <summary>报告子文件夹名</summary>
    public const string FolderName = "Reports";

    /// <summary>报告文件名前缀</summary>
    public const string FilePrefix = "dropletFarm";

    /// <summary>报告目录（不存在就创建）</summary>
    public static string ReportFolder
    {
        get
        {
            string folder = Path.Combine(Application.persistentDataPath, FolderName);

            try
            {
                if (!Directory.Exists(folder)) Directory.CreateDirectory(folder);
            }
            catch (Exception ex)
            {
                Debug.LogError($"[报告] 创建报告目录失败：{ex.Message}");
            }

            return folder;
        }
    }

    /// <summary>最近一次成功写出的报告（调试/测试时方便确认路径）</summary>
    public static string LastWrittenPath { get; private set; } = "";

    // ==================================================================

    /// <summary>
    /// 生成并写出报告。<b>失败不影响游戏</b>（内部全部 try/catch）
    /// </summary>
    /// <returns>写出的 txt 路径；失败返回空串</returns>
    public static string Write(RunReport report)
    {
        if (report == null) return "";

        try
        {
            string folder = ReportFolder;
            DateTime now = DateTime.Now;

            string baseName = BuildBaseName(now);
            string basePath = Path.Combine(folder, baseName);

            //同一秒内连续结算两次：加序号，别互相覆盖
            int suffix = 1;
            while (File.Exists(basePath + ".txt") || File.Exists(basePath + ".json"))
            {
                suffix++;
                basePath = Path.Combine(folder, $"{baseName}_{suffix}");
            }

            string txtPath = basePath + ".txt";
            string jsonPath = basePath + ".json";

            //---- txt：带 BOM 的 UTF-8，记事本打开中文不会乱码 ----
            File.WriteAllText(txtPath, GameReportText.Build(report), new UTF8Encoding(true));

            //---- json：不带 BOM，方便任何语言的解析器读 ----
            File.WriteAllText(jsonPath, JsonUtility.ToJson(report, prettyPrint: true), new UTF8Encoding(false));

            LastWrittenPath = txtPath;
            Debug.Log($"[报告] 已生成：{txtPath}");

            return txtPath;
        }
        catch (Exception ex)
        {
            Debug.LogError($"[报告] 写出报告失败：{ex}");
            return "";
        }
    }

    /// <summary>
    /// 文件名主体（不含扩展名），如 <c>dropletFarm2026_11_1_13_26_31</c><br/>
    /// 月/日/时/分/秒<b>不补零</b>，与约定一致
    /// </summary>
    public static string BuildBaseName(DateTime time)
    {
        return $"{FilePrefix}{time.Year}_{time.Month}_{time.Day}_{time.Hour}_{time.Minute}_{time.Second}";
    }

    // ==================================================================

    /// <summary>
    /// 打开报告文件夹（主界面按钮用）<br/>
    /// 具体坑见 <see cref="FolderOpener"/>
    /// </summary>
    public static void OpenFolder()
    {
        FolderOpener.Open(ReportFolder);
    }

    /// <summary>报告目录里已有的报告数量（txt 计）</summary>
    public static int CountReports()
    {
        try
        {
            string folder = ReportFolder;
            if (!Directory.Exists(folder)) return 0;

            return Directory.GetFiles(folder, "*.txt", SearchOption.TopDirectoryOnly).Length;
        }
        catch (Exception ex)
        {
            Debug.LogWarning($"[报告] 统计报告数量失败：{ex.Message}");
            return 0;
        }
    }

    /// <summary>
    /// 删除报告目录里的所有文件（json + txt）<br/>
    /// 返回删掉的文件数
    /// </summary>
    public static int DeleteAllReports()
    {
        int deleted = 0;

        try
        {
            string folder = ReportFolder;
            if (!Directory.Exists(folder)) return 0;

            foreach (string file in Directory.GetFiles(folder, "*", SearchOption.TopDirectoryOnly))
            {
                try
                {
                    File.Delete(file);
                    deleted++;
                }
                catch (Exception ex)
                {
                    Debug.LogError($"[报告] 删除失败 {file}：{ex.Message}");
                }
            }
        }
        catch (Exception ex)
        {
            Debug.LogError($"[报告] 删除对局记录失败：{ex.Message}");
        }

        return deleted;
    }
}
