using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Shanhai;
using UnityEditor;
using UnityEngine;

/// <summary>不启动播放器也能跑的规则冒烟，验证从 Godot 迁来的纯数据层。</summary>
public static class ShanhaiMigrationSmoke
{
    [Serializable]
    private sealed class Check
    {
        public string name;
        public bool pass;
    }

    [Serializable]
    private sealed class Report
    {
        public string result;
        public int passed;
        public int total;
        public List<Check> checks;
    }

    private sealed class SpawnContext
    {
        public int Active;
        public int Pending;
        public int Attempts;

        public bool Spawn(int index)
        {
            Attempts++;
            Pending++;
            return true;
        }
    }

    public static void Run()
    {
        var checks = new List<Check>();
        void CheckThat(string name, bool pass) => checks.Add(new Check { name = name, pass = pass });

        CheckThat("wave_formula_wave1", ShanhaiRules.MonstersForWave(1) == 15);
        CheckThat("wave_formula_monotonic", Enumerable.Range(2, 19)
            .All(w => ShanhaiRules.MonstersForWave(w) > ShanhaiRules.MonstersForWave(w - 1)));
        int total = Enumerable.Range(1, 20).Sum(w => ShanhaiRules.MonstersForWave(w));
        CheckThat("twenty_wave_total_3015", total == 3015);
        CheckThat("wave_cadence_strictly_faster", Enumerable.Range(2, 19)
            .All(w => ShanhaiRules.WaveSpawnInterval(w) < ShanhaiRules.WaveSpawnInterval(w - 1)));
        CheckThat("initial_burst_and_batch", ShanhaiRules.WaveInitialBurst(1) == 1
            && ShanhaiRules.WaveBatch(1) == 4 && ShanhaiRules.WaveBatch(20) == 13);
        CheckThat("kind_unlocks_use_original_thresholds", ShanhaiRules.AvailableKinds(1) == 1
            && ShanhaiRules.AvailableKinds(2) == 2 && ShanhaiRules.AvailableKinds(4) == 4
            && ShanhaiRules.AvailableKinds(6) == 5 && ShanhaiRules.AvailableKinds(16) == 10);
        CheckThat("high_tier_kind_pattern_reaches_all_six", ShanhaiRules.KindForWave(16, 7) >= ShanhaiRules.ZhengKind
            && ShanhaiRules.KindForWave(20, 12) <= ShanhaiRules.ZhujianKind);
        CheckThat("high_tier_skill_values_migrated", ShanhaiRules.DashChargeTime > 0f
            && ShanhaiRules.FireZoneDuration > 0f && ShanhaiRules.HornSpeedMul > 1f
            && ShanhaiRules.RoarKnockback > 0f);
        CheckThat("map_zone_values_migrated", ShanhaiRules.MudSpeedMul < 1f
            && ShanhaiRules.SpringHealInterval > 0f && ShanhaiRules.ThornsInterval > 0f
            && ShanhaiRules.WindSpeedMul > 1f);
        CheckThat("monster_hp_growth", ShanhaiRules.MonsterHpForWave(1) == 2
            && ShanhaiRules.MonsterHpForWave(4) == 2 && ShanhaiRules.MonsterHpForWave(7) == 3);

        var level = new RunLevel();
        CheckThat("level_curve", level.Level == 1 && level.XpToNext == 25);
        bool changed24 = level.AddXp(24, out int gained24);
        CheckThat("level_no_premature_up", changed24 && gained24 == 0 && level.Level == 1 && level.Xp == 24);
        bool changed25 = level.AddXp(1, out int gained25);
        CheckThat("level_up_and_carry", changed25 && gained25 == 1 && level.Level == 2 && level.Xp == 0
            && level.XpToNext == 40);
        level.Reset();
        level.AddXp(100, out int multi);
        CheckThat("multi_level_add", multi == 2 && level.Level == 3 && level.Xp == 35);
        CheckThat("level_rejects_nonpositive", !level.AddXp(0, out _) && !level.AddXp(-1, out _));

        var roster = new RunRoster();
        roster.SetFate("taotie");
        CheckThat("roster_fate_slot", roster.Count == 1 && roster.Members[0].IsFate
            && roster.RarityOf("taotie") == 0 && roster.Members[0].Special == BeastSpecial.None);
        roster.TryApply("taotie", out _);
        CheckThat("roster_n_to_r_unlocks_special", roster.Count == 1
            && roster.RarityOf("taotie") == 1 && roster.Members[0].Special == BeastSpecial.Devour);
        roster.TryApply("taotie", out _);
        roster.TryApply("taotie", out _);
        CheckThat("roster_r_r_chain_to_sr", roster.Count == 1 && roster.RarityOf("taotie") == 2);
        foreach (string id in new[] { "A", "B", "C", "D", "E" }) roster.TryApply(id, out _);
        CheckThat("roster_six_slots", roster.Count == RunRoster.MaxSlots);
        CheckThat("roster_full_rejects_new_name", !roster.TryApply("zhulong", out _));
        CheckThat("roster_full_still_allows_merge", roster.TryApply("A", out _) && roster.RarityOf("A") == 1);
        string[] offer = roster.PickOffer(new System.Random(7));
        CheckThat("roster_offer_three_unique", offer.Length == 3 && offer.Distinct().Count() == 3);
        CheckThat("roster_full_offer_mergeable", offer.All(roster.CanMerge));
        CheckThat("roster_unknown_rejected", !roster.TryApply("not-a-beast", out _));

        var specials = new RunRoster();
        specials.SetFate("zhulong");
        specials.TryApply("zhulong", out _);
        CheckThat("mist_special_at_r", specials.Members[0].Special == BeastSpecial.Mist);
        specials.SetFate("qiongqi");
        specials.TryApply("qiongqi", out _);
        CheckThat("charm_special_at_r", specials.Members[0].Special == BeastSpecial.Charm);

        TestNightDirector(checks);

        int passed = checks.Count(c => c.pass);
        var report = new Report
        {
            result = passed == checks.Count ? "PASS" : "FAIL",
            passed = passed,
            total = checks.Count,
            checks = checks,
        };
        string logDir = Path.Combine(Directory.GetCurrentDirectory(), "Logs");
        Directory.CreateDirectory(logDir);
        string reportPath = Path.Combine(logDir, "migration-smoke.json");
        File.WriteAllText(reportPath, JsonUtility.ToJson(report, true), new UTF8Encoding(false));
        foreach (Check check in checks.Where(c => !c.pass)) Debug.LogError("[SHANHAI-SMOKE] FAIL " + check.name);
        Debug.Log($"[SHANHAI-SMOKE] {report.result} {passed}/{checks.Count} -> {reportPath}");
        EditorApplication.Exit(passed == checks.Count ? 0 : 1);
    }

