using System.Text;

/// <summary>
/// 把 <see cref="RunReport"/> 排成人类可读的 txt<br/>
/// <br/>
/// <b>纯函数</b>：不读文件、不写文件、不碰 Unity API，方便单独调整版式。
/// 落盘交给 <see cref="GameReportWriter"/>。
/// </summary>
public static class GameReportText
{
    private const string TitleLine = "========================================";
    private const string SectionLine = "----------------------------------------";

    /// <summary>生成整份 txt 文本</summary>
    public static string Build(RunReport report)
    {
        if (report == null) return "";

        StringBuilder sb = new();

        AppendHeader(sb, report);

        //先放玩家最关心的：赚了多少钱、谁最能赚
        AppendTopEarner(sb, report);
        AppendCoinRank(sb, "植物收益排行（前 10）", report.plantCoinTop);
        AppendCoinRank(sb, "遗物收益排行（直接发钱 · 前 5）", report.relicCoinTop);
        AppendAssistCoinRank(sb, report);
        AppendWaterRank(sb, report.relicWaterRank);
        AppendEffectRank(sb, "生长排行（植物 · 前 5）", report.plantGrowthTop, "额外生长了");
        AppendEffectRank(sb, "成熟排行（植物 · 前 5）", report.plantMatureTop, "额外成熟了");
        AppendEffectRank(sb, "生长排行（遗物 · 前 5）", report.relicGrowthTop, "额外生长了");
        AppendEffectRank(sb, "成熟排行（遗物 · 前 5）", report.relicMatureTop, "额外成熟了");

        //然后是流水账：放最后面，想看细节的人再往下看
        AppendRents(sb, report);
        AppendSpend(sb, report);
        AppendEvents(sb, report);

        sb.AppendLine(TitleLine);
        sb.AppendLine(" 报告结束");
        sb.AppendLine(TitleLine);

        return sb.ToString();
    }

    // ==================================================================

    private static void AppendHeader(StringBuilder sb, RunReport r)
    {
        sb.AppendLine(TitleLine);
        sb.AppendLine(" Droplet Farm 对局报告");
        sb.AppendLine(TitleLine);

        sb.AppendLine($"生成时间：{r.generatedAt}");
        sb.AppendLine($"难度：{r.difficultyName}");
        sb.AppendLine($"无尽模式：{(r.endless ? "是" : "否")}");

        if (r.endless)
        {
            sb.AppendLine("结果：通关（无尽模式）");
            sb.AppendLine($"坚持到第 {r.endDay} 天");
            sb.AppendLine($"结束时持有金币：{r.coinAtEnd}¥");
        }
        else if (r.victory)
        {
            sb.AppendLine("结果：胜利");
            sb.AppendLine($"通关天数：第 {r.endDay} 天");
            sb.AppendLine($"通关时剩余金币：{r.surplus}¥");
        }
        else
        {
            sb.AppendLine("结果：失败");
            sb.AppendLine($"失败于第 {r.endDay} 天");
            sb.AppendLine($"失败时持有金币：{r.coinAtEnd}¥");
            sb.AppendLine($"还差 {r.shortfall}¥ 才交得上租金");
        }

        sb.AppendLine();
    }

    private static void AppendRents(StringBuilder sb, RunReport r)
    {
        AppendSectionTitle(sb, "交租记录");

        if (r.rents == null || r.rents.Count == 0)
        {
            sb.AppendLine("（这一局没有交过租）");
            sb.AppendLine();
            return;
        }

        foreach (RentRecord rent in r.rents)
        {
            string suffix = rent.paid ? "" : "（钱不够，没交上）";
            sb.AppendLine($"第 {rent.day} 天：交租前 {rent.coinBefore}¥，租金 {rent.rent}¥，交租后 {rent.coinAfter}¥{suffix}");
        }

        sb.AppendLine();
    }

    private static void AppendSpend(StringBuilder sb, RunReport r)
    {
        AppendSectionTitle(sb, "消费统计");

        SpendSummary s = r.spend;
        if (s == null)
        {
            sb.AppendLine("（没有消费记录）");
            sb.AppendLine();
            return;
        }

        sb.AppendLine($"购买植物：{s.plantCount} 株，总共花费 {s.plantCoin}¥");
        sb.AppendLine($"刷新商店：{s.refreshCount} 次，总共花费 {s.refreshCoin}¥");
        sb.AppendLine($"购买除草剂：{s.herbicideCount} 次，总共花费 {s.herbicideCoin}¥");

        if (s.relicCount > 0) sb.AppendLine($"购买遗物：{s.relicCount} 个，总共花费 {s.relicCoin}¥");
        if (s.upgradeCount > 0) sb.AppendLine($"商店升级：{s.upgradeCount} 次，总共花费 {s.upgradeCoin}¥");
        if (s.relicRefundCoin > 0) sb.AppendLine($"回收遗物：返还 {s.relicRefundCoin}¥（不计入遗物收益）");
        if (s.rentCoin > 0) sb.AppendLine($"缴纳租金：总共 {s.rentCoin}¥");

        sb.AppendLine($"合计支出：{s.TotalSpent}¥");
        sb.AppendLine();
    }

