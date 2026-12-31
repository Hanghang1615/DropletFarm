# DropletFarm · 水滴农场

> Unity 种田 Roguelite 游戏 · 个人独立项目

---

## 项目简介

自主立项并独立完成一款种田 Roguelite 的全流程开发。核心循环为 **「浇水 → 产币 → 复利交租」**，负责系统设计、C# 实现、数值体系与多个版本的迭代维护。

- **引擎版本：** Unity 2021.3.34f1（UGUI）
- **开发周期：** 2026.08 – 2026.11
- **开发方式：** 独立开发（系统设计、程序实现、数值平衡、版本迭代）

## 内容规模

- **64 种植物**
- **56 件遗物**
- **23 种灾难**
- **5 档难度**、**无尽模式**、**图鉴**与**流派构筑**

## 代码导览

| 路径 | 说明 |
| --- | --- |
| `Assets/Scripts/Mains/MainPlaying.cs` | 对局主流程 |
| `Assets/Scripts/Mains/AutoWaterController.cs` | 长按一键浇水 |
| `Assets/Scripts/Mains/ShopSystem.cs` / `ShopUpgrades.cs` | 商店与升级服务 |
| `Assets/Scripts/Mains/RelicShelf.cs` | 遗物栏管理 |
| `Assets/Scripts/Plant/Plants/` | 64 种植物实现（基类 + 子类） |
| `Assets/Scripts/Relic/Relics/` | 56 件遗物实现 |
| `Assets/Scripts/Disasters/` | 灾难基类、管理器与 23 种灾难实现 |
| `Assets/Scripts/Buff/` | 事件驱动 Buff 系统与各 Buff 实现 |
| `Assets/Scripts/Codex/` | 图鉴与玩家存档 |
| `Assets/Scripts/Reporting/` | 对局报告模型与 json / txt 导出 |
| `Assets/Scripts/Bot/` | 自动化跑批 Bot 与权重搜索 |
| `Assets/Scripts/Progress/` | 难度、流派与进度系统 |
| `Assets/Scripts/UI/` | 各界面控制逻辑 |

## 如何运行

1. 点击仓库页面 `Code → Download ZIP`，或 `git clone` 到本地。
2. 使用 **Unity Hub** 安装并打开 **Unity 2021.3.34f1**，选择项目根目录。
3. 打开 `Assets/Scenes/MainMenu.unity` 或 `Assets/Scenes/SampleScene.unity`，点击 Play 即可。

> 说明：仓库未提交 `Library/`、`Temp/` 等 Unity 缓存目录，首次打开需要等待 Unity 重新导入资源。