    private static void TestNightDirector(List<Check> checks)
    {
        void CheckThat(string name, bool pass) => checks.Add(new Check { name = name, pass = pass });

        var ctx = new SpawnContext();
        var director = new NightDirector(ctx.Spawn);
        int dawnEvents = 0;
        int victoryEvents = 0;
        director.DawnCame += () => dawnEvents++;
        director.RunWonEvent += () => victoryEvents++;
        CheckThat("director_starts_day", director.Phase == NightPhase.Day
            && director.Night == 0 && director.Wave == 0);

        bool ignited = director.Ignite();
        CheckThat("director_ignite_first_night", ignited && director.Phase == NightPhase.Spawning
            && director.Night == 1 && director.Wave == 1 && director.SpawnedInWave == 1 && ctx.Pending == 1);
        AdvanceUntilTerminal(director, ctx);
        CheckThat("director_wave1_clears_to_breather", director.Phase == NightPhase.Breather
            && director.Wave == 1 && director.SpawnedInWave == 15 && director.WaveCleared);
        director.Tick(5.1f, 0, 0);
        CheckThat("director_next_wave_after_breather", director.Phase == NightPhase.Spawning && director.Wave == 2);
        bool dawned = director.Dawn();
        CheckThat("director_dawn_keeps_unfinished_wave", dawned && director.Phase == NightPhase.Day
            && director.Wave == 2 && !director.WaveCleared && dawnEvents == 1);
        director.Ignite();
        CheckThat("director_replays_unfinished_wave", director.Night == 2 && director.Wave == 2);
        AdvanceUntilTerminal(director, ctx);
        CheckThat("director_wave2_clears", director.Phase == NightPhase.Breather && director.Wave == 2
            && director.SpawnedInWave == 21);
        director.Dawn();
        director.Ignite();
        CheckThat("director_advances_after_cleared_wave", director.Night == 3 && director.Wave == 3);

        var fullCtx = new SpawnContext();
        var full = new NightDirector(fullCtx.Spawn);
        int won = 0;
        full.RunWonEvent += () => won++;
        full.Ignite();
        var actual = new int[21];
        int guard = 0;
        while (full.Phase != NightPhase.RunWon && guard++ < 100)
        {
            AdvanceUntilTerminal(full, fullCtx, true);
            if (full.Phase == NightPhase.RunWon || full.Phase == NightPhase.Breather)
                actual[full.Wave] = full.SpawnedInWave;
            if (full.Phase == NightPhase.RunWon) break;
            full.Tick(5.1f, 0, 0);
        }
        CheckThat("director_reaches_run_won", full.Phase == NightPhase.RunWon && full.Wave == 20 && won == 1);
        CheckThat("director_all_wave_counts_match", Enumerable.Range(1, 20)
            .All(w => actual[w] == ShanhaiRules.MonstersForWave(w)));
        CheckThat("director_spawned_total_is_3015", actual.Sum() == 3015);
    }

    private static void AdvanceUntilTerminal(NightDirector director, SpawnContext ctx, bool killImmediately = false)
    {
        int guard = 0;
        while ((director.Phase == NightPhase.Spawning || director.Phase == NightPhase.Clearing)
               && guard++ < 200000)
        {
            director.Tick(0.05f, ctx.Active, ctx.Pending);
            ctx.Active += ctx.Pending;
            ctx.Pending = 0;
            if (killImmediately ||
                (director.Phase == NightPhase.Spawning && director.SpawnedInWave >= director.WaveCount))
                ctx.Active = 0;
            if (director.Phase == NightPhase.Clearing) ctx.Active = 0;
        }
    }
}
