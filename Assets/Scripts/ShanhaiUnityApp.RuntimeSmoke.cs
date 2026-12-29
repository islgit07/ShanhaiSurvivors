#if DEVELOPMENT_BUILD || UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using Shanhai;
using UnityEngine;

public sealed partial class ShanhaiUnityApp
{
    [Serializable]
    private sealed class RuntimeCheck
    {
        public string name;
        public bool pass;
        public string detail;
    }

    [Serializable]
    private sealed class RuntimeReport
    {
        public string result;
        public int passed;
        public int total;
        public int width;
        public int height;
        public List<RuntimeCheck> checks;
    }

    /// <summary>
    /// 开发构建的内置冒烟：自动走一遍选本命→升级→入夜→天亮→死亡→胜利，
    /// 并保存真实 Game View 截图。仅以命令行参数 --migration-runtime-smoke 触发。
    /// </summary>
    private IEnumerator RunMigrationRuntimeSmoke()
    {
        MetaProgress.PersistenceEnabled = false;
        MetaProgress.ResetForSmoke();
        RunSave.PersistenceEnabled = false;
        RunSave.ResetForSmoke();
        string logDir = Path.Combine(Directory.GetCurrentDirectory(), "Logs");
        Directory.CreateDirectory(logDir);
        var checks = new List<RuntimeCheck>();
        void Check(string name, bool pass, string detail = "") =>
            checks.Add(new RuntimeCheck { name = name, pass = pass, detail = detail });

        yield return null;
        yield return null;
        Check("boot_on_menu", _screen == Screen.Menu && _worldRoot == null && Camera.main != null);
        yield return Capture(logDir, "runtime-menu.png");
        Check("menu_screenshot", CaptureExists(logDir, "runtime-menu.png"));

        _screen = Screen.SpiritSelect;
        yield return null;
        Check("spirit_select_opens", _screen == Screen.SpiritSelect);
        yield return Capture(logDir, "runtime-spirits.png");
        Check("spirit_select_screenshot", CaptureExists(logDir, "runtime-spirits.png"));

        MetaProgress.Data.Souls = 200;
        bool nodeUpgrade = MetaProgress.TryUpgradeNode("taotie", 0);
        bool growthUpgrade = MetaProgress.TryUpgradeGrowth("taotie", 2);
        Check("meta_talisman_and_growth_upgrade", nodeUpgrade && growthUpgrade
            && MetaProgress.NodeLevel("taotie", 0) == 1
            && MetaProgress.GrowthValue("taotie", 2) == MetaProgress.GrowthBase(2) + MetaProgress.GrowthStep(2),
            $"souls={MetaProgress.Data.Souls} node={MetaProgress.NodeLevel("taotie", 0)} attack={MetaProgress.GrowthValue("taotie", 2)}");
        MetaProgress.ResetForSmoke();

        yield return BeginRun("taotie");
        yield return new WaitForSecondsRealtime(0.9f);
        Check("run_starts_with_fate_and_world",
            _screen == Screen.Game && _running && _player != null && _worldRoot != null
            && _roster.Count == 1 && _roster.FateId == "taotie" && _companions.Count == 1
            && _campfire != null && _merchant != null && _campfireLit == false,
            $"roster={_roster.Count} companions={_companions.Count} obstacles={_obstacles.Count}");
        Check("world_has_ink_obstacles", _obstacles.Count >= 40, $"obstacles={_obstacles.Count}");
        Check("world_has_effect_zones", _zones.Count >= 4, $"zones={_zones.Count}");
        Check("world_has_chests", _chests.Count >= ShanhaiRules.ChestCountMin,
            $"chests={_chests.Count}");
        SaveRunSnapshot();
        RunSaveData snapshot = RunSave.Load();
        Check("run_snapshot_serializes", snapshot != null && snapshot.Valid
            && snapshot.FateId == "taotie" && snapshot.WorldSeed == _worldSeed,
            $"snapshot={snapshot != null} fate={snapshot?.FateId} seed={snapshot?.WorldSeed}");
        yield return ResumeRun();
        yield return new WaitForSecondsRealtime(.8f);
        Check("run_snapshot_resumes", _screen == Screen.Game && _running
            && _roster.FateId == "taotie" && _player != null && _worldRoot != null,
            $"screen={_screen} roster={_roster.FateId}");
        int soulsBeforeChest = _souls;
        int hpBeforeChest = _hp;
        ChestRuntime chestFixture = _chests.Count > 0 ? _chests[0] : null;
        if (chestFixture != null) OpenChest(chestFixture);
        Check("chest_opens_and_rewards", chestFixture != null && chestFixture.Opened
            && (_souls > soulsBeforeChest || _hp > hpBeforeChest),
            $"opened={chestFixture?.Opened} souls={_souls} hp={_hp}");
        SpawnMonster(ShanhaiRules.ZhengKind, 3, (Vector2)_player.transform.position + new Vector2(3f, 0f));
        MonsterRuntime zheng = _monsters[_monsters.Count - 1];
        UpdateMonsters(0.016f);
        Check("zheng_enters_charge_phase", zheng.SpecialPhase == 1, $"phase={zheng.SpecialPhase}");
        zheng.Dead = true;
        CleanupDeadMonsters();
        yield return Capture(logDir, "runtime-day.png");
        Check("day_screenshot", CaptureExists(logDir, "runtime-day.png"));

        Vector2 beforeMove = _player.transform.position;
        ApplyPlayerMovement(Vector2.right, 0.25f);
        Vector2 afterMove = _player.transform.position;
        ApplyPlayerMovement(Vector2.left, 0.25f);
        Vector2 backAtCamp = _player.transform.position;
        Debug.Log($"[SHANHAI-INPUT-DEBUG] move from={beforeMove} right={afterMove} back={backAtCamp} " +
                  $"D={Input.GetKey(KeyCode.D)} A={Input.GetKey(KeyCode.A)} W={Input.GetKey(KeyCode.W)} " +
                  $"S={Input.GetKey(KeyCode.S)} R={Input.GetKey(KeyCode.RightArrow)} L={Input.GetKey(KeyCode.LeftArrow)} " +
                  $"axisH={Input.GetAxisRaw("Horizontal"):0.00} axisV={Input.GetAxisRaw("Vertical"):0.00}");
        Check("player_changes_position_with_move_input",
            afterMove.x > beforeMove.x + 1.5f && Mathf.Abs(afterMove.y - beforeMove.y) < 0.01f,
            $"from={beforeMove} to={afterMove}");

        TogglePause();
        yield return null;
        Check("pause_opens", _screen == Screen.Pause && _running);
        yield return Capture(logDir, "runtime-pause.png");
        TogglePause();
        Check("pause_resumes", _screen == Screen.Game && _running);

        OpenDialogue();
        yield return null;
        Check("merchant_dialogue_opens", _screen == Screen.Dialogue);
        _souls = 100;
        _hp = CurrentMaxHp() - 1;
        bool bought = BuyMerchantGood(0);
        Check("merchant_purchase_applies_and_marks_stock", bought && _merchantPurchased[0]
            && _hp == CurrentMaxHp() && _souls == 85,
            $"bought={bought} hp={_hp} souls={_souls}");
        yield return Capture(logDir, "runtime-dialogue.png");
        CloseDialogue();
        Check("merchant_dialogue_closes", _screen == Screen.Game);

        _pendingOffers = 1;
        OpenUpgrade();
        yield return null;
        Check("upgrade_opens_with_three_offers", _screen == Screen.Upgrade && _offerIds.Length == 3);
        yield return Capture(logDir, "runtime-upgrade.png");
        string picked = _offerIds.Length > 0 ? _offerIds[0] : "";
        int rosterBefore = _roster.Count;
        int rarityBefore = _roster.RarityOf(picked);
        ChooseOffer(picked);
        bool offerApplied = _roster.Has(picked)
            && (_roster.Count > rosterBefore || _roster.RarityOf(picked) > rarityBefore);
        Check("offer_applies_and_returns_to_game",
            offerApplied && _screen == Screen.Game && _pendingOffers == 0
            && _companions.Count == _roster.Count,
            $"pick={picked} roster={_roster.Count} companions={_companions.Count}");

        UpdateCampfireInteraction(0.016f, true, false);
        Check("ignite_starts_first_night",
            _director.Phase == NightPhase.Spawning && _director.Night == 1
            && _campfireLit && _merchant != null && !_merchant.activeSelf);
        float deadline = Time.realtimeSinceStartup + 2f;
        while (Time.realtimeSinceStartup < deadline && _monsters.Count == 0 && _director.SpawnedInWave < 2)
            yield return null;
        Check("spawn_warning_then_monster_appears",
            _director.SpawnedInWave >= 2 && _warnings.Count + _monsters.Count > 0,
            $"spawned={_director.SpawnedInWave} warnings={_warnings.Count} monsters={_monsters.Count}");

        yield return new WaitForSecondsRealtime(3.2f);
        Check("night_combat_progresses",
            _hp < ShanhaiRules.MasterMaxHp || _level.Xp > 0 || _souls > 0,
            $"hp={_hp} xp={_level.Xp} souls={_souls} monsters={_monsters.Count} warnings={_warnings.Count}");
        yield return Capture(logDir, "runtime-night.png");
        Check("night_screenshot", CaptureExists(logDir, "runtime-night.png"));
        Debug.Log($"[SHANHAI-INPUT-DEBUG] after night pos={_player.transform.position} " +
                  $"D={Input.GetKey(KeyCode.D)} A={Input.GetKey(KeyCode.A)} W={Input.GetKey(KeyCode.W)} " +
                  $"S={Input.GetKey(KeyCode.S)} R={Input.GetKey(KeyCode.RightArrow)} L={Input.GetKey(KeyCode.LeftArrow)} " +
                  $"axisH={Input.GetAxisRaw("Horizontal"):0.00} axisV={Input.GetAxisRaw("Vertical"):0.00}");

        int soulsBeforeDawn = _soulItems.Count;
        SpawnMonster(ShanhaiRules.ShamblerKind, 99, _player.transform.position + new Vector3(1.8f, 0f, 0f));
        Check("dawn_fixture_enemy", _monsters.Count > 0);
        string dawnBefore = $"phase={_director.Phase} lit={_campfireLit} " +
                            $"toCamp={Vector2.Distance(_player.transform.position, Vector2.zero):0.00} " +
                            $"pray={_prayTime:0.00} screen={_screen}";
        for (int i = 0; i < 190 && _director.Phase != NightPhase.Day; i++)
            UpdateCampfireInteraction(0.016f, false, true);
        string dawnAfter = $"{dawnBefore} -> phase={_director.Phase} lit={_campfireLit} " +
                           $"toCamp={Vector2.Distance(_player.transform.position, Vector2.zero):0.00} " +
                           $"pray={_prayTime:0.00} screen={_screen}";
        Check("dawn_returns_day_and_clears_hazards",
            _director.Phase == NightPhase.Day && !_campfireLit && _warnings.Count == 0
            && _shots.Count == 0 && _monsters.Count == 0, dawnAfter);
        Check("dawn_dissolves_remaining_into_souls", _soulItems.Count > soulsBeforeDawn,
            $"before={soulsBeforeDawn} after={_soulItems.Count} {dawnAfter}");

        yield return null;
        DamagePlayer(999, true);
        Check("death_stops_run", _screen == Screen.Death && !_running && _hp == 0 && _playerDead);
        yield return new WaitForSecondsRealtime(ShanhaiRules.DeathRestartDelay + 0.25f);
        yield return Capture(logDir, "runtime-death.png");
        Check("death_screenshot", CaptureExists(logDir, "runtime-death.png"));
        yield return ReturnToMenu();
        Check("death_returns_to_clean_menu",
            _screen == Screen.Menu && _worldRoot == null && _roster.Count == 0
            && _hp == ShanhaiRules.MasterMaxHp && _companions.Count == 0);

        yield return BeginRun("zhulong");
        yield return new WaitForSecondsRealtime(0.9f);
        Check("second_run_uses_clean_fate", _screen == Screen.Game && _roster.FateId == "zhulong"
            && _roster.Count == 1 && _pendingOffers == 0 && _level.Xp == 0);
        OnRunWon();
        Check("victory_stops_run", _screen == Screen.RunWon && !_running);
        yield return new WaitForSecondsRealtime(0.25f);
        yield return Capture(logDir, "runtime-victory.png");
        Check("victory_screenshot", CaptureExists(logDir, "runtime-victory.png"));
        deadline = Time.realtimeSinceStartup + ShanhaiRules.VictoryRestartDelay + 3f;
        while (_screen != Screen.Menu && Time.realtimeSinceStartup < deadline) yield return null;
        Check("victory_auto_returns_to_menu", _screen == Screen.Menu && _worldRoot == null);

        int passed = 0;
        foreach (RuntimeCheck check in checks) if (check.pass) passed++;
        var report = new RuntimeReport
        {
            result = passed == checks.Count ? "PASS" : "FAIL",
            passed = passed,
            total = checks.Count,
            width = UnityEngine.Screen.width,
            height = UnityEngine.Screen.height,
            checks = checks,
        };
        File.WriteAllText(Path.Combine(logDir, "migration-runtime.json"),
            JsonUtility.ToJson(report, true), new UTF8Encoding(false));
        Debug.Log($"[SHANHAI-RUNTIME] {report.result} {passed}/{checks.Count} at {UnityEngine.Screen.width}x{UnityEngine.Screen.height}");
        MetaProgress.ResetForSmoke();
        MetaProgress.PersistenceEnabled = true;
        RunSave.ResetForSmoke();
        RunSave.PersistenceEnabled = true;
        Application.Quit(passed == checks.Count ? 0 : 1);
    }

    private IEnumerator Capture(string directory, string fileName)
    {
        string path = Path.Combine(directory, fileName);
        if (File.Exists(path)) File.Delete(path);
        yield return new WaitForEndOfFrame();
        ScreenCapture.CaptureScreenshot(path, 1);
        float deadline = Time.realtimeSinceStartup + 5f;
        while (!File.Exists(path) && Time.realtimeSinceStartup < deadline) yield return null;
        yield return null;
        yield return null;
    }

    private static bool CaptureExists(string directory, string fileName)
    {
        string path = Path.Combine(directory, fileName);
        return File.Exists(path) && new FileInfo(path).Length > 100;
    }
}
#endif
