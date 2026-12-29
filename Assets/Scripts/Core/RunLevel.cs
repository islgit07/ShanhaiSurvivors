using System;

namespace Shanhai
{
    /// <summary>局内等级，纯数据对象，不写存档。规则与 Godot v0.0023 RunLevel 一致。</summary>
    public sealed class RunLevel
    {
        public int Level { get; private set; } = 1;
        public int Xp { get; private set; }
        public int XpToNext => ShanhaiRules.LevelXpBase + (Level - 1) * ShanhaiRules.LevelXpStep;
        public bool IsMax => Level >= ShanhaiRules.LevelMax;

        public void Reset()
        {
            Level = 1;
            Xp = 0;
        }

        public void Restore(int level, int xp)
        {
            Level = Math.Clamp(level, 1, ShanhaiRules.LevelMax);
            Xp = Math.Max(0, xp);
            if (IsMax) Xp = 0;
            else Xp = Math.Min(Xp, XpToNext - 1);
        }

        public bool AddXp(int amount, out int levelsGained)
        {
            levelsGained = 0;
            if (amount <= 0 || IsMax) return false;
            Xp += amount;
            while (!IsMax && Xp >= XpToNext)
            {
                Xp -= XpToNext;
                Level++;
                levelsGained++;
            }
            return true;
        }
    }
}
