using System;
using System.Collections.Generic;

/// <summary>
/// 三个加成层，用来指定往哪个字典里加数值
/// </summary>
public enum DataLayer
{
    /// <summary>乘区前加法：基础数值先累加这些</summary>
    PreMulAdd,
    /// <summary>乘区：结果再乘这些倍率</summary>
    Mul,
    /// <summary>乘区后加法：最后再累加这些</summary>
    PostMulAdd,
}

/// <summary>
/// 带加成层的数值<br/>
/// <br/>
/// 计算顺序：<c>基础数值 + 乘区前加法 → 依次乘每个乘区 → + 乘区后加法</c><br/>
/// <br/>
/// <b>三个字典都以「来源」为键</b>（通常是施加效果的 Buff 实例），
/// 这样「撤销某个来源的全部加成」永远精确，不需要每个效果自己记账。<br/>
/// <br/>
/// <b>乘区里存的是百分比</b>：<c>Add(Mul, src, 50)</c> 表示 ×1.5，<c>Add(Mul, src, -20)</c> 表示 ×0.8。
/// 没有乘区条目时倍率为 1（不做任何缩放）。多个乘区之间是**相乘**关系。
/// </summary>
public class Data
{
    private int _baseValue;

    /// <summary>
    /// 基础数值（各植物原有的基础值写这里）<br/>
    /// <b>赋值也会触发 <see cref="OnChanged"/></b>：<c>coin.baseValue -= 1</c> 这种写法
    /// 同样要能让狗尾草之类的植物察觉「金币归零了」，不然就是 0 金币僵尸
    /// </summary>
    public int baseValue
    {
        get { return _baseValue; }
        set
        {
            if (_baseValue == value) return;
            _baseValue = value;
            OnChanged?.Invoke();
        }
    }

    /// <summary>
    /// 最终值的下限（默认不限制）<br/>
    /// 成长值用这个实现「最低为 1」：减益 Buff 不能把成长值压到 0，否则会一直立即成熟
    /// </summary>
    public int minValue = int.MinValue;

    /// <summary>
    /// 数值可能变了时调用（<see cref="Plant.OnCoinChanged"/> 之类的连锁反应挂在这里）
    /// </summary>
    public Action OnChanged;

    private readonly Dictionary<object, int> preMulAdd = new();
    private readonly Dictionary<object, int> mul = new();
    private readonly Dictionary<object, int> postMulAdd = new();

    public Data(int baseValue = 0)
    {
        this.baseValue = baseValue;
    }

    /// <summary>是否有任何加成层（用来判断要不要显示 Buff 标记）</summary>
    public bool HasModifiers => preMulAdd.Count > 0 || mul.Count > 0 || postMulAdd.Count > 0;

    /// <summary>
    /// 最终数值：基础 + 乘区前加法 → ×每个乘区 → + 乘区后加法
    /// </summary>
    public int Value()
    {
        int v = baseValue;

        foreach (var kv in preMulAdd) v += kv.Value;

        if (mul.Count > 0)
        {
            double factor = 1.0;
            foreach (var kv in mul) factor *= (100 + kv.Value) / 100.0;
            v = (int)Math.Round(v * factor);
        }

        foreach (var kv in postMulAdd) v += kv.Value;

        if (v < minValue) v = minValue;

        return v;
    }

    /// <summary>
    /// 给某一层增加数值（同来源会累加到它自己那条上）<br/>
    /// <paramref name="delta"/> 可以是负数
    /// </summary>
    public void Add(DataLayer layer, object source, int delta)
    {
        Dictionary<object, int> dict = GetDict(layer);

        dict.TryGetValue(source, out int old);
        dict[source] = old + delta;

        OnChanged?.Invoke();
    }

    /// <summary>
    /// 移除某一层中属于某来源的那一条（该来源在这一层的第一个收益）
    /// </summary>
    public void Remove(DataLayer layer, object source)
    {
        if (GetDict(layer).Remove(source)) OnChanged?.Invoke();
    }

