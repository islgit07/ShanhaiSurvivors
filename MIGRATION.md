# 山海幻灵：Godot → Unity 迁移记录

本文件记录 v0.0023-unity.1 这个可玩纵切的范围，避免把“核心循环能跑”误写成“全部内容迁完”。

## 已完成并验证

| 模块 | 迁移内容 |
| --- | --- |
| 波次 | 20 波、原版每波数量/出手间隔/每批数量/起手数量、128 场上上限、0.8 秒出生预警、波间 5 秒休整 |
| 昼夜 | 白天点火进入下一夜所在波次、黑夜按 E 点火、篝火旁按住 E 3 秒祈祷天亮、未清波次下一夜重打、已清波次推进 |
| 怪物 | 游魂、甲怪（2 层护甲，逐次抵消）、远程怪（2.4 秒冷却、0.9 秒落点、0.85 半径）、冰慢怪（2 秒寒缓、4 秒恢复窗口） |
| 玩家 | 8 点生命、受击无敌 1.25 秒、移动速度 8、反弹障碍、25 点首级经验且逐级 +15、30 级封顶 |
| 灵兽 | 六格队伍、三选一升级、同名同级连锁合成 N→R→SR→SSR、满队只给可合成的选项 |
| 本命 | 饕餮/烛龙/穷奇三选一，R 起启用吞噬/迷雾/颠倒；数值与 Godot v0.0023 对齐 |
| 场景 | 宣纸底、随机可碰撞岩石、80 个岩石、相机跟随、魂魄掉落与吸附拾取 |
| 界面 | 开始、择本命、设置、HUD、暂停、商人对话、升级三选一、死亡、胜利，全程 IMGUI |
| 输入 | WASD / 方向键移动，E 点火、祈祷、对话，Esc 暂停或关闭对话 |

## 尚未迁入或仍是占位

- 狰、钦原、毕方、孟极、足訾、诸犍六种高阶怪的完整技能。当前波次表仍会达到 10 类索引，渲染层暂时把 4–9 映射回前四类基础怪，因此 20 波可以跑完，但不是原版敌人构成。
- 地图效果区、宝箱、符箓/完整升级树，以及 Godot 版的商店购买和局外本命养成。
- 存档、音量/音效、原版完整美术和逐帧动画。当前所有实体是 Unity 内置圆点/圆形占位，特异技能只有颜色、状态等轻量表现。
- 新手引导和更细的命中反馈。当前是学习版的第一轮可玩纵切。

## 代码结构

- `Assets/Scripts/Core/ShanhaiRules.cs`：数值表和波次公式。
- `Assets/Scripts/Core/NightDirector.cs`：与显示层无关的二十波状态机。
- `Assets/Scripts/Core/RunLevel.cs`、`RunRoster.cs`、`BeastCatalog.cs`：局内成长和灵兽规则。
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

最近一次结果：纯规则 **34/34**，运行流程 **28/28**，报告在 `Logs/migration-smoke.json` 和 `Logs/migration-runtime.json`（`Logs/` 不入库）。正式发布版可用 `-executeMethod ShanhaiUnityBuild.BuildWindowsRelease` 构建，不带开发水印和自动冒烟入口。
