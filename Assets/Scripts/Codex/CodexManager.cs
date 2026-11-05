using System.Collections.Generic;
using System.IO;
using UnityEngine;

/// <summary>
/// 玩家本地存档（目前只负责图鉴解锁记录）<br/>
/// <br/>
/// <b>存档位置</b>：<c>Application.persistentDataPath/playerdata.json</c><br/>
/// Windows 编辑器下大约是：<br/>
/// <c>C:\Users\&lt;用户名&gt;\AppData\LocalLow\DefaultCompany\Droplet Farm\playerdata.json</c><br/>
/// <br/>
/// 存成 json 是刻意的：玩家/开发者都能直接用记事本打开看懂、手动改。
/// </summary>
public class CodexManager
{
    public static CodexManager Instance { get; } = new CodexManager();

    /// <summary>存档文件名</summary>
    private const string SaveFileName = "playerdata.json";

    /// <summary>存档完整路径</summary>
    public static string SavePath => Path.Combine(Application.persistentDataPath, SaveFileName);

    private PlayerSaveData data;

    /// <summary>已解锁的植物（按 id 快速查询）</summary>
    private readonly HashSet<string> plantIds = new();

    /// <summary>已解锁的遗物</summary>
    private readonly HashSet<string> relicIds = new();

    /// <summary>已解锁的灾难</summary>
    private readonly HashSet<string> disasterIds = new();

    /// <summary>是否已经把存档读进内存</summary>
    private bool loaded;

    /// <summary>图鉴解锁记录发生变化（UI 刷新用）</summary>
    public event System.Action Changed;

    private CodexManager() { }

    // ==================================================================
    // 读档 / 存档
    // ==================================================================

    /// <summary>
    /// 确保存档已加载（任何查询/写入前都会自动调一次）
    /// </summary>
    public void EnsureLoaded()
    {
        if (loaded) return;
        Load();
    }

    /// <summary>
    /// 从磁盘读取存档；文件不存在或格式坏了就当作全新存档（不会抛异常）
    /// </summary>
    public void Load()
    {
        loaded = true;

        data = new PlayerSaveData();
        plantIds.Clear();
        relicIds.Clear();
        disasterIds.Clear();

        try
        {
            if (!File.Exists(SavePath))
            {
                //首次游玩：先落一个空存档，方便玩家立刻找到这个文件
                Save();
                return;
            }

            string json = File.ReadAllText(SavePath);
            PlayerSaveData read = JsonUtility.FromJson<PlayerSaveData>(json);

            if (read != null) data = read;
        }
        catch (System.Exception ex)
        {
            Debug.LogWarning($"[图鉴] 读取存档失败，按空存档处理：{ex.Message}");
            data = new PlayerSaveData();
        }

        if (data.plants == null) data.plants = new();
        if (data.relics == null) data.relics = new();
        if (data.disasters == null) data.disasters = new();
        if (data.selectedTribes == null) data.selectedTribes = new();
        if (data.progress < 0) data.progress = 0;

        foreach (var r in data.plants) if (!string.IsNullOrEmpty(r?.id)) plantIds.Add(r.id);
        foreach (var r in data.relics) if (!string.IsNullOrEmpty(r?.id)) relicIds.Add(r.id);
        foreach (var r in data.disasters) if (!string.IsNullOrEmpty(r?.id)) disasterIds.Add(r.id);
    }

    /// <summary>
    /// 把内存里的记录写回磁盘
    /// </summary>
    public void Save()
    {
        try
        {
            string dir = Path.GetDirectoryName(SavePath);
            if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir)) Directory.CreateDirectory(dir);

