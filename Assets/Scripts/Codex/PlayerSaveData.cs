using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 图鉴里的一条「已解锁」记录<br/>
/// <b>id</b> 是枚举名（稳定，改名不影响），<b>name</b> 是中文名（方便人直接看 json）
/// </summary>
[System.Serializable]
public class CodexEntryRecord
{
    public string id;
    public string name;

    public CodexEntryRecord() { }

    public CodexEntryRecord(string id, string name)
    {
        this.id = id;
        this.name = name;
    }
}

/// <summary>
/// 玩家本地存档的根对象（目前只有图鉴）<br/>
/// <br/>
/// 字段都用简单的 <see cref="List{T}"/> + 可读字符串，<br/>
/// 这样存出来的 json 人可以直接读懂，以后加字段也只需要在这里补一个 public 字段。
/// </summary>
[System.Serializable]
public class PlayerSaveData
{
    /// <summary>存档格式版本，以后改结构时用来做兼容</summary>
    public int version = 1;

    /// <summary>已解锁的植物</summary>
    public List<CodexEntryRecord> plants = new();

    /// <summary>已解锁的遗物</summary>
    public List<CodexEntryRecord> relics = new();

    /// <summary>已解锁的灾难</summary>
    public List<CodexEntryRecord> disasters = new();
}
