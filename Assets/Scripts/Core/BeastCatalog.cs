using System;
using System.Collections.Generic;
using System.Linq;

namespace Shanhai
{
    public enum BeastRarity
    {
        N = 0,
        R = 1,
        SR = 2,
        SSR = 3,
    }

    public enum BeastSpecial
    {
        None = 0,
        Devour = 1,
        Mist = 2,
        Charm = 3,
    }

    public sealed class BeastDef
    {
        public string Id { get; }
        public string Name { get; }
        public string Lore { get; }
        public BeastSpecial Special { get; }

        public BeastDef(string id, string name, string lore, BeastSpecial special)
        {
            Id = id;
            Name = name;
            Lore = lore;
            Special = special;
        }

        public string SpecialName => Special switch
        {
            BeastSpecial.Devour => "吞噬",
            BeastSpecial.Mist => "迷雾",
            BeastSpecial.Charm => "颠倒",
            _ => "近战",
        };
    }

    /// <summary>三只本命与六只占位灵兽。名字、说明和技能对应 Godot v0.0023 的 BeastCatalog / SpiritDef。</summary>
    public static class BeastCatalog
    {
        public static readonly BeastDef Taotie = new(
            "taotie", "饕餮", "山海经中的贪食之兽，形如羊身人面。", BeastSpecial.Devour);
        public static readonly BeastDef Zhulong = new(
            "zhulong", "烛龙", "山海经中的钟山之神，睁眼为昼、闭眼为夜。", BeastSpecial.Mist);
        public static readonly BeastDef Qiongqi = new(
            "qiongqi", "穷奇", "山海经中的凶兽，形如虎而有翼。", BeastSpecial.Charm);

        public static readonly IReadOnlyList<BeastDef> All = new List<BeastDef>
        {
            Taotie, Zhulong, Qiongqi,
            new("A", "灵兽·甲", "六只占位灵兽之一，只有基础近战。", BeastSpecial.None),
            new("B", "灵兽·乙", "六只占位灵兽之一，只有基础近战。", BeastSpecial.None),
            new("C", "灵兽·丙", "六只占位灵兽之一，只有基础近战。", BeastSpecial.None),
            new("D", "灵兽·丁", "六只占位灵兽之一，只有基础近战。", BeastSpecial.None),
            new("E", "灵兽·戊", "六只占位灵兽之一，只有基础近战。", BeastSpecial.None),
            new("F", "灵兽·己", "六只占位灵兽之一，只有基础近战。", BeastSpecial.None),
        };

        public static readonly BeastDef[] FateChoices = { Taotie, Zhulong, Qiongqi };

        public static BeastDef Find(string id) => All.FirstOrDefault(d => d.Id == id);
        public static bool Contains(string id) => Find(id) != null;
        public static string NameOf(string id) => Find(id)?.Name ?? id;

        public static string RarityName(BeastRarity rarity) => rarity switch
        {
            BeastRarity.N => "N",
            BeastRarity.R => "R",
            BeastRarity.SR => "SR",
            _ => "SSR",
        };
    }
}
