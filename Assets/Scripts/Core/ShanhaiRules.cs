using System;

namespace Shanhai
{
    /// <summary>山海幻灵 Unity 版共用的数值与波次公式，来源为 Godot v0.0023 的 GameDefs / MonsterField。</summary>
    public static class ShanhaiRules
    {
        public const float WorldHalf = 28f;
        public const float MasterBodyRadius = 0.35f;
        public const float MasterMoveSpeed = 8f;
        public const int MasterMaxHp = 8;
        public const float MasterInvulnTime = 1.25f;
        public const int MonsterContactDamage = 1;
        public const float MonsterMoveSpeed = 2.2f;
        public const float MonsterSpawnMinDist = 4f;
        public const float MonsterSpawnMaxDist = 8f;
        public const int MonsterMaxActive = 128;
        public const int MonsterPoolSize = 160;
        public const float MonsterSpawnWarnTime = 0.8f;
        public const float WarnBlinkRate = 10f;
        public const float MonsterDeathFadeTime = 0.25f;
        public const float CampfireRange = 2f;
        public const float CampfireHoldTime = 3f;
        public const float WaveBreatherTime = 5f;
        public const int NightWaveTotal = 20;
        public const int LevelXpPerKill = 1;
        public const int LevelXpBase = 25;
        public const int LevelXpStep = 15;
        public const int LevelMax = 30;
        public const float DeathRestartDelay = 1f;
        public const float VictoryRestartDelay = 3f;
        public const int SoulPickupValue = 1;
        public const int SoulPickupPoolSize = 64;
        public const int ChestCountMin = 2;
        public const int ChestCountMax = 3;
        public const int ChestSouls = 30;
        public const float ChestHealChance = .5f;
        public const int ChestHealAmount = 2;
        public const float ChestInteractRadius = .72f;

        public const int ShamblerKind = 0;
        public const int ArmorKind = 1;
        public const int RangedKind = 2;
        public const int SlowKind = 3;
        public const int ZhengKind = 4;
        public const int QinyuanKind = 5;
        public const int BifangKind = 6;
        public const int MengjiKind = 7;
        public const int ZiyuKind = 8;
        public const int ZhujianKind = 9;

        public const int MonsterHp = 2;
        public const int MonsterArmor = 2;
        public const float RangedReach = 3f;
        public const float RangedRadius = 0.85f;
        public const float RangedWindup = 0.9f;
        public const float RangedCooldown = 2.4f;
        public const int RangedDamage = 1;
        public const float ChillDuration = 2f;
        public const float ChillSpeedMul = 0.65f;
        public const float ChillRecovery = 4f;
        public const float PoisonDuration = 3f;
        public const float PoisonTickInterval = 1.5f;
        public const int PoisonDamage = 1;
        public const float DashTriggerRange = 4f;
        public const float DashChargeTime = .5f;
        public const float DashDuration = .4f;
        public const float DashSpeed = 7f;
        public const float DashCooldown = 3f;
        public const float LurkTriggerRange = 2.5f;
        public const float HornInterval = 3f;
        public const float HornRadius = 3f;
        public const float HornSpeedMul = 1.4f;
        public const float HornBuffDuration = 2f;
        public const float RoarInterval = 4f;
        public const float RoarRadius = 2f;
        public const float RoarKnockback = 1.5f;
        public const float FireZoneRadius = 1f;
        public const float FireZoneDuration = 3f;
        public const float FireZoneTickInterval = 1.2f;
        public const int FireZoneDamage = 1;
        public const float SpringHealInterval = 2f;
        public const float ThornsInterval = 1.2f;
        public const int ThornsDamage = 1;
        public const float MudSpeedMul = .58f;
        public const float WindSpeedMul = 1.35f;

        public const float BeastBaseCooldown = 1f;
        public const float SpiritFollowBaseSpeed = 6.4f;
        public const float SpiritEngageRange = 4f;
        public const float SpiritFollowStopRadius = 0.16f;
        public const int CharmBonusHp = 2;
        public const float AllyStrikeInterval = 0.8f;

        public static readonly int[] BeastDamage = { 2, 3, 4, 6 };
        public static readonly float[] BeastCooldown = { 1f, 0.85f, 0.7f, 0.55f };
        public static readonly float[] BeastRange = { 1f, 1.1f, 1.2f, 1.35f };
        public static readonly int[] DevourHeal = { 0, 1, 1, 2 };
        public static readonly float[] MistCooldown = { 0f, 14f, 11f, 9f };
        public static readonly float[] MistDuration = { 0f, 2.5f, 3.5f, 4.5f };
        public static readonly float[] MistRadius = { 0f, 3.2f, 4f, 5f };
        public static readonly float[] CharmChance = { 0f, 0.18f, 0.28f, 0.40f };
        public static readonly float[] CharmDuration = { 0f, 4f, 5f, 7f };

        public static int MonstersForWave(int wave) =>
            wave <= 0 ? 0 : 12 + wave * 3 + (3 * wave * wave) / 4;

        public static int WaveBatch(int wave) => 3 + (int)Math.Ceiling(wave / 2f);

        public static float WaveSpawnInterval(int wave) =>
            Math.Max(0.55f, 1.05f - 0.025f * (wave - 1));

        public static int WaveInitialBurst(int wave) => Math.Min(4, 1 + wave / 3);

        public static int MonsterHpForWave(int wave) =>
            MonsterHp + Math.Max(0, (wave - 3) / 4);

        private static readonly int[] KindPattern =
        {
            ShamblerKind, ArmorKind, ShamblerKind, RangedKind, SlowKind, ArmorKind, RangedKind,
            ZhengKind, QinyuanKind, BifangKind, MengjiKind, ZiyuKind, ZhujianKind,
        };

        public static int AvailableKinds(int wave)
        {
            if (wave >= 16) return 10;
            if (wave >= 14) return 9;
            if (wave >= 12) return 8;
            if (wave >= 10) return 7;
            if (wave >= 8) return 6;
            if (wave >= 6) return 5;
            if (wave >= 4) return 4;
            if (wave >= 3) return 3;
            if (wave >= 2) return 2;
            return 1;
        }

        public static int KindForWave(int wave, int index)
        {
            if (wave < 2) return ShamblerKind;
            int available = AvailableKinds(wave);
            int kind = KindPattern[(index + wave - 2) % KindPattern.Length];
            return kind < available ? kind : ShamblerKind;
        }
    }
}
