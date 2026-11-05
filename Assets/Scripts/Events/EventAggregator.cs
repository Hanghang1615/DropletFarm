using System;
using System.Collections;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using UnityEngine;


/// <summary>
/// 事件聚合器
/// </summary>
public class EventAggregator
{
    /// <summary>
    /// 事件订阅列表(事件类型,该事件对应的所有订阅者列表)
    /// </summary>
    
    // 支持优先级的常规订阅（键：事件类型，值：（优先级，回调函数）列表）
    private readonly Dictionary<Type, List<(int priority, Delegate callback)>> EventSubscribers = new();
    // 支持优先级的一次性订阅（键：事件类型，值：（优先级，回调函数）列表）
    private readonly Dictionary<Type, List<(int priority, Delegate callback)>> OneTimeSubscribers = new();
    // 支持优先级的长期订阅（键：事件类型，值：（优先级，回调函数）列表）
    private readonly Dictionary<Type, List<(int priority, Delegate callback)>> LongTimeEventSubscribers = new();

    /// <summary>
    /// <para>订阅事件（支持优先级）</para>
    /// <para>定义：订阅事件是指某个组件（订阅者）向事件聚合器表明自己对特定类型的事件感兴趣，当该类型的事件发生时，订阅者希望收到通知并执行相应的处理逻辑。</para>
    /// <para>作用：让订阅者能够监听特定事件，通过优先级控制执行顺序（数值越大越先执行），适用于需要固定执行顺序的多订阅者场景。</para>
    /// </summary>
    /// <typeparam name="T">事件参数类型(必须继承自EventArgs)</typeparam>
    /// <param name="action">当事件触发时要执行的方法</param>
    /// <param name="priority">优先级（默认0，数值越大越先执行）</param>
    public void Subscribe<T>(Action<T> action, int priority = 0) where T : EventArgs
    {
        Type eventType = typeof(T);
        if (!EventSubscribers.ContainsKey(eventType))
        {
            EventSubscribers[eventType] = new List<(int, Delegate)>();
        }

        // 添加订阅并按优先级降序排序
        EventSubscribers[eventType].Add((priority, action));
        EventSubscribers[eventType].Sort((a, b) => b.priority.CompareTo(a.priority));
    }

    /// <summary>
    /// 一次性订阅（支持优先级，事件触发后自动取消订阅）
    /// </summary>
    /// <param name="action">当事件触发时要执行的方法</param>
    /// <param name="priority">优先级（默认0，数值越大越先执行）</param>
    public void SubscribeOnce<T>(Action<T> action, int priority = 0) where T : EventArgs
    {
        Type eventType = typeof(T);
        if (!OneTimeSubscribers.ContainsKey(eventType))
        {
            OneTimeSubscribers[eventType] = new List<(int, Delegate)>();
        }

        // 添加订阅并按优先级降序排序
        OneTimeSubscribers[eventType].Add((priority, action));
        OneTimeSubscribers[eventType].Sort((a, b) => b.priority.CompareTo(a.priority));
    }

    /// <summary>
    /// <para>长期订阅事件（支持优先级，不会被ClearAllSubscribers清理）</para>
    /// <para>定义：长期订阅是一种特殊的订阅方式，订阅后除非手动取消，否则会一直保留，不受全局清空操作影响。</para>
    /// <para>作用：适用于全局核心逻辑的事件监听，避免场景切换/战斗结束时被误清理。</para>
    /// </summary>
    /// <typeparam name="T">事件参数类型(必须继承自EventArgs)</typeparam>
    /// <param name="action">当事件触发时要执行的方法</param>
    /// <param name="priority">优先级（默认0，数值越大越先执行）</param>
    public void SubscribeLongTime<T>(Action<T> action, int priority = 0) where T : EventArgs
    {
        Type eventType = typeof(T);
        if (!LongTimeEventSubscribers.ContainsKey(eventType))
        {
            LongTimeEventSubscribers[eventType] = new List<(int, Delegate)>();
        }

        // 可选：避免重复订阅（根据业务需求决定是否保留）
        if (LongTimeEventSubscribers[eventType].Any(item => item.callback == (Delegate)action))
        {
            Debug.LogWarning($"长期订阅重复：事件类型[{eventType.Name}]，回调[{action.Method.Name}]已存在，跳过重复订阅");
            return;
        }

        // 添加订阅并按优先级降序排序
        LongTimeEventSubscribers[eventType].Add((priority, action));
        LongTimeEventSubscribers[eventType].Sort((a, b) => b.priority.CompareTo(a.priority));
    }

    /// <summary>
    /// <para>发布事件</para>
    /// <para>定义：发布事件是指某个组件（发布者）向事件聚合器发送一个特定类型的事件，并携带相关的事件数据。事件聚合器会将该事件通知给所有订阅了该类型事件的订阅者。</para>
    /// <para>作用：触发事件，通知所有对该事件感兴趣的订阅者执行相应的操作。这使得发布者可以在不关心有哪些订阅者的情况下，将信息传递给其他组件。</para>
    /// </summary>
    /// <typeparam name="T">事件参数类型</typeparam>
    /// <param name="args">事件附带的数据</param>
    public void Publish<T>(ref T args) where T : EventArgs
    {
        //获取事件类型
        Type eventType = typeof(T);

        //执行常规订阅（按优先级降序）
        PublishList(EventSubscribers, eventType, args, clearAfter: false);

        //执行长期订阅（按优先级降序）
        PublishList(LongTimeEventSubscribers, eventType, args, clearAfter: false);

        //执行优先级一次性订阅（执行后自动移除）
        PublishList(OneTimeSubscribers, eventType, args, clearAfter: true);
    }