            //缩进一下，玩家用记事本打开更好看
            File.WriteAllText(SavePath, JsonUtility.ToJson(data, prettyPrint: true));
        }
        catch (System.Exception ex)
        {
            Debug.LogWarning($"[图鉴] 写入存档失败：{ex.Message}");
        }
    }

    /// <summary>
    /// 清空所有解锁记录（调试用）
    /// </summary>
    public void ResetAll()
    {
        EnsureLoaded();

        data = new PlayerSaveData();
        plantIds.Clear();
        relicIds.Clear();
        disasterIds.Clear();

        Save();
        Changed?.Invoke();
    }

    // ==================================================================
    // 进度（内容解锁批次）—— 由 PlayerProgress 统一读，外部不要直接调这些
    // ==================================================================

    /// <summary>
    /// 已通关次数（= 内容解锁进度），见 <see cref="PlayerProgress"/>
    /// </summary>
    public int GetProgress()
    {
        EnsureLoaded();
        return data.progress;
    }

    /// <summary>写入进度（值没变就不写盘）</summary>
    public void SetProgress(int value)
    {
        EnsureLoaded();

        if (value < 0) value = 0;
        if (data.progress == value) return;

        data.progress = value;
        Save();
        Changed?.Invoke();
    }

    /// <summary>上次选的流派（枚举名列表的副本；没选过时为空）</summary>
    public List<string> GetSelectedTribes()
    {
        EnsureLoaded();

        return data.selectedTribes != null
            ? new List<string>(data.selectedTribes)
            : new List<string>();
    }

    /// <summary>保存本局选的流派（枚举名）</summary>
    public void SetSelectedTribes(System.Collections.Generic.IEnumerable<string> names)
    {
        EnsureLoaded();

        data.selectedTribes ??= new List<string>();
        data.selectedTribes.Clear();
        if (names != null) data.selectedTribes.AddRange(names);

        Save();
    }

    // ==================================================================
    // 解锁
    // ==================================================================

    /// <summary>植物被种下：解锁该植物</summary>
    public void UnlockPlant(PlantType type)
    {
        //⚠ 必须先 Load：域重载后 data 是 null，下面求值 data.plants 就会 NRE
        EnsureLoaded();
        Unlock(plantIds, data.plants, type.ToString(), PlantDisplayName(type));
    }

    /// <summary>遗物被买下：解锁该遗物</summary>
    public void UnlockRelic(RelicType type)
    {
        EnsureLoaded();
        Unlock(relicIds, data.relics, type.ToString(), RelicDisplayName(type));
    }

    /// <summary>灾难发生：解锁该灾难</summary>
    public void UnlockDisaster(string disasterName)
    {
        if (string.IsNullOrEmpty(disasterName)) return;

        EnsureLoaded();
        Unlock(disasterIds, data.disasters, disasterName, disasterName);
    }

    /// <summary>
    /// 一键解锁全部图鉴（测试用，避免每次打包都要重新玩一遍）
    /// </summary>
    public void UnlockAll()
    {
        EnsureLoaded();

        //一次性解锁一百多项，逐条写盘太慢（实测会卡住好几秒），这里改成批量
        bool prevSuppress = suppressSave;
        suppressSave = true;

        bool changed = false;

        try
        {
            foreach (PlantType t in System.Enum.GetValues(typeof(PlantType)))
            {
                changed |= Unlock(plantIds, data.plants, t.ToString(), PlantDisplayName(t));
            }

            foreach (RelicType t in System.Enum.GetValues(typeof(RelicType)))
            {
                changed |= Unlock(relicIds, data.relics, t.ToString(), RelicDisplayName(t));
            }

            //灾难只有名字没有枚举，直接用一整套原型遍历（对局中池子被抽掉一部分也能拿全）
            foreach (var d in CreateAllDisasterProbes())
            {
                if (d == null) continue;
                changed |= Unlock(disasterIds, data.disasters, d.DisasterName, d.DisasterName);
            }
        }
        finally
        {
            suppressSave = prevSuppress;
        }

        if (changed)
        {
            Save();
            Changed?.Invoke();
        }
    }

    /// <summary>是否正在批量解锁（批量时不在每条上写盘）</summary>
    private bool suppressSave;

    /// <summary>
    /// 通用的「加入解锁集合」：返回是否真的新增了
    /// </summary>
    private bool Unlock(HashSet<string> idSet, List<CodexEntryRecord> list, string id, string displayName)
    {
        EnsureLoaded();

        if (string.IsNullOrEmpty(id)) return false;
        if (!idSet.Add(id)) return false;   //已经解锁过

        list.Add(new CodexEntryRecord(id, displayName));

        //单条解锁立刻写盘（玩家可能随时强退）；批量解锁由调用方统一写一次
        if (!suppressSave)
        {
            Save();
            Changed?.Invoke();
        }

        return true;
    }

    // ==================================================================
    // 查询
    // ==================================================================

    public bool IsPlantUnlocked(PlantType type)
    {
        EnsureLoaded();
        return plantIds.Contains(type.ToString());
    }

    public bool IsRelicUnlocked(RelicType type)
    {
        EnsureLoaded();
        return relicIds.Contains(type.ToString());
    }

    public bool IsDisasterUnlocked(string disasterName)
    {
        EnsureLoaded();
        return !string.IsNullOrEmpty(disasterName) && disasterIds.Contains(disasterName);
    }

    public int UnlockedPlantCount { get { EnsureLoaded(); return plantIds.Count; } }
    public int UnlockedRelicCount { get { EnsureLoaded(); return relicIds.Count; } }
    public int UnlockedDisasterCount { get { EnsureLoaded(); return disasterIds.Count; } }

    // ==================================================================
    // 取名 / 取灾难原型
    // ==================================================================

    /// <summary>植物中文名（从工厂实例上取，带缓存）</summary>
    private readonly Dictionary<PlantType, string> plantNameCache = new();

    private string PlantDisplayName(PlantType type)
    {
        if (plantNameCache.TryGetValue(type, out string cached)) return cached;

        string name = type.ToString();

        try
        {
            Plant p = PlantFactory.Instance.GetPlant(type);
            if (p != null && !string.IsNullOrEmpty(p.name)) name = p.name;
        }
        catch (System.Exception ex)
        {
            Debug.LogWarning($"[图鉴] 取植物名失败 {type}：{ex.Message}");
        }

        plantNameCache[type] = name;
        return name;
    }

    /// <summary>遗物中文名（从工厂实例上取，带缓存）</summary>
    private readonly Dictionary<RelicType, string> relicNameCache = new();

    private string RelicDisplayName(RelicType type)
    {
        if (relicNameCache.TryGetValue(type, out string cached)) return cached;

        string name = type.ToString();

        try
        {
            Relic r = RelicFactory.Instance.GetRelic(type);
            if (r != null && !string.IsNullOrEmpty(r.name)) name = r.name;
        }
        catch (System.Exception ex)
        {
            Debug.LogWarning($"[图鉴] 取遗物名失败 {type}：{ex.Message}");
        }

        relicNameCache[type] = name;
        return name;
    }

    /// <summary>
    /// 拿一份「全套灾难原型」用于遍历名字<br/>
    /// 不能只看 <see cref="DisasterManager.disasterList"/>：对局中它已经被抽掉一部分了
    /// </summary>
    private static List<DisasterBase> CreateAllDisasterProbes()
    {
        var list = new List<DisasterBase>();

        var saved = DisasterManager.Instance.disasterList;
        if (saved == null) return list;

        //把当前池子备份出来，重置成完整的一套拿名字，再把原池子还回去
        var backup = new List<DisasterBase>(saved);

        DisasterManager.Instance.ResetDisasters();
        list.AddRange(DisasterManager.Instance.disasterList);

        DisasterManager.Instance.disasterList.Clear();
        DisasterManager.Instance.disasterList.AddRange(backup);

        return list;
    }
}
