using Shanhai;
using UnityEngine;

public sealed partial class ShanhaiUnityApp
{
    private enum MerchantGoodKind { Heal, Body, Attack, Agility }

    private sealed class MerchantGood
    {
        public string Name;
        public string Description;
        public int Price;
        public MerchantGoodKind Kind;

        public MerchantGood(string name, string description, int price, MerchantGoodKind kind)
        {
            Name = name;
            Description = description;
            Price = price;
            Kind = kind;
        }
    }

    private static readonly MerchantGood[] MerchantGoods =
    {
        new MerchantGood("灵露", "立即回复 2 点生命", 15, MerchantGoodKind.Heal),
        new MerchantGood("护心符", "本命厚土符 +1 级", 30, MerchantGoodKind.Body),
        new MerchantGood("锐灵石", "本命初始攻击 +2", 35, MerchantGoodKind.Attack),
        new MerchantGood("疾风铃", "本命初始敏捷 +2", 35, MerchantGoodKind.Agility),
    };

    private void ResetMerchantStock()
    {
        _merchantPurchased = new bool[MerchantGoods.Length];
        _merchantDay = Mathf.Max(1, _merchantDay + 1);
    }

    private bool BuyMerchantGood(int index)
    {
        if (_screen != Screen.Dialogue || index < 0 || index >= MerchantGoods.Length) return false;
        if (_merchantPurchased[index])
        {
            ShowNotice("这件灵物今日已售罄");
            return false;
        }
        MerchantGood good = MerchantGoods[index];
        if (_souls < good.Price)
        {
            ShowNotice("魂魄不足");
            return false;
        }
        string fate = _roster.FateId;
        bool applied = good.Kind switch
        {
            MerchantGoodKind.Heal => _hp < CurrentMaxHp() && ApplyMerchantHeal(),
            MerchantGoodKind.Body => MetaProgress.GrantNodeLevel(fate, 0),
            MerchantGoodKind.Attack => MetaProgress.GrantGrowthStep(fate, 2),
            MerchantGoodKind.Agility => MetaProgress.GrantGrowthStep(fate, 3),
            _ => false,
        };
        if (!applied)
        {
            ShowNotice(good.Kind == MerchantGoodKind.Heal ? "生命已满" : "这项养成已达上限");
            return false;
        }
        _souls -= good.Price;
        _merchantPurchased[index] = true;
        ShowNotice($"已购 {good.Name} · -{good.Price} 魂魄");
        return true;
    }

    private bool ApplyMerchantHeal()
    {
        HealPlayer(2);
        return true;
    }

    private int CurrentMaxHp()
    {
        string fate = _roster.FateId;
        return ShanhaiRules.MasterMaxHp + (string.IsNullOrEmpty(fate) ? 0 : MetaProgress.NodeLevel(fate, 0));
    }

    private float CurrentMoveSpeed()
    {
        string fate = _roster.FateId;
        int flow = string.IsNullOrEmpty(fate) ? 0 : MetaProgress.NodeLevel(fate, 1);
        return ShanhaiRules.MasterMoveSpeed * (1f + flow * .03f);
    }

    private int CurrentCompanionDamage(RunCompanion member, int rarity)
    {
        string fate = _roster.FateId;
        int bonus = string.IsNullOrEmpty(fate) ? 0 : MetaProgress.NodeLevel(fate, 2);
        if (member != null)
        {
            int attack = MetaProgress.GrowthValue(member.Id, 2) - MetaProgress.GrowthBase(2);
            bonus += Mathf.Max(0, attack / 2);
        }
        return ShanhaiRules.BeastDamage[rarity] + bonus;
    }

    private float CurrentCompanionCooldown(RunCompanion member, int rarity)
    {
        float cooldown = ShanhaiRules.BeastCooldown[rarity];
        if (member == null) return cooldown;
        int agility = MetaProgress.GrowthValue(member.Id, 3) - MetaProgress.GrowthBase(3);
        return cooldown / (1f + Mathf.Max(0, agility) * .02f);
    }

    private void TryUpgradeMetaNode(int node)
    {
        string fate = BeastCatalog.FateChoices[_metaTab].Id;
        if (!MetaProgress.TryUpgradeNode(fate, node)) ShowNotice("魂魄不足、前置未解锁或已达上限");
    }

    private void TryUpgradeMetaGrowth(int stat)
    {
        string fate = BeastCatalog.FateChoices[_metaTab].Id;
        if (!MetaProgress.TryUpgradeGrowth(fate, stat)) ShowNotice("魂魄不足或已达上限");
    }
}
