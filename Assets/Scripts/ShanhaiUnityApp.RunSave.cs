using System.Collections;
using System.Collections.Generic;
using Shanhai;
using UnityEngine;

public sealed partial class ShanhaiUnityApp
{
    private void SaveRunSnapshot()
    {
        if (!_running || _player == null || _director == null) return;
        var save = new RunSaveData
        {
            WorldSeed = _worldSeed,
            FateId = _roster.FateId,
            Hp = _hp,
            Souls = _souls,
            Level = _level.Level,
            Xp = _level.Xp,
            Night = _director.Night,
            Wave = _director.Wave,
            SpawnedInWave = _director.SpawnedInWave,
            Phase = (int)_director.Phase,
            WaveCleared = _director.WaveCleared,
            CampfireLit = _campfireLit,
            PlayerX = _player.transform.position.x,
            PlayerY = _player.transform.position.y,
            MerchantDay = _merchantDay,
            MerchantPurchased = (bool[])_merchantPurchased.Clone(),
        };

        var rosterIds = new List<string>();
        var rosterRarities = new List<int>();
        for (int i = 0; i < _roster.Members.Count; i++)
        {
            rosterIds.Add(_roster.Members[i].Id);
            rosterRarities.Add((int)_roster.Members[i].Rarity);
        }
        save.RosterIds = rosterIds.ToArray();
        save.RosterRarities = rosterRarities.ToArray();

        var chestOpened = new bool[_chests.Count];
        for (int i = 0; i < _chests.Count; i++) chestOpened[i] = _chests[i].Opened;
        save.ChestOpened = chestOpened;

        var kinds = new List<int>();
        var hps = new List<int>();
        var armors = new List<int>();
        var xs = new List<float>();
        var ys = new List<float>();
        for (int i = 0; i < _monsters.Count; i++)
        {
            MonsterRuntime monster = _monsters[i];
            if (monster.Dead) continue;
            kinds.Add(monster.Kind);
            hps.Add(monster.Hp);
            armors.Add(monster.Armor);
            xs.Add(monster.Pos.x);
            ys.Add(monster.Pos.y);
        }
        save.MonsterKinds = kinds.ToArray();
        save.MonsterHps = hps.ToArray();
        save.MonsterArmors = armors.ToArray();
        save.MonsterXs = xs.ToArray();
        save.MonsterYs = ys.ToArray();
        RunSave.Save(save);
    }

    private IEnumerator ResumeRun()
    {
        if (_startingRun) yield break;
        RunSaveData save = RunSave.Load();
        if (save == null || string.IsNullOrEmpty(save.FateId))
        {
            RunSave.Clear();
            yield break;
        }

        _startingRun = true;
        Fade(1f, .35f);
        yield return new WaitForSecondsRealtime(.36f);
        _worldSeed = save.WorldSeed;
        _roster.Restore(save.FateId, save.RosterIds, save.RosterRarities);
        ResetRunState();
        _hp = Mathf.Clamp(save.Hp, 1, CurrentMaxHp());
        _souls = Mathf.Max(0, save.Souls);
        _level.Restore(save.Level, save.Xp);
        _merchantDay = save.MerchantDay;
        _merchantPurchased = save.MerchantPurchased ?? new bool[MerchantGoods.Length];
        BuildWorld();
        SyncCompanions();
        RestoreWorldSnapshot(save);
        _director.Restore(save.Phase, save.Night, save.Wave, save.SpawnedInWave, save.WaveCleared);
        SetCampfireLit(save.CampfireLit);
        _screen = Screen.Game;
        _running = true;
        _startingRun = false;
        _runSaveTimer = 2f;
        Fade(0f, .7f);
    }

    private void RestoreWorldSnapshot(RunSaveData save)
    {
        if (_player != null)
        {
            Vector2 playerPos = new Vector2(save.PlayerX, save.PlayerY);
            ResolveObstacles(ref playerPos, ShanhaiRules.MasterBodyRadius);
            _player.transform.position = new Vector3(playerPos.x, playerPos.y, 0f);
        }
        if (save.ChestOpened != null)
        {
            for (int i = 0; i < _chests.Count && i < save.ChestOpened.Length; i++)
            {
                _chests[i].Opened = save.ChestOpened[i];
                if (_chests[i].Opened && _chests[i].Object != null) _chests[i].Object.SetActive(false);
            }
        }

        int count = Mathf.Min(save.MonsterKinds?.Length ?? 0, ShanhaiRules.MonsterMaxActive);
        for (int i = 0; i < count; i++)
        {
            Vector2 pos = new Vector2(
                save.MonsterXs != null && i < save.MonsterXs.Length ? save.MonsterXs[i] : 0f,
                save.MonsterYs != null && i < save.MonsterYs.Length ? save.MonsterYs[i] : 0f);
            int hp = save.MonsterHps != null && i < save.MonsterHps.Length ? save.MonsterHps[i] : ShanhaiRules.MonsterHp;
            SpawnMonster(save.MonsterKinds[i], Mathf.Max(1, hp), pos);
            MonsterRuntime monster = _monsters[_monsters.Count - 1];
            if (save.MonsterArmors != null && i < save.MonsterArmors.Length) monster.Armor = save.MonsterArmors[i];
        }
    }
}