    /// <summary>
    /// 遍历一个订阅列表并逐个执行<br/>
    /// <br/>
    /// <b>为什么用「分层缓冲池」而不是每次都 <c>ToList()</c>：</b><br/>
    /// 一次浇水风暴会发布成百上千次事件，每次都分配 1~3 个 List 是很可观的 GC 压力。<br/>
    /// 这里按<b>嵌套深度</b>取缓冲区：第 0 层用 pool[0]，回调里再发布（重入）就用 pool[1]，
    /// 以此类推。同一深度永远是同一块 List，稳定状态下<b>零分配</b>，也不会出现
    /// 「内层遍历踩坏外层快照」的问题。
    /// </summary>
    private void PublishList<T>(Dictionary<Type, List<(int priority, Delegate callback)>> table,
        Type eventType, T args, bool clearAfter) where T : EventArgs
    {
        if (!table.TryGetValue(eventType, out List<(int priority, Delegate callback)> list) || list == null) return;
        if (list.Count == 0) return;

        //取当前深度对应的缓冲区
        List<(int priority, Delegate callback)> snapshot = GetSnapshotBuffer(publishDepth);
        snapshot.Clear();
        snapshot.AddRange(list);

        //一次性订阅：进入遍历前就清空原列表（与旧实现行为一致）
        if (clearAfter) list.Clear();

        publishDepth++;
        try
        {
            for (int i = 0; i < snapshot.Count; i++)
            {
                InvokeSafely(snapshot[i].callback, args, eventType);
            }
        }
        finally
        {
            publishDepth--;
        }
    }

    /// <summary>按嵌套深度复用的快照缓冲区（下标 = 深度）</summary>
    private readonly List<List<(int priority, Delegate callback)>> snapshotPool = new();

    /// <summary>当前 Publish 的嵌套深度</summary>
    private int publishDepth;

    /// <summary>取第 <paramref name="depth"/> 层的缓冲区，没有就补一块</summary>
    private List<(int priority, Delegate callback)> GetSnapshotBuffer(int depth)
    {
        while (snapshotPool.Count <= depth)
        {
            snapshotPool.Add(new List<(int priority, Delegate callback)>(8));
        }
        return snapshotPool[depth];
    }

    /// <summary>
    /// 单独执行一个订阅回调：某个回调抛异常时只记录日志，不影响其它订阅者、也不中断发布方的后续流程<br/>
    /// （否则一个空引用就会把整条日结流程打断：遗物不刷新、灾难卡住不结束等）
    /// </summary>
    private static void InvokeSafely<T>(Delegate callback, T args, Type eventType) where T : EventArgs
    {
        try
        {
            ((Action<T>)callback)(args);
        }
        catch (Exception e)
        {
            Debug.LogError($"[EventAggregator] {eventType.Name} 的订阅回调抛出异常：{e}");
        }
    }

    /// <summary>
    /// <para>取消订阅事件</para>
    /// <para>定义：取消订阅事件是指从事件聚合器中移除某个订阅者对特定类型事件的监听。当订阅者不再需要接收该事件的通知时，通过此方法解除关联。</para>
    /// <para>作用：避免订阅者继续接收已不再关心的事件通知，释放资源，防止内存泄漏（如组件销毁前需取消订阅）。</para>
    /// </summary>
    /// <typeparam name="T">事件参数类型</typeparam>
    /// <param name="action">要取消订阅的方法</param>
    public void Unsubscribe<T>(Action<T> action) where T : EventArgs
    {
        Type eventType = typeof(T);

        // 同时取消优先级订阅的回调
        if (EventSubscribers.ContainsKey(eventType))
        {
            EventSubscribers[eventType].RemoveAll(item => item.callback == (Delegate)action);
            if (EventSubscribers[eventType].Count == 0)
            {
                EventSubscribers.Remove(eventType);
            }
        }
    }

    /// <summary>
    /// <para>取消长期订阅事件</para>
    /// <para>定义：手动移除长期订阅的回调，仅清理长期订阅列表，不影响其他订阅类型。</para>
    /// <para>作用：长期订阅不会被全局清空，需手动调用此方法释放资源（如常驻组件销毁时）。</para>
    /// </summary>
    /// <typeparam name="T">事件参数类型</typeparam>
    /// <param name="action">要取消订阅的方法</param>
    public void UnsubscribeLongTime<T>(Action<T> action) where T : EventArgs
    {
        Type eventType = typeof(T);

        if (LongTimeEventSubscribers.ContainsKey(eventType))
        {
            LongTimeEventSubscribers[eventType].RemoveAll(item => item.callback == (Delegate)action);
            // 列表为空时移除键，减少内存占用
            if (LongTimeEventSubscribers[eventType].Count == 0)
            {
                LongTimeEventSubscribers.Remove(eventType);
            }
        }
    }

    /// <summary>
    /// <para>一键清空所有订阅（常规订阅 + 一次性订阅）</para>
    /// </summary>
    public void ClearAllSubscribers()
    {
        EventSubscribers.Clear();
        OneTimeSubscribers.Clear();
    }

    /// <summary>
    /// <para>清空所有长期订阅（仅清理LongTimeEventSubscribers）</para>
    /// </summary>
    public void ClearLongTimeSubscribers()
    {
        LongTimeEventSubscribers.Clear();
    }
}