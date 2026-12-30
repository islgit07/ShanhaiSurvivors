using System.Collections.Generic;
using UnityEngine;

namespace Shanhai
{
    public sealed class MonsterCodexEntry
    {
        public int Kind { get; }
        public string Name { get; }
        public string Source { get; }
        public string Mechanic { get; }
        public int FirstWave { get; }
        public Color Tint { get; }

        public MonsterCodexEntry(int kind, string name, string source, string mechanic, int firstWave, Color tint)
        {
            Kind = kind; Name = name; Source = source; Mechanic = mechanic; FirstWave = firstWave; Tint = tint;
        }
    }

    public static class MonsterCodex
    {
        public static readonly IReadOnlyList<MonsterCodexEntry> All = new[]
        {
            new MonsterCodexEntry(ShanhaiRules.ShamblerKind, "游魂", "山海荒野", "缓慢追踪并接触造成伤害。", 1, new Color(.18f,.18f,.17f)),
            new MonsterCodexEntry(ShanhaiRules.ArmorKind, "甲怪", "山海荒野", "拥有两层护甲，先抵消两次攻击。", 2, new Color(.91f,.78f,.58f)),
            new MonsterCodexEntry(ShanhaiRules.RangedKind, "远程怪", "山海荒野", "保持距离，蓄力后向落点发射攻击。", 4, new Color(1f,.60f,.76f)),
            new MonsterCodexEntry(ShanhaiRules.SlowKind, "冰慢怪", "寒渊", "接触施加寒缓，短时间降低移动速度。", 5, new Color(.55f,.85f,1f)),
            new MonsterCodexEntry(ShanhaiRules.ZhengKind, "狰", "西山经", "靠近后蓄力突进，直线冲撞玩家。", 8, new Color(.95f,.46f,.36f)),
            new MonsterCodexEntry(ShanhaiRules.QinyuanKind, "钦原", "北山经", "接触施加中毒，持续扣除生命。", 9, new Color(.72f,.42f,.92f)),
            new MonsterCodexEntry(ShanhaiRules.BifangKind, "毕方", "东山经", "死亡后留下短暂灼烧火区。", 10, new Color(1f,.52f,.28f)),
            new MonsterCodexEntry(ShanhaiRules.MengjiKind, "孟极", "北山经", "潜伏接近，进入范围后发动伏击。", 11, new Color(.78f,.78f,.84f)),
            new MonsterCodexEntry(ShanhaiRules.ZiyuKind, "足訾", "中山经", "周期性发出号角，为附近怪物加速。", 12, new Color(.98f,.84f,.40f)),
            new MonsterCodexEntry(ShanhaiRules.ZhujianKind, "诸犍", "北山经", "靠近时周期性吼退玩家。", 13, new Color(.82f,.50f,.78f)),
        };
    }
}
