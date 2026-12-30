using System.Collections.Generic;
using System.Text;
using Shanhai;
using UnityEngine;

public sealed partial class ShanhaiUnityApp
{
    private void DrawPanel(Rect rect, Color tint)
    {
        Color old = GUI.color;
        GUI.color = tint;
        GUI.Box(rect, GUIContent.none, _panelStyle);
        GUI.color = old;
    }

    private void DrawDimOverlay()
    {
        DrawPanel(new Rect(0, 0, 1280, 720), new Color(.04f, .04f, .04f, .42f));
    }

    private void DrawMenu()
    {
        float uiAlpha = ShanhaiVideoIntro.UiAlpha;
        GUI.color = new Color(1f, 1f, 1f, uiAlpha);
        GUI.Label(new Rect(0, 128, 1280, 90), "山海幻灵", _titleStyle);
        GUI.Label(new Rect(0, 214, 1280, 30), "INK SURVIVORS  ·  UNITY EDITION", _smallStyle);
        GUI.Label(new Rect(0, 252, 1280, 34), "一张宣纸，一簇篝火，二十夜山海试炼", _bodyStyle);
        if (InkButton(new Rect(565, 275, 150, 46), "开始")) _screen = Screen.SpiritSelect;
        if (RunSave.HasSnapshot && InkButton(new Rect(565, 335, 150, 46), "继续")) StartCoroutine(ResumeRun());
        if (InkButton(new Rect(565, 395, 150, 46), "养成")) _screen = Screen.MetaGrowth;
        if (InkButton(new Rect(565, 455, 150, 46), "设置")) _screen = Screen.Settings;
        if (InkButton(new Rect(565, 515, 150, 46), "图鉴")) _screen = Screen.Library;
        GUI.Label(new Rect(0, 580, 1280, 28), $"局外魂魄 · {MetaProgress.Data.Souls}", _smallStyle);
        GUI.Label(new Rect(0, 640, 1280, 28), $"版本 {Version}", _smallStyle);
        GUI.Label(new Rect(0, 675, 1280, 24), "黑白水墨 · 俯视幸存者学习版", _smallStyle);
    }

    private void DrawSettings()
    {
        GUI.color = Color.white;
        DrawPanel(new Rect(275, 110, 730, 500), new Color(.955f, .955f, .94f, .99f));
        GUI.Label(new Rect(275, 140, 730, 58), "设置", _headingStyle);
        GUI.Label(new Rect(340, 215, 240, 28), "主音量", _leftStyle);
        GUI.Label(new Rect(340, 285, 240, 28), "音乐音量", _leftStyle);
        GUI.Label(new Rect(340, 355, 240, 28), "音效音量", _leftStyle);
        if (_settingsMaster < 0f)
        {
            _settingsMaster = UnitySettings.Master;
            _settingsMusic = UnitySettings.Music;
            _settingsEffects = UnitySettings.Effects;
        }
        float master = GUI.HorizontalSlider(new Rect(540, 220, 300, 24), _settingsMaster, 0f, 1f);
        float music = GUI.HorizontalSlider(new Rect(540, 290, 300, 24), _settingsMusic, 0f, 1f);
        float effects = GUI.HorizontalSlider(new Rect(540, 360, 300, 24), _settingsEffects, 0f, 1f);
        GUI.Label(new Rect(855, 215, 80, 28), $"{master * 100f:0}%", _smallStyle);
        GUI.Label(new Rect(855, 285, 80, 28), $"{music * 100f:0}%", _smallStyle);
        GUI.Label(new Rect(855, 355, 80, 28), $"{effects * 100f:0}%", _smallStyle);
        if (!Mathf.Approximately(master, _settingsMaster)) { _settingsMaster = master; UnitySettings.SetMaster(master); ApplyAudioVolumes(); }
        if (!Mathf.Approximately(music, _settingsMusic)) { _settingsMusic = music; UnitySettings.SetMusic(music); ApplyAudioVolumes(); }
        if (!Mathf.Approximately(effects, _settingsEffects)) { _settingsEffects = effects; UnitySettings.SetEffects(effects); ApplyAudioVolumes(); }

        GUI.Label(new Rect(340, 425, 240, 28), "窗口模式", _leftStyle);
        string[] modes = { "窗口", "最大化", "全屏" };
        if (InkButton(new Rect(540, 420, 300, 42), modes[UnitySettings.WindowMode]))
            UnitySettings.SetWindowMode((UnitySettings.WindowMode + 1) % modes.Length);
        GUI.Label(new Rect(340, 475, 240, 28), "分辨率", _leftStyle);
        Vector2Int resolution = UnitySettings.Resolutions[UnitySettings.ResolutionIndex];
        if (InkButton(new Rect(540, 470, 300, 42), $"{resolution.x}×{resolution.y}"))
            UnitySettings.SetResolution((UnitySettings.ResolutionIndex + 1) % UnitySettings.Resolutions.Length);
        GUI.Label(new Rect(340, 530, 500, 24), "设置会立即生效并保存到本机。", _smallStyle);
        if (InkButton(new Rect(565, 655, 150, 42), "返回")) _screen = Screen.Menu;
    }

