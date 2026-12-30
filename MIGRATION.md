# 山海幻灵：Godot → Unity 迁移记录

本文件记录 v0.0023-unity.1 这个可玩纵切的范围，避免把“核心循环能跑”误写成“全部内容迁完”。

## 已完成并验证

| 模块 | 迁移内容 |
| --- | --- |
| 波次 | 20 波、原版每波数量/出手间隔/每批数量/起手数量、128 场上上限、0.8 秒出生预警、波间 5 秒休整 |
| 昼夜 | 白天点火进入下一夜所在波次、黑夜按 E 点火、篝火旁按住 E 3 秒祈祷天亮、未清波次下一夜重打、已清波次推进 |
| 怪物 | 游魂、甲怪（2 层护甲，逐次抵消）、远程怪（2.4 秒冷却、0.9 秒落点、0.85 半径）、冰慢怪（2 秒寒缓、4 秒恢复窗口）、狰突进、钦原中毒、毕方死亡火区、孟极伏击、足訾号角、诸犍吼退 |
| 玩家 | 8 点生命、受击无敌 1.25 秒、移动速度 8、反弹障碍、25 点首级经验且逐级 +15、30 级封顶 |
| 灵兽 | 六格队伍、三选一升级、同名同级连锁合成 N→R→SR→SSR、满队只给可合成的选项 |
| 本命 | 饕餮/烛龙/穷奇三选一，R 起启用吞噬/迷雾/颠倒；数值与 Godot v0.0023 对齐 |
| 场景 | 宣纸底、正式水墨底图、石环/断墙/巨石阵/水塘四种地图形态、散点岩石与枯木、泥地/灵泉/荆棘/疾风带效果区、宝箱、毕方火区、相机跟随、魂魄掉落与吸附拾取 |
| 界面 | 开始、择本命、设置、局外养成、符箓树、图鉴、HUD、暂停、商人购买、升级三选一、死亡、胜利，全程 IMGUI；设置支持主音量、音乐、音效、窗口模式和分辨率 |
| 表现 | 开场水墨视频背景只播放一次并保留尾帧，Windows 使用 H.264 MP4；P2/P3/P4/P7/P10/P20 已裁成短片接入择本命、设置、养成、图鉴、对话、升级、暂停、死亡和胜利转场；玩家受击、怪物命中和死亡带水墨反馈环；局内 HUD 显示交互提示和地图效果说明 |
| 渲染 | Unity 工程已切到原生 2D 配置，Forward 渲染、Orthographic 透明排序、正交相机、关闭 3D 雾效/HDR/MSAA/遮挡剔除；世界实体统一使用 SpriteRenderer 和 2D 位置逻辑 |
| 输入 | WASD / 方向键移动，E 点火、祈祷、对话，Esc 暂停或关闭对话 |
| 存档 | 局外进度与局内快照均使用 Unity `PlayerPrefs` 保存 JSON，主页可继续未结束的局内进度 |
| 音频与美术 | 复用 Godot `assets/art` 和 `assets/audio`，接入主角、怪物、灵兽、商人、宝箱、魂魄、地图底图及篝火/夜晚/受击/拾取等音频；商人按白天入场、黑夜离场 |

## 尚未迁入或仍是占位

- 完整逐帧动画和更多正式特效。当前特异技能仍使用轻量颜色、状态和区域表现。
- 新手引导和更细的命中反馈。当前是学习版的第一轮可玩纵切。

### 本轮迁移说明

- 商人现在提供四件每日限购货物，支持回血、厚土符、锐灵石和疾风铃。购买会立即应用效果并扣除本局魂魄。
- 局外养成使用 Unity `PlayerPrefs` 保存 JSON 单槽进度。每只本命和普通灵兽都有独立成长数据，三只本命各有三节点符箓树。
- 符箓和本命成长会作用于局内最大生命、移动速度、灵兽攻击和攻击间隔。商人购买的永久物品也会写入同一份局外进度。
- 地图生成已补齐 Godot `PlaneField` 的配额和顺序，四种形态至少各出现一次，效果区按原版数量生成并避开障碍、篝火和彼此重叠。
- 地图视觉已迁移远山、墨溪、中央八卦祭坛、竹影、草痕、四处远景小 shrine、薄雾、地面泼墨和卷轴双栏边框。它们都是按地图种子绘制的非碰撞层。
- 用户提供的水墨遮罩素材已按用途裁成短片。P2/P7 用于横向菜单切换，P3/P10 用于对话与升级揭示，P4 用于设置擦拭，P20 用于暂停/胜利聚墨，P1 继续作为开场背景。完整长片不会在每次切屏时重复播放。

## 代码结构

- `Assets/Scripts/Core/ShanhaiRules.cs`：数值表和波次公式。
- `Assets/Scripts/Core/NightDirector.cs`：与显示层无关的二十波状态机。
- `Assets/Scripts/Core/RunLevel.cs`、`RunRoster.cs`、`BeastCatalog.cs`：局内成长和灵兽规则。
- `Assets/Scripts/Core/MetaProgress.cs`、`RunSave.cs`：局外 JSON 进度和局内快照恢复。
- `Assets/Scripts/ShanhaiUnityApp*.cs`：Unity 入口、世界、战斗、界面和开发期运行冒烟。
- `Assets/Editor/ShanhaiMigrationSmoke.cs`：规则测试；`ShanhaiUnityBuild.cs`：命令行构建。

## 验证

以下命令在仓库根目录执行，`$unity` 指向本机的 `Unity.exe`。

```powershell
# 纯规则冒烟，不进入播放模式
& $unity -batchmode -nographics -noUpm -projectPath . `
  -executeMethod ShanhaiMigrationSmoke.Run -logFile Logs/migration-smoke.log

# 构建开发版
& $unity -batchmode -nographics -noUpm -projectPath . `
  -executeMethod ShanhaiUnityBuild.BuildWindows -logFile Logs/migration-build.log

# 构建完成后走真实 Game View 的自动流程并保存截图
.\Build\ShanhaiUnity.exe -screen-width 1280 -screen-height 720 -screen-fullscreen 0 `
  --migration-runtime-smoke -logFile Logs/migration-runtime.log
```

最近一次结果：纯规则 **37/37**，运行流程 **36/36**，Windows 构建成功，报告在 `Logs/migration-smoke.json` 和 `Logs/migration-runtime.json`（`Logs/` 不入库）。正式发布版可用 `-executeMethod ShanhaiUnityBuild.BuildWindowsRelease` 构建，不带开发水印和自动冒烟入口。
