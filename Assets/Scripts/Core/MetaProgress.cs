using System;
using UnityEngine;

namespace Shanhai
{
    [Serializable]
    public sealed class MetaSpiritState
    {
        public string Id = "";
        public int Level = 1;
        public int Hp = 100;
        public int Attack = 10;
        public int Agility = 5;
        public int NodeBody;
        public int NodeFlow;
        public int NodeMight;

        public int NodeLevel(int node) => node switch
        {
            0 => NodeBody,
            1 => NodeFlow,
            2 => NodeMight,
            _ => 0,
        };

        public void AddNode(int node)
        {
            switch (node)
            {
                case 0: NodeBody++; break;
                case 1: NodeFlow++; break;
                case 2: NodeMight++; break;
            }
        }
    }

    [Serializable]
    public sealed class MetaSaveData
    {
        public int Version = 1;
        public int Souls;
        public MetaSpiritState[] Spirits = Array.Empty<MetaSpiritState>();
    }

    /// <summary>Unity 版的单槽局外进度。PlayerPrefs 只保存 JSON，不依赖第三方插件或场景常驻节点。</summary>
    public static class MetaProgress
    {
        private const string SaveKey = "Shanhai.MetaProgress.v1";
        private static readonly string[] SpiritIds =
            { "taotie", "zhulong", "qiongqi", "A", "B", "C", "D", "E", "F" };
        private static MetaSaveData _data;
        public static bool PersistenceEnabled { get; set; } = true;

        public static MetaSaveData Data
        {
            get
            {
                if (_data == null) Load();
                return _data;
            }
        }

        public static void Load()
        {
            string json = PlayerPrefs.GetString(SaveKey, "");
            try { _data = string.IsNullOrWhiteSpace(json) ? null : JsonUtility.FromJson<MetaSaveData>(json); }
            catch { _data = null; }
            if (_data == null) _data = NewData();
            EnsureStates();
        }

        public static void Save()
        {
            if (!PersistenceEnabled) return;
            EnsureStates();
            _data.Version = 1;
            PlayerPrefs.SetString(SaveKey, JsonUtility.ToJson(_data));
            PlayerPrefs.Save();
        }

        public static void ResetForSmoke()
        {
            _data = NewData();
            EnsureStates();
        }

        public static MetaSpiritState Growth(string spiritId)
        {
            EnsureStates();
            for (int i = 0; i < _data.Spirits.Length; i++)
                if (_data.Spirits[i].Id == spiritId) return _data.Spirits[i];
            return _data.Spirits[0];
        }

        public static int NodeLevel(string spiritId, int node) => Growth(spiritId).NodeLevel(node);

        public static string NodeName(int node) => node switch
        {
            0 => "厚土符",
            1 => "行云符",
            2 => "镇魂符",
            _ => "未知符箓",
        };

        public static string NodeDescription(int node) => node switch
        {
            0 => "每级提升主角最大生命 +1",
            1 => "每级提升主角移动速度 +3%",
            2 => "每级提升灵兽伤害 +1",
            _ => "",
        };

        public static int NodeCost(int node, int level) => 40 + node * 15 + level * 20;

        public static bool NodeUnlocked(string spiritId, int node) => node <= 0 || NodeLevel(spiritId, node - 1) > 0;

        public static bool TryUpgradeNode(string spiritId, int node)
        {
            if (node < 0 || node > 2 || !NodeUnlocked(spiritId, node)) return false;
            MetaSpiritState state = Growth(spiritId);
            int level = state.NodeLevel(node);
            if (level >= 3) return false;
            int cost = NodeCost(node, level);
            if (!TrySpendSouls(cost)) return false;
            state.AddNode(node);
            Save();
            return true;
        }

        public static bool GrantNodeLevel(string spiritId, int node)
        {
            if (node < 0 || node > 2) return false;
            MetaSpiritState state = Growth(spiritId);
            if (state.NodeLevel(node) >= 3) return false;
            state.AddNode(node);
            Save();
            return true;
        }

        public static int GrowthValue(string spiritId, int stat)
        {
            MetaSpiritState state = Growth(spiritId);
            return stat switch
            {
                0 => state.Level,
                1 => state.Hp,
                2 => state.Attack,
                3 => state.Agility,
                _ => 0,
            };
        }

        public static int GrowthStep(int stat) => stat switch
        {
            0 => 1,
            1 => 10,
            2 => 2,
            3 => 2,
            _ => 0,
        };

        public static int GrowthBase(int stat) => stat switch
        {
            0 => 1,
            1 => 100,
            2 => 10,
            3 => 5,
            _ => 0,
        };

        public static string GrowthName(int stat) => stat switch
        {
            0 => "初始等级",
            1 => "初始血量",
            2 => "初始攻击",
            3 => "初始敏捷",
            _ => "",
        };

        public static bool TryUpgradeGrowth(string spiritId, int stat)
        {
            if (stat < 0 || stat > 3) return false;
            MetaSpiritState state = Growth(spiritId);
            int current = GrowthValue(spiritId, stat);
            int steps = (current - GrowthBase(stat)) / GrowthStep(stat);
            if (steps >= 20 || !TrySpendSouls(50)) return false;
            switch (stat)
            {
                case 0: state.Level += GrowthStep(stat); break;
                case 1: state.Hp += GrowthStep(stat); break;
                case 2: state.Attack += GrowthStep(stat); break;
                case 3: state.Agility += GrowthStep(stat); break;
            }
            Save();
            return true;
        }

        public static bool GrantGrowthStep(string spiritId, int stat)
        {
            if (stat < 0 || stat > 3) return false;
            MetaSpiritState state = Growth(spiritId);
            int current = GrowthValue(spiritId, stat);
            if ((current - GrowthBase(stat)) / GrowthStep(stat) >= 20) return false;
            switch (stat)
            {
                case 0: state.Level += GrowthStep(stat); break;
                case 1: state.Hp += GrowthStep(stat); break;
                case 2: state.Attack += GrowthStep(stat); break;
                case 3: state.Agility += GrowthStep(stat); break;
            }
            Save();
            return true;
        }

        public static void AddSouls(int amount)
        {
            if (amount <= 0) return;
            Data.Souls += amount;
            Save();
        }

        public static bool TrySpendSouls(int amount)
        {
            if (amount <= 0 || Data.Souls < amount) return false;
            Data.Souls -= amount;
            return true;
        }

        private static MetaSaveData NewData()
        {
            var states = new MetaSpiritState[SpiritIds.Length];
            for (int i = 0; i < states.Length; i++) states[i] = new MetaSpiritState { Id = SpiritIds[i] };
            return new MetaSaveData { Version = 1, Souls = 0, Spirits = states };
        }

        private static void EnsureStates()
        {
            if (_data.Spirits == null || _data.Spirits.Length == 0) _data.Spirits = NewData().Spirits;
            for (int i = 0; i < SpiritIds.Length; i++)
            {
                if (i >= _data.Spirits.Length || _data.Spirits[i] == null)
                {
                    Array.Resize(ref _data.Spirits, SpiritIds.Length);
                    _data.Spirits[i] = new MetaSpiritState { Id = SpiritIds[i] };
                }
                if (string.IsNullOrEmpty(_data.Spirits[i].Id)) _data.Spirits[i].Id = SpiritIds[i];
            }
        }
    }
}