    private void DrawSpiritSelect()
    {
        GUI.color = Color.white;
        GUI.Label(new Rect(0, 56, 1280, 64), "择一本命", _headingStyle);
        GUI.Label(new Rect(160, 121, 960, 32), "三只本命各有性格。选定后同行此局，升级时还能再得灵兽。", _bodyStyle);
        for (int i = 0; i < BeastCatalog.FateChoices.Length; i++)
        {
            BeastDef def = BeastCatalog.FateChoices[i];
            var card = new Rect(150 + i * 350, 180, 280, 390);
            DrawPanel(card, Color.white);
            GUI.Label(new Rect(card.x + 20, card.y + 26, 240, 52), def.Name, _headingStyle);
            GUI.Label(new Rect(card.x + 20, card.y + 88, 240, 28), $"本命 · {def.SpecialName}", _bodyStyle);
            GUI.Label(new Rect(card.x + 26, card.y + 136, 228, 130), def.Lore, _bodyStyle);
            string effect = def.Special switch
            {
                BeastSpecial.Devour => "稀有度 R 起：它击杀的怪为你回血。",
                BeastSpecial.Mist => "稀有度 R 起：周期性让周围敌怪迷失。",
                BeastSpecial.Charm => "稀有度 R 起：命中时有机会令怪倒戈。",
                _ => "",
            };
            GUI.Label(new Rect(card.x + 28, card.y + 272, 224, 46), effect, _smallStyle);
            if (InkButton(new Rect(card.x + 35, card.y + 326, 210, 48), $"与{def.Name}同行"))
                StartCoroutine(BeginRun(def.Id));
        }
        GUI.Label(new Rect(0, 606, 1280, 26), "两只同名同稀有度灵兽会合成更高一档：N → R → SR → SSR", _smallStyle);
        if (InkButton(new Rect(565, 646, 150, 44), "返回")) _screen = Screen.Menu;
    }

    private string PhaseText()
    {
        if (_director == null) return "";
        switch (_director.Phase)
        {
            case NightPhase.Day:
                return "白天 · 到篝火旁按 E 点燃";
            case NightPhase.Spawning:
                return $"黑夜 · 第 {_director.Wave} 波 · 已出 {_director.SpawnedInWave}/{_director.WaveCount}";
            case NightPhase.Clearing:
                return $"第 {_director.Wave} 波 · 清理余怪";
            case NightPhase.Breather:
                return $"第 {_director.Wave} 波已清 · 短暂休整";
            case NightPhase.RunWon:
                return "二十波已清";
            default:
                return "";
        }
    }

