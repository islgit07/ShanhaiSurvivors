using System;
using UnityEngine;

namespace Shanhai
{
    [Serializable]
    public sealed class RunSaveData
    {
        public int Version = 1;
        public bool Valid;
        public int WorldSeed;
        public string FateId = "";
        public int Hp;
        public int Souls;
        public int Level;
        public int Xp;
        public int Night;
        public int Wave;
        public int SpawnedInWave;
        public int Phase;
        public bool WaveCleared;
        public bool CampfireLit;
        public float PlayerX;
        public float PlayerY;
        public string[] RosterIds = Array.Empty<string>();
        public int[] RosterRarities = Array.Empty<int>();
        public int MerchantDay;
        public bool[] MerchantPurchased = Array.Empty<bool>();
        public bool[] ChestOpened = Array.Empty<bool>();
        public int[] MonsterKinds = Array.Empty<int>();
        public int[] MonsterHps = Array.Empty<int>();
        public int[] MonsterArmors = Array.Empty<int>();
        public float[] MonsterXs = Array.Empty<float>();
        public float[] MonsterYs = Array.Empty<float>();
    }

    /// <summary>局内快照。只保存可恢复的运行状态，地图由同一世界种子重新生成。</summary>
    public static class RunSave
    {
        private const string SaveKey = "Shanhai.RunSave.v1";
        private static RunSaveData _memory;
        public static bool PersistenceEnabled { get; set; } = true;

        public static bool HasSnapshot => !PersistenceEnabled
            ? _memory != null
            : !string.IsNullOrEmpty(PlayerPrefs.GetString(SaveKey, ""));

        public static RunSaveData Load()
        {
            if (!PersistenceEnabled) return _memory;
            string json = PlayerPrefs.GetString(SaveKey, "");
            if (string.IsNullOrWhiteSpace(json)) return null;
            try
            {
                RunSaveData data = JsonUtility.FromJson<RunSaveData>(json);
                return data != null && data.Valid ? data : null;
            }
            catch { return null; }
        }

        public static void Save(RunSaveData data)
        {
            if (data == null) return;
            data.Version = 1;
            data.Valid = true;
            if (!PersistenceEnabled) { _memory = data; return; }
            PlayerPrefs.SetString(SaveKey, JsonUtility.ToJson(data));
            PlayerPrefs.Save();
        }

        public static void Clear()
        {
            if (!PersistenceEnabled) { _memory = null; return; }
            PlayerPrefs.DeleteKey(SaveKey);
            PlayerPrefs.Save();
        }

        public static void ResetForSmoke()
        {
            _memory = null;
            if (!PersistenceEnabled) return;
            PlayerPrefs.DeleteKey(SaveKey);
            PlayerPrefs.Save();
        }
    }
}
