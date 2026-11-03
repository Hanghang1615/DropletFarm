using System.Collections.Generic;
using UnityEngine;

namespace DropletFarm.EditorTools
{
    /// <summary>
    /// Ctrl 长按一键浇水（K 组）
    /// </summary>
    internal static partial class RegressionSuite
    {
        /// <summary>每帧推进的假 deltaTime（60 FPS）</summary>
        private const float FakeFrame = 1f / 60f;

        /// <summary>
        /// 校验 <see cref="MainPlaying.DriveAutoWater"/>：
        /// - 每秒最多浇 10 次（节流）
        /// - 水用完 / 植物到达今日成熟上限 / 植物死亡 → 立刻停止
        /// - 普通点击浇水在一键浇水进行中被禁用
        /// </summary>
        private static void AutoWaterHoldBehaviour(Verifier v)
        {
            var mp = RegressionHarness.MP;
            if (mp == null) return;

            try
            {
                // ---------------- 1) 节流：1 秒最多 10 次 ----------------
                Plant p = PrepareWarterablePlant(mp, water: 100, growthTime: 1000);

                v.Check(mp.CanStartAutoWater(p), "水够、未到上限时应能开始一键浇水");
                mp.StartAutoWater(p);
                v.Eq(mp.IsAutoWatering, true, "开始后 IsAutoWatering 应为 true");

                int waterBefore = mp.waterCount;

                // 前 0.5 秒是长按判定期：一滴都不该浇（防单点误触）
                for (int i = 0; i < 29; i++) mp.DriveAutoWater(FakeFrame);
                v.Eq(mp.waterCount, waterBefore, "长按不满 0.5 秒不应浇水");

                // 第 30 帧正好到 0.5 秒：从这一刻开始浇第一下
                mp.DriveAutoWater(FakeFrame);
                int afterFirst = waterBefore - mp.waterCount;
                v.Eq(afterFirst, 1, "满 0.5 秒应立刻浇第一下");

                // 再推进 1 秒（60 帧），应该约 10 次
                for (int i = 0; i < 60; i++) mp.DriveAutoWater(FakeFrame);
                int inOneSecond = waterBefore - mp.waterCount - afterFirst;

                v.Check(inOneSecond >= 9 && inOneSecond <= 11,
                    $"1 秒内应浇约 10 次，实际 {inOneSecond} 次");

                // 再推进 1 秒，累计仍应是约 20 次（不是一次性全灌进去）
                for (int i = 0; i < 60; i++) mp.DriveAutoWater(FakeFrame);
                int inTwoSeconds = waterBefore - mp.waterCount;
                v.Check(inTwoSeconds >= 19 && inTwoSeconds <= 22,
                    $"2 秒内应浇约 20 次，实际 {inTwoSeconds} 次");
                v.Check(inTwoSeconds < 100, "绝不能一次性把水全灌进去");

                // ---------------- 2) 水用完 → 停止 ----------------
                mp.StopAutoWater();
                p = PrepareWarterablePlant(mp, water: 5, growthTime: 1000);
                mp.StartAutoWater(p);
                v.Eq(mp.IsAutoWatering, true, "水量 5 时仍应能开始");

                for (int i = 0; i < 600 && mp.IsAutoWatering; i++) mp.DriveAutoWater(FakeFrame);

                v.Eq(mp.waterCount, 0, "水应被浇完");
                v.Eq(mp.IsAutoWatering, false, "水用完后应自动停止");

                // ---------------- 3) 到达今日成熟上限 → 停止 ----------------
                // 只差 1 次成熟，配合成长值 1 就能一次浇水撞到上限，避免跑几百次拖慢测试
                p = PrepareWarterablePlant(mp, water: 200, growthTime: 1);
                p.MatureCount = p.MatureLimitPerDay - 1;
                mp.StartAutoWater(p);

                for (int i = 0; i < 200 && mp.IsAutoWatering; i++) mp.DriveAutoWater(FakeFrame);

                v.Eq(mp.IsAutoWatering, false, "到达每日成熟上限后应自动停止");
                v.Check(mp.waterCount > 0, "撞到成熟上限时应该还剩水（不是把水浇光才停）");
                v.Eq(p.MatureCount, p.MatureLimitPerDay, "应正好停在每日成熟上限");

                // ---------------- 4) 植物死亡 → 停止 ----------------
                p = PrepareWarterablePlant(mp, water: 999, growthTime: 1000);
                mp.StartAutoWater(p);
                mp.DriveAutoWater(0f);
                v.Eq(mp.IsAutoWatering, true, "浇水过程中应仍在进行");

                mp.RemovePlant(p);   // 相当于植物中途死亡
                mp.DriveAutoWater(FakeFrame);
                v.Eq(mp.IsAutoWatering, false, "植物死亡后应自动停止");

                // ---------------- 5) 一键浇水期间普通点击浇水被禁用 ----------------
                p = PrepareWarterablePlant(mp, water: 100, growthTime: 1000);
                mp.StartAutoWater(p);
                v.Eq(mp.IsAutoWatering, true, "应已进入一键浇水状态");

                int waterAtLock = mp.waterCount;
                int plantWaterAtLock = p.water;

                // 模拟普通点击：PlantOnClick 里应直接 return
                p.UI.PlantOnClick();

                v.Eq(mp.waterCount, waterAtLock, "一键浇水期间普通点击不应扣水");
                v.Eq(p.water, plantWaterAtLock, "一键浇水期间普通点击不应给植物加水");

                // 也禁止再开一个一键浇水
                v.Eq(mp.CanStartAutoWater(p), false, "一键浇水期间不能再开一个一键浇水");

                mp.StopAutoWater();

                // ---------------- 6) 停止后普通点击恢复正常 ----------------
                int waterAfterUnlock = mp.waterCount;
                p.UI.PlantOnClick();
                v.Eq(mp.waterCount, waterAfterUnlock - 1, "停止后普通点击应恢复浇水");
            }
            finally
            {
                mp.StopAutoWater();
                RegressionHarness.ResetArena();
                ClearDisasters(mp);
            }
        }

        /// <summary>
        /// 清空场地并在 (1,1) 摆一株可以安全浇水的植物（不会自毁、不会连锁爆场）
        /// </summary>
        private static Plant PrepareWarterablePlant(MainPlaying mp, int water, int growthTime)
        {
            RegressionHarness.ResetArena(coin: 999999, water: water);
            ClearDisasters(mp);
            RegressionHarness.ClearBoard();

            mp.isGameOver = false;
            mp.Shop.isLooking = false;
            mp.Shop.isHerbicideTime = false;
            mp.waterCount = water;

            Plant plant = RegressionHarness.Spawn(PlantType.Onion, 1, 1, growthTime);
            if (plant == null) return null;

            //洋葱成熟只会加成长值，不会连锁、不会自毁，适合做纯浇水测试
            plant.MatureCount = 0;
            plant.water = 0;
            mp.UpdateUIs();
            return plant;
        }

        /// <summary>清掉场上所有灾难（ResetArena 只结束列表里的，这里兜底一遍）</summary>
        private static void ClearDisasters(MainPlaying mp)
        {
            foreach (var disaster in new List<DisasterBase>(mp.currentDisasters))
            {
                if (disaster != null) disaster.End();
            }
            mp.currentDisasters.Clear();
        }
    }
}
