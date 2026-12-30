# 山海幻灵 Unity 学习版

本仓库是《山海幻灵》的 Unity 6.3.26f1 独立迁移仓库。Godot 原工程保留在旧仓库作对照，本仓库不修改 Godot 文件。

- Unity 版本：6.3.26f1，原生 2D SpriteRenderer + 正交相机，Forward 渲染路径
- 入口场景：`Assets/Scenes/Main.unity`
- 运行入口：`Assets/Scripts/ShanhaiUnityApp.cs`
- 当前进度：v0.0023-unity.1 可玩纵切，含二十波昼夜、十类怪物技能、石环/断墙/巨石阵/水塘地图形态、远山墨溪与水墨地景层、四类效果区、地图宝箱、商人入场与购买、符箓树、局外养成、局内继续存档、正式水墨美术与音频、开场水墨视频、全界面短水墨转场、音量和窗口设置、图鉴、六格灵兽与三本命、升级三选一、同名合成、暂停和商人对话
- 旧 Godot 版（v0.0023，已停止更新）：https://github.com/islgit07/Shanhai-Spirits-Survivors

项目使用 Unity 内置 IMGUI 绘制界面，便于直接阅读和拆分学习。游戏世界不使用 3D 网格、灯光、雾效或透视相机，所有角色、地图装饰和反馈都以 2D SpriteRenderer/正交绘制层实现。Godot 原工程作为对照与回退版本，保留在旧仓库。

本阶段完成与尚未迁入的清单、数值口径和验证命令见 [MIGRATION.md](MIGRATION.md)。当前实体仍是黑白圆点占位，不等同于 Godot 版的完整美术与全部玩法。

## 启动

用 Unity 6.3.26f1 打开本目录作为工程，打开 `Assets/Scenes/Main.unity` 后运行。Windows 上也可以双击 `OpenShanhaiUnity-NoUPM.bat`，脚本使用本机已安装的 Unity 路径，并以相对路径定位当前仓库。

## 协议

MIT — 见 [LICENSE](LICENSE)。