    private static void AppendEvents(StringBuilder sb, RunReport r)
    {
        AppendSectionTitle(sb, "事件记录");

        if (r.events == null || r.events.Count == 0)
        {
            sb.AppendLine("（这一局没有记录到事件）");
            sb.AppendLine();
            return;
        }

        foreach (EventRecord e in r.events)
        {
            sb.AppendLine(e.text);
        }

        sb.AppendLine();
    }

    private static void AppendTopEarner(StringBuilder sb, RunReport r)
    {
        AppendSectionTitle(sb, "收益总结");

        if (string.IsNullOrEmpty(r.topEarnerName))
        {
            sb.AppendLine("这一局没有任何植物或遗物赚到钱。");
            sb.AppendLine();
            return;
        }

        string kindLabel = r.topEarnerKind == ReportKinds.StatRelic ? "遗物" : "植物";
        sb.AppendLine($"玩家最赚钱的是「{r.topEarnerName}」{kindLabel}，一共赚了 {r.topEarnerAmount}¥");
        sb.AppendLine();
    }

    private static void AppendCoinRank(StringBuilder sb, string title, System.Collections.Generic.List<StatRecord> list)
    {
        AppendSectionTitle(sb, title);

        if (list == null || list.Count == 0)
        {
            sb.AppendLine("（没有收益记录）");
            sb.AppendLine();
            return;
        }

        for (int i = 0; i < list.Count; i++)
        {
            StatRecord s = list[i];
            sb.AppendLine($"{i + 1}. {s.name}{s.KindLabel}：总共赚了 {s.amount}¥");
        }

        sb.AppendLine();
    }

    /// <summary>
    /// 遗物「辅助」收益排行：靠金币加成让植物多赚的那部分<br/>
    /// <b>必须写清楚「这笔钱已经算在植物收益里」</b>，否则玩家会以为两处加起来才是总收入
    /// </summary>
    private static void AppendAssistCoinRank(StringBuilder sb, RunReport r)
    {
        AppendSectionTitle(sb, "遗物辅助收益排行（前 5）");

        System.Collections.Generic.List<StatRecord> list = r.relicAssistCoinTop;

        if (list == null || list.Count == 0)
        {
            sb.AppendLine("（没有遗物提供金币加成）");
            sb.AppendLine();
            return;
        }

        sb.AppendLine("这些遗物没有直接发钱，而是提高了植物产出的金币值。");
        sb.AppendLine("钱已经算在上面的「植物收益」里了，这里只是把功劳拆出来。");

        for (int i = 0; i < list.Count; i++)
        {
            StatRecord s = list[i];
            sb.AppendLine($"{i + 1}. {s.name}{s.KindLabel}：辅助多赚了 {s.amount}¥");
        }

        sb.AppendLine($"合计辅助多赚：{r.assistCoinTotal}¥（已计入植物收益，不额外增加总收入）");
        sb.AppendLine();
    }

    private static void AppendWaterRank(StringBuilder sb, System.Collections.Generic.List<StatRecord> list)    {
        AppendSectionTitle(sb, "遗物赚水排行");

        if (list == null || list.Count == 0)
        {
            sb.AppendLine("（没有遗物赚到水）");
            sb.AppendLine();
            return;
        }

        for (int i = 0; i < list.Count; i++)
        {
            StatRecord s = list[i];
            sb.AppendLine($"{i + 1}. {s.name}{s.KindLabel}：总共赚了 {s.amount} 水");
        }

        sb.AppendLine();
    }

    private static void AppendEffectRank(
        StringBuilder sb,
        string title,
        System.Collections.Generic.List<StatRecord> list,
        string verb)
    {
        AppendSectionTitle(sb, title);

        if (list == null || list.Count == 0)
        {
            sb.AppendLine("（没有记录）");
            sb.AppendLine();
            return;
        }

        for (int i = 0; i < list.Count; i++)
        {
            StatRecord s = list[i];
            sb.AppendLine($"{i + 1}. {s.name}{s.KindLabel}：使别的植物（包括自己）{verb} {s.amount} 次");
        }

        sb.AppendLine();
    }

    private static void AppendSectionTitle(StringBuilder sb, string title)
    {
        sb.AppendLine(SectionLine);
        sb.AppendLine($" {title}");
        sb.AppendLine(SectionLine);
    }
}
