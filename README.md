# DropletFarm · 水滴农场

> Unity 种田 Roguelite 游戏 · 个人独立项目

**求职意向：** Unity 客户端开发工程师  
**作者：** 夏钰杭 · 814947442@qq.com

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

## 技术亮点

### 三层数值容器 + 事件驱动 Buff

- 数值系统采用「**基础值 / 乘区 / 后置加法**」三层容器结构，配合事件驱动的 Buff 架构，支撑 64 植物 × 56 遗物 × 23 灾难自由叠加。
- 内容侧统一采用「**基类 + 子类 + 工厂注册**」的扩展方式：新增植物、遗物或灾难只需新增一个子类，无需改动核心逻辑。

### 系统模块化

- 将长按一键浇水拆分为独立的 `AutoWaterController`，将灾难系统拆分为独立的 `DisasterSystem` / `DisasterManager`，降低主流程耦合。
- 商店与升级服务（`ShopSystem` / `ShopUpgrades`）、遗物栏（`RelicShelf`）、图鉴（`CodexManager` / `CodexUI`）、存档（`PlayerSaveData`）等模块独立维护。

### 对局报告与自动化验证

- **对局报告**：`GameReportWriter` 将每局数据导出为 `json + txt` 到 `Application.persistentDataPath/Reports/`，用于分析玩家决策并据此调整难度曲线。
- **自动化跑批 Bot**：`BotRunner` 在同一进程内连续跑多局并统计存活天数（实测约 1.3 秒/局），支持：
  - `F1` 切换是否生成对局报告
  - `F7` CEM 搜索评分权重
  - `F8` 慢放单局（空格暂停 / 继续）
  - `F9` 用当前参数跑基准局

### 玩家反馈驱动的版本迭代

- 依据实机游玩与内测玩家反馈进行多个版本迭代：新增流派、补充飘字数值缩放 / 当前成熟次数等体验优化、图鉴查询系统、连锁灌溉卡顿优化、遗物拖拽换位与自动紧凑、商店升级服务等。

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