    private void DrawGameHud()
    {
        if (_player == null) return;
        GUI.color = Color.white;
        DrawPanel(new Rect(18, 18, 370, 136), Color.white);
        GUI.Label(new Rect(32, 27, 340, 28),
            $"生命 {_hp} / {CurrentMaxHp()}　等级 {_level.Level}　夜 {_director.Night}", _leftStyle);
        GUI.Label(new Rect(32, 58, 340, 26),
            _level.IsMax ? $"经验 {_level.Xp} · 已满级" : $"经验 {_level.Xp} / {_level.XpToNext}", _leftStyle);
        GUI.Label(new Rect(32, 86, 340, 26), PhaseText(), _leftStyle);
        if (_chillTimer > 0f) GUI.Label(new Rect(32, 112, 340, 24), "寒缓：移动速度下降", _smallStyle);
        else if (_invulnTimer > 0f) GUI.Label(new Rect(32, 112, 340, 24), "受击后的短暂无敌", _smallStyle);
        else if (_poisonTimer > 0f) GUI.Label(new Rect(32, 112, 340, 24), "中毒：持续掉血", _smallStyle);

        DrawPanel(new Rect(1082, 18, 180, 46), Color.white);
        GUI.Label(new Rect(1090, 27, 164, 28), $"魂魄：{_souls}", _bodyStyle);
        if (_screen == Screen.Game)
        {
            if (InkButton(new Rect(1110, 78, 130, 42), "暂停")) TogglePause();
            GUI.enabled = !_campfireLit;
            if (InkButton(new Rect(970, 78, 130, 42), "商人")) OpenDialogue();
            GUI.enabled = true;
        }

        var rosterText = new StringBuilder();
        rosterText.Append("灵兽队");
        for (int i = 0; i < _roster.Members.Count; i++)
        {
            RunCompanion member = _roster.Members[i];
            rosterText.Append('\n').Append(member.DisplayName).Append(" · ")
                .Append(BeastCatalog.RarityName(member.Rarity));
            if (member.IsFate) rosterText.Append(" · 本命");
            if (member.Special != BeastSpecial.None) rosterText.Append(" · ").Append(RosterSpecialName(member));
        }
        DrawPanel(new Rect(18, 164, 260, 42 + 26 * _roster.Members.Count), Color.white);
        GUI.Label(new Rect(32, 172, 232, 34 + 26 * _roster.Members.Count), rosterText.ToString(), _leftStyle);

        if (_noticeTime > 0f)
            GUI.Label(new Rect(360, 86, 560, 32), _notice, _bodyStyle);

        DrawMapLegend();
        string prompt = ContextPrompt();
        if (!string.IsNullOrEmpty(prompt) && _prayTime <= 0f)
            GUI.Label(new Rect(350, 560, 580, 30), prompt, _bodyStyle);

        if (_prayTime > 0f)
        {
            GUI.Label(new Rect(390, 600, 500, 28), $"祈祷天亮 {_prayTime:0.0} / {ShanhaiRules.CampfireHoldTime:0}", _bodyStyle);
            DrawPanel(new Rect(460, 632, 360, 12), new Color(.24f, .24f, .22f, .22f));
            DrawPanel(new Rect(460, 632, 360 * Mathf.Clamp01(_prayTime / ShanhaiRules.CampfireHoldTime), 12), new Color(.16f, .16f, .15f, .95f));
        }
        GUI.Label(new Rect(350, 670, 580, 28), "WASD 移动　E 点火 / 祈祷 / 对话　ESC 暂停", _smallStyle);
    }

    private string ContextPrompt()
    {
        if (_player == null) return "";
        Vector2 playerPos = _player.transform.position;
        if (!_campfireLit && _merchant != null && _merchant.activeInHierarchy
            && !_merchantArriving && Vector2.Distance(playerPos, _merchant.transform.position) <= 1.8f)
            return "E / A　与行脚灵商对话";
        float campDistance = playerPos.magnitude;
        if (campDistance <= ShanhaiRules.CampfireRange)
            return _campfireLit ? "长按 E / A　祈祷天亮" : "E / A　点燃篝火，进入黑夜";
        for (int i = 0; i < _chests.Count; i++)
            if (!_chests[i].Opened && Vector2.Distance(playerPos, _chests[i].Pos) <= ShanhaiRules.ChestInteractRadius)
                return "靠近宝箱　自动开启";
        for (int i = 0; i < _zones.Count; i++)
        {
            ZoneRuntime zone = _zones[i];
            if (!ZoneContains(zone, playerPos)) continue;
            return zone.Kind switch
            {
                ZoneKind.Mud => "泥地　移动速度下降",
                ZoneKind.Spring => "灵泉　持续恢复生命",
                ZoneKind.Thorns => "荆棘　持续造成伤害",
                ZoneKind.Wind => "疾风带　顺风加速，逆风减速",
                _ => "",
            };
        }
        return "";
    }

    private void DrawMapLegend()
    {
        DrawPanel(new Rect(1000, 140, 262, 142), new Color(.97f, .97f, .94f, .92f));
        GUI.Label(new Rect(1016, 148, 230, 24), "地图效果", _leftStyle);
        GUI.Label(new Rect(1016, 177, 230, 88), "灵泉　恢复生命\n泥地　移动减速\n荆棘　持续伤害\n疾风带　顺逆风速", _smallStyle);
    }

