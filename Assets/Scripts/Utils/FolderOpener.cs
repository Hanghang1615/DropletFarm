using System;
using System.IO;
using UnityEngine;

/// <summary>
/// 打开文件夹的工具（跨平台）<br/>
/// <br/>
/// <b>为什么单独抽出来</b>：项目的存档、对局报告都要「打开所在文件夹」，
/// 而 Windows 上这件事有好几个坑，集中在一处改最不容易再踩。<br/>
/// <br/>
/// ⚠ <b>两个已知错误写法，都别再用了</b>：
/// <list type="number">
/// <item><c>EditorUtility.RevealInFinder(folder)</c> —— Windows 上等价于 <c>explorer /select,</c>，
///   对**文件夹**传进去只会打开它的**父目录**并高亮选中它。</item>
/// <item><c>Process.Start("explorer.exe", "\"path\"")</c> —— Mono 会再转义一次引号，
///   explorer 拿到的路径是坏的，于是退回默认目录（用户看到的就是打开了「文档」文件夹）。</item>
/// </list>
/// 正确做法是 <c>Application.OpenURL(file:// URI)</c>：Unity 在 Windows 上走 ShellExecute，
/// 由系统按默认关联打开目录，参数不经过 Mono 的引号处理。
/// </summary>
public static class FolderOpener
{
    /// <summary>
    /// 打开某个文件夹（不存在就先创建）<br/>
    /// 失败只在控制台报错，不抛异常
    /// </summary>
    public static void Open(string folder)
    {
        if (string.IsNullOrEmpty(folder)) return;

        try
        {
            //统一成绝对路径 + Windows 反斜杠，避免 persistentDataPath 的正斜杠混进来
            string full = Path.GetFullPath(folder);

            if (!Directory.Exists(full))
            {
                //报告/存档目录都允许「还没东西时点一下先看看」
                Directory.CreateDirectory(full);
            }

            //new Uri(...).AbsoluteUri 会自动转义空格等字符，
            //拼出 file:///C:/Users/PC/AppData/LocalLow/DefaultCompany/Droplet%20Farm/Reports
            string uri = new Uri(full).AbsoluteUri;

            Application.OpenURL(uri);
        }
        catch (Exception ex)
        {
            Debug.LogError($"[文件夹] 打开失败 {folder}：{ex.Message}");
        }
    }
}