    /// <summary>
    /// 读取某一层中属于某来源的数值（没有就是 0）<br/>
    /// 用来实现「某个固定来源的加成就是某个属性」这种写法（如 <see cref="Plant.tempCoinBonus"/>）
    /// </summary>
    public int Get(DataLayer layer, object source)
    {
        return GetDict(layer).TryGetValue(source, out int v) ? v : 0;
    }

    /// <summary>
    /// 移除某来源在三层里的全部加成（卖遗物 / Buff 失效时的唯一入口）
    /// </summary>
    public void RemoveAll(object source)
    {
        bool changed = preMulAdd.Remove(source);
        changed |= mul.Remove(source);
        changed |= postMulAdd.Remove(source);

        if (changed) OnChanged?.Invoke();
    }

    /// <summary>
    /// 把某一层的<b>全部贡献</b>逐条交给 <paramref name="action"/>（来源 → 贡献值）<br/>
    /// <br/>
    /// <b>用途：归因。</b>例如「这株植物这 9 点金币里，哪几点是遗物加成给的」——
    /// 加成层本来就是按来源记账的，所以这个问题可以直接读出来，不需要各处埋点。<br/>
    /// <br/>
    /// <b>不分配内存</b>：遍历的是内部字典本身（<c>Dictionary</c> 的 struct 枚举器），
    /// 所以可以放在「每次成熟」这种高频路径里。<br/>
    /// ⚠ 回调里<b>不要修改这个 Data</b>（会边遍历边改字典），只用读的值。
    /// </summary>
    public void ForEachContribution(DataLayer layer, System.Action<object, int> action)
    {
        if (action == null) return;

        foreach (var kv in GetDict(layer))
        {
            action(kv.Key, kv.Value);
        }
    }

    private Dictionary<object, int> GetDict(DataLayer layer)
    {
        switch (layer)
        {
            case DataLayer.PreMulAdd: return preMulAdd;
            case DataLayer.Mul: return mul;
            case DataLayer.PostMulAdd: return postMulAdd;
            default: return postMulAdd;
        }
    }

    public override string ToString() => Value().ToString();

    /// <summary>
    /// 隐式转成 int（= <see cref="Value"/>）<br/>
    /// 这样 <c>int x = plant.coin;</c>、<c>water &lt; growthTime</c> 这类只读用法不用到处写 <c>.Value()</c>；
    /// <b>注意反向没有隐式转换</b>，所以 <c>coin += 1</c> 会编译报错——那是故意的，
    /// 改基础值必须显式写 <c>coin.baseValue += 1</c>
    /// </summary>
    public static implicit operator int(Data d) => d.Value();

    // ==================================================================
    // 运算符：一律返还原算后的 int
    // ==================================================================

    public static int operator +(Data a, Data b) => a.Value() + b.Value();
    public static int operator +(Data a, int b) => a.Value() + b;
    public static int operator +(int a, Data b) => a + b.Value();

    public static int operator -(Data a, Data b) => a.Value() - b.Value();
    public static int operator -(Data a, int b) => a.Value() - b;
    public static int operator -(int a, Data b) => a - b.Value();

    public static int operator *(Data a, Data b) => a.Value() * b.Value();
    public static int operator *(Data a, int b) => a.Value() * b;
    public static int operator *(int a, Data b) => a * b.Value();

    public static int operator /(Data a, Data b) => a.Value() / b.Value();
    public static int operator /(Data a, int b) => a.Value() / b;
    public static int operator /(int a, Data b) => a / b.Value();

    public static bool operator <(Data a, Data b) => a.Value() < b.Value();
    public static bool operator <(Data a, int b) => a.Value() < b;
    public static bool operator <(int a, Data b) => a < b.Value();

    public static bool operator >(Data a, Data b) => a.Value() > b.Value();
    public static bool operator >(Data a, int b) => a.Value() > b;
    public static bool operator >(int a, Data b) => a > b.Value();

    public static bool operator <=(Data a, Data b) => a.Value() <= b.Value();
    public static bool operator <=(Data a, int b) => a.Value() <= b;
    public static bool operator <=(int a, Data b) => a <= b.Value();

    public static bool operator >=(Data a, Data b) => a.Value() >= b.Value();
    public static bool operator >=(Data a, int b) => a.Value() >= b;
    public static bool operator >=(int a, Data b) => a >= b.Value();
}