    private static string RosterSpecialName(RunCompanion member)
    {
        BeastDef def = BeastCatalog.Find(member.Id);
        return def == null ? "" : def.SpecialName;
    }

    private void DrawPause()
    {
        DrawDimOverlay();
        GUI.color = Color.white;
        DrawPanel(new Rect(360, 170, 560, 380), Color.white);
        GUI.Label(new Rect(360, 205, 560, 60), "静观", _headingStyle);
        GUI.Label(new Rect(360, 275, 560, 32), "墨色未动，山海仍在。", _bodyStyle);
        if (InkButton(new Rect(565, 355, 150, 48), "继续")) TogglePause();
        if (InkButton(new Rect(525, 425, 230, 48), "回到主页")) StartCoroutine(ReturnToMenu());
    }

    private void DrawDialogue()
    {
        DrawDimOverlay();
        GUI.color = Color.white;
        DrawPanel(new Rect(110, 300, 1060, 390), Color.white);
        GUI.Label(new Rect(140, 320, 1000, 42), "行脚灵商 · 云游子", _headingStyle);
        GUI.Label(new Rect(140, 365, 1000, 34), $"「第 {_merchantDay} 昼，灵物只留一件。今日魂魄：{_souls}」", _bodyStyle);
        for (int i = 0; i < MerchantGoods.Length; i++)
        {
            MerchantGood good = MerchantGoods[i];
            int column = i % 2;
            int row = i / 2;
            bool sold = i < _merchantPurchased.Length && _merchantPurchased[i];
            string status = sold ? "已售罄" : $"{good.Price} 魂魄";
            string text = $"{good.Name} · {status}\n{good.Description}";
            if (InkButton(new Rect(145 + column * 500, 425 + row * 82, 470, 68), text)) BuyMerchantGood(i);
        }
        if (InkButton(new Rect(565, 640, 150, 38), "暂且别过")) CloseDialogue();
    }

    private void DrawMetaGrowth()
    {
        GUI.color = Color.white;
        GUI.Label(new Rect(0, 36, 1280, 58), "局外养成 · 符箓谱", _headingStyle);
        GUI.Label(new Rect(0, 92, 1280, 28), $"魂魄 {MetaProgress.Data.Souls}　每项升级都会自动保存", _bodyStyle);
        for (int i = 0; i < BeastCatalog.FateChoices.Length; i++)
        {
            BeastDef def = BeastCatalog.FateChoices[i];
            Rect tab = new Rect(180 + i * 310, 128, 270, 46);
            if (InkButton(tab, i == _metaTab ? $"◆ {def.Name}" : def.Name)) _metaTab = i;
        }

        string fate = BeastCatalog.FateChoices[_metaTab].Id;
        DrawPanel(new Rect(70, 195, 550, 405), Color.white);
        DrawPanel(new Rect(660, 195, 550, 405), Color.white);
        GUI.Label(new Rect(90, 215, 510, 38), "本命符箓", _headingStyle);
        GUI.Label(new Rect(680, 215, 510, 38), "灵兽局外成长", _headingStyle);

        for (int node = 0; node < 3; node++)
        {
            int level = MetaProgress.NodeLevel(fate, node);
            int cost = MetaProgress.NodeCost(node, level);
            bool unlocked = MetaProgress.NodeUnlocked(fate, node);
            bool active = unlocked && level < 3 && MetaProgress.Data.Souls >= cost;
            string state = level >= 3 ? "已满" : !unlocked ? "需先解锁上一路符" : active ? $"升级 · {cost}" : $"魂魄不足 · {cost}";
            Rect row = new Rect(95, 275 + node * 92, 500, 76);
            DrawPanel(row, new Color(.93f, .93f, .90f, 1f));
            GUI.Label(new Rect(row.x + 14, row.y + 8, 260, 28),
                $"{MetaProgress.NodeName(node)} · {level}/3", _leftStyle);
            GUI.Label(new Rect(row.x + 14, row.y + 37, 300, 24), MetaProgress.NodeDescription(node), _smallStyle);
            GUI.enabled = active;
            if (InkButton(new Rect(row.x + 345, row.y + 15, 140, 44), state)) TryUpgradeMetaNode(node);
            GUI.enabled = true;
        }

        for (int stat = 0; stat < 4; stat++)
        {
            int value = MetaProgress.GrowthValue(fate, stat);
            int steps = (value - MetaProgress.GrowthBase(stat)) / MetaProgress.GrowthStep(stat);
            bool maxed = steps >= 20;
            bool active = !maxed && MetaProgress.Data.Souls >= 50;
            Rect row = new Rect(685, 270 + stat * 65, 500, 52);
            GUI.Label(new Rect(row.x, row.y + 4, 290, 25),
                $"{MetaProgress.GrowthName(stat)}  {value} · {steps}/20", _leftStyle);
            GUI.enabled = active;
            if (InkButton(new Rect(row.x + 335, row.y, 150, 42), maxed ? "已满" : "升级 · 50"))
                TryUpgradeMetaGrowth(stat);
            GUI.enabled = true;
        }
        GUI.Label(new Rect(685, 545, 500, 30), "每只本命独立保存一棵符箓树和成长数值。", _smallStyle);
        if (InkButton(new Rect(565, 635, 150, 44), "返回主页")) _screen = Screen.Menu;
    }

