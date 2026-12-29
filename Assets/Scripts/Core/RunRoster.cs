using System;
using System.Collections.Generic;
using System.Linq;

namespace Shanhai
{
    public sealed class RunCompanion
    {
        private static int _nextKey;

        public int Key { get; } = ++_nextKey;
        public string Id { get; }
        public BeastRarity Rarity { get; set; } = BeastRarity.N;
        public bool IsFate { get; }
        public BeastSpecial Special =>
            (int)Rarity >= 1 ? BeastCatalog.Find(Id)?.Special ?? BeastSpecial.None : BeastSpecial.None;
        public string DisplayName => BeastCatalog.NameOf(Id);

        public RunCompanion(string id, bool isFate = false)
        {
            Id = id;
            IsFate = isFate;
        }
    }

    /// <summary>一局内的六格灵兽队。两只同名 N 合成 R，继续连锁合成到 SSR。规则来自 Godot RunRoster。</summary>
    public sealed class RunRoster
    {
        public const int MaxSlots = 6;
        public static readonly string[] CandidateIds =
            { "taotie", "zhulong", "qiongqi", "A", "B", "C", "D", "E", "F" };

        private readonly List<RunCompanion> _members = new();

        public IReadOnlyList<RunCompanion> Members => _members;
        public int Count => _members.Count;
        public string FateId { get; private set; } = "";

        public static string NameOf(string id) => BeastCatalog.NameOf(id);

        public void SetFate(string id)
        {
            Clear();
            FateId = id;
            if (BeastCatalog.Contains(id)) _members.Add(new RunCompanion(id, true));
        }

        public void Clear()
        {
            _members.Clear();
            FateId = "";
        }

        public void Restore(string fateId, string[] ids, int[] rarities)
        {
            Clear();
            FateId = fateId ?? "";
            if (ids == null) return;
            for (int i = 0; i < ids.Length && _members.Count < MaxSlots; i++)
            {
                if (!BeastCatalog.Contains(ids[i])) continue;
                bool isFate = ids[i] == FateId && _members.Count == 0;
                var member = new RunCompanion(ids[i], isFate);
                if (rarities != null && i < rarities.Length)
                    member.Rarity = (BeastRarity)Math.Clamp(rarities[i], 0, (int)BeastRarity.SSR);
                _members.Add(member);
            }
        }

        public bool Has(string id) => _members.Any(m => m.Id == id);

        public int RarityOf(string id)
        {
            int best = -1;
            foreach (RunCompanion member in _members)
                if (member.Id == id && (int)member.Rarity > best) best = (int)member.Rarity;
            return best;
        }

        public RunCompanion FindByKey(int key) => _members.FirstOrDefault(m => m.Key == key);
        public bool CanMerge(string id) => FindMergeTarget(id) != null;

        public bool IsMaxed(string id) =>
            _members.Any(m => m.Id == id && m.Rarity == BeastRarity.SSR) && !CanMerge(id);

        private RunCompanion FindMergeTarget(string id) =>
            _members.FirstOrDefault(m => m.Id == id && m.Rarity == BeastRarity.N);

        public bool TryApply(string id, out string message)
        {
            if (!BeastCatalog.Contains(id))
            {
                message = "未知灵兽（名单外）";
                return false;
            }

            RunCompanion existing = FindMergeTarget(id);
            if (existing == null)
            {
                if (_members.Count >= MaxSlots)
                {
                    message = "队伍已满，选同名灵兽可合成";
                    return false;
                }

                _members.Add(new RunCompanion(id));
                message = $"{NameOf(id)} 加入队伍";
                return true;
            }

            existing.Rarity = BeastRarity.R;
            RunCompanion kept = Collapse(existing);
            message = $"{NameOf(id)} 合成成功，稀有度 {BeastCatalog.RarityName(kept.Rarity)}";
            return true;
        }

        private RunCompanion Collapse(RunCompanion member)
        {
            while (member.Rarity < BeastRarity.SSR)
            {
                RunCompanion twin = _members.FirstOrDefault(
                    m => m != member && m.Id == member.Id && m.Rarity == member.Rarity);
                if (twin == null) return member;
                if (_members.IndexOf(twin) < _members.IndexOf(member)) (twin, member) = (member, twin);
                _members.Remove(twin);
                member.Rarity++;
            }
            return member;
        }

        /// <summary>抽三张不重复的卡，队里有同名 N 时保底给合成，满了只给能合成的，已到顶的不再出。</summary>
        public string[] PickOffer(Random rng)
        {
            List<string> mergeable = CandidateIds.Where(CanMerge).ToList();
            List<string> pool = CandidateIds.Where(id => !IsMaxed(id)).ToList();
            if (pool.Count == 0) pool = CandidateIds.ToList();

            var picked = new List<string>();
            if (mergeable.Count > 0)
            {
                int want = Count >= MaxSlots ? Math.Min(3, mergeable.Count) : 1;
                foreach (string id in mergeable.OrderBy(_ => rng.Next()).Take(want)) picked.Add(id);
            }

            foreach (string id in pool.OrderBy(_ => rng.Next()))
            {
                if (picked.Count >= 3) break;
                if (!picked.Contains(id)) picked.Add(id);
            }
            foreach (string id in CandidateIds.OrderBy(_ => rng.Next()))
            {
                if (picked.Count >= 3) break;
                if (!picked.Contains(id)) picked.Add(id);
            }
            return picked.ToArray();
        }
    }
}
