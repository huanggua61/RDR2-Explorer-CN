# 荒野图志 · RDR2 Explorer CN

《荒野大镖客 2》PC 离线故事模式的中文实时地图。打开浏览器，就能跟随玩家位置、查找附近的收集物、查看收集条件，并记录遇到的随机事件。

**项目来源**　由 [huanggua61](https://github.com/huanggua61) 维护，功能设计参考 [mcallist3r 的 RDR2 Progress Map](https://github.com/mcallist3r/RDR2-Progress-Map)，兼容其定位插件输出的 `live.json`。中文界面、路网渲染、本地服务和配套脚本独立实现，未包含原项目的代码或图片。

[下载 v1.4](https://github.com/huanggua61/RDR2-Explorer-CN/archive/refs/tags/v1.4.zip) · [安装与升级](README.txt) · [历史版本](https://github.com/huanggua61/RDR2-Explorer-CN/tags) · [资料来源与授权](NOTICE.txt)

## 可以做什么

| 功能 | 用法 |
| --- | --- |
| 实时定位 | 查看玩家位置和朝向，跟随移动，按距离查找附近点位。可降低刷新频率或暂停定位。 |
| 中文收集指南 | 搜索中英文名称或备注。点击点位查看「如何收集」，其中 341 个点位还附有地标、路线或条件提示。 |
| 收集进度 | 按图层和完成状态筛选。可自动同步部分收集物，也能手动勾选、撤销和添加备注。 |
| 随机事件 | 按章节、类型筛选，设置接近提醒和防剧透。已遇到的图标默认以 30% 不透明度显示，仍可点击。 |
| 档案与偏好 | 5 个独立档案，支持导入、导出。自动记住图层、筛选、缩放、跟随和同步设置。 |

v1.4 收录 **16 类、623 个收集点**，另有 58 个兴趣地点、6,290 个植物参考位置，以及 **111 类随机事件的 855 处候选位置**。同类事件共享状态和备注。候选位置不保证触发，地图统计与游戏内的 100% 完成度分别计算。

## 快速开始

1. 在 Windows 上安装 Python 3.10 或更高版本，下载并完整解压项目。地图服务仅使用 Python 标准库。
2. 双击 `Start.bat`，保留命令行窗口。浏览器会自动打开本机地图。只想浏览和手动标记时，也可直接打开 `Map.html`，此时进度保存在当前浏览器。
3. 需要实时功能时，退出游戏，按 [安装说明](README.txt) 配置前置，将所需的 `.cs` 文件复制到游戏根目录的 `scripts` 文件夹。重新进入离线故事模式，选择地图档案，点击「跟随玩家」。

| 想启用的功能 | 所需脚本 |
| --- | --- |
| 实时位置和朝向 | `ExplorerCN.cs`，已有 RDR2 Progress Map 定位器的玩家可直接沿用 `RDR2MapTracker.asi` |
| 自动勾选部分收集物 | 在定位基础上加装 `ExplorerSync.cs` |
| 自动记录随机事件 | 在定位基础上加装 `ExplorerEvents.cs` |

本项目的 C# 脚本依赖 [Script Hook RDR2](https://www.dev-c.com/rdr2/scripthookrdr2/) 和 [Halen84 的 ScriptHookRDR2DotNet V2](https://github.com/Halen84/ScriptHookRDR2DotNet-V2/releases/tag/2.2.0)。仓库不附带这些前置。**仅限离线故事模式，进入线上模式前请移出所有模组和加载器。**

## 自动记录的范围

- **收集物**　可同步部分恐龙骨骼、捕梦网、香烟卡片、传奇鱼等。部分物品无法唯一匹配地点。草药依赖背包数量变化和附近点位，历史采集可能无法补记。
- **随机事件**　路过候选点只会提醒。脚本确认触发后标记「已遇到」，再结合游戏的首次完成计数推断「已完成」。判断可能有误，可在详情中手动修正或撤销。
- **本地数据**　通过启动脚本运行时，设置和档案保存在 `progress/`，不会写入游戏存档。切换游戏存档时请同步切换地图档案。默认路网可离线使用，选择高清底图后会向第三方地图服务请求可见区域的瓦片。

## 数据与致谢

| 来源 | 用途 |
| --- | --- |
| [Jean Ropke · RDOMap](https://github.com/jeanropke/RDOMap)、[RDR2CollectorsMap](https://github.com/jeanropke/RDR2CollectorsMap) | 收集点、植物位置、道路和铁路数据。部分数据来自线上地图，与故事模式可能有差异。 |
| [the0neWhoKnocks · red-dead-redemption-2-map](https://github.com/the0neWhoKnocks/red-dead-redemption-2-map)、[IGN](https://www.ign.com/maps/red-dead-redemption-2/world) | 补充点位坐标和名称。 |
| [JayKoZa · RDR2-Decompiled-Scripts](https://github.com/JayKoZa/RDR2-Decompiled-Scripts)、[alloc8or · rdr3-nativedb-data](https://github.com/alloc8or/rdr3-nativedb-data) | 随机事件候选位置、脚本名称和游戏接口参考。 |
| [RDR2.org](https://www.rdr2.org/)、[PowerPyx](https://www.powerpyx.com/) 等 | 收集条件、地标和事件攻略参考。 |

本项目为玩家制作的非官方辅助工具，与 Rockstar Games 及上述项目作者无隶属关系。完整来源、第三方许可和署名见 [NOTICE.txt](NOTICE.txt)。