    private void DrawUpgrade()
    {
        DrawDimOverlay();
        GUI.color = Color.white;
        GUI.Label(new Rect(0, 62, 1280, 58), "升级 · 择一灵兽", _headingStyle);
        GUI.Label(new Rect(0, 122, 1280, 28),
            $"等级 {_level.Level}　还能领取 {_pendingOffers} 次", _bodyStyle);
        for (int i = 0; i < _offerIds.Length; i++)
        {
            string id = _offerIds[i];
            BeastDef def = BeastCatalog.Find(id);
            if (def == null) continue;
            bool merges = _roster.CanMerge(id);
            var card = new Rect(130 + i * 350, 180, 300, 390);
            DrawPanel(card, Color.white);
            GUI.Label(new Rect(card.x + 20, card.y + 26, 260, 52), def.Name, _headingStyle);
            GUI.Label(new Rect(card.x + 20, card.y + 88, 260, 28),
                merges ? "同名在手 · 领取后升一档" : "新灵兽 · N", _bodyStyle);
            GUI.Label(new Rect(card.x + 28, card.y + 140, 244, 130), def.Lore, _bodyStyle);
            GUI.Label(new Rect(card.x + 28, card.y + 274, 244, 30),
                def.Special == BeastSpecial.None ? "基础近战" : $"特殊技能 · {def.SpecialName}", _smallStyle);
            if (InkButton(new Rect(card.x + 45, card.y + 322, 210, 48), $"选择 · {def.Name}")) ChooseOffer(id);
        }
        GUI.Label(new Rect(0, 626, 1280, 26), "队伍已满时，只会给出可合成的同名灵兽", _smallStyle);
    }

    private void DrawDeath()
    {
        DrawDimOverlay();
        GUI.color = Color.white;
        DrawPanel(new Rect(365, 195, 550, 330), Color.white);
        GUI.Label(new Rect(365, 225, 550, 78), "YOU DIED", _titleStyle);
        GUI.Label(new Rect(365, 315, 550, 34), "魂归山海，篝火暂熄。", _bodyStyle);
        if (Time.unscaledTime >= _deathRevealAt)
        {
            if (InkButton(new Rect(500, 410, 280, 52), "确认 · 返回主页")) StartCoroutine(ReturnToMenu());
        }
        else
        {
            GUI.Label(new Rect(365, 410, 550, 30), "……", _bodyStyle);
        }
    }

    private void DrawVictory()
    {
        DrawDimOverlay();
        GUI.color = Color.white;
        DrawPanel(new Rect(365, 190, 550, 330), Color.white);
        GUI.Label(new Rect(365, 225, 550, 64), "二十夜已尽", _headingStyle);
        GUI.Label(new Rect(365, 300, 550, 40), "山海暂宁。", _bodyStyle);
        GUI.Label(new Rect(365, 366, 550, 32), $"等级 {_level.Level} · 灵兽 {_roster.Count} 只 · 魂魄 {_souls}", _bodyStyle);
        GUI.Label(new Rect(365, 432, 550, 30), "三秒后回到主页", _smallStyle);
    }
}
