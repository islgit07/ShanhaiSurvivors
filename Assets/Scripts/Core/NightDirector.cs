using System;

namespace Shanhai
{
    public enum NightPhase
    {
        Day,
        Spawning,
        Clearing,
        Breather,
        RunWon,
    }

    /// <summary>
    /// 二十夜波次状态机。这里不依赖场景节点，只通过回调和场上数量与运行时衔接，
    /// 规则来自 Godot v0.0023 的 NightDirector。
    /// </summary>
    public sealed class NightDirector
    {
        private readonly Func<int, bool> _spawnOne;
        private float _timer;
        private bool _waveCleared;

        public NightPhase Phase { get; private set; } = NightPhase.Day;
        public int Night { get; private set; }
        public int Wave { get; private set; }
        public int SpawnedInWave { get; private set; }
        public bool WaveCleared => _waveCleared;
        public int WaveCount => ShanhaiRules.MonstersForWave(Wave);
        public float WaveSpawnIntervalForCurrent => ShanhaiRules.WaveSpawnInterval(Wave);

        public event Action<int> NightStarted;
        public event Action<int, int> WaveStarted;
        public event Action<int> WaveClearedEvent;
        public event Action DawnCame;
        public event Action RunWonEvent;

        public void Restore(int phase, int night, int wave, int spawnedInWave, bool waveCleared)
        {
            Phase = (NightPhase)Math.Clamp(phase, 0, (int)NightPhase.RunWon);
            Night = Math.Max(0, night);
            Wave = Math.Clamp(wave, 0, ShanhaiRules.NightWaveTotal);
            SpawnedInWave = Math.Max(0, spawnedInWave);
            _waveCleared = waveCleared;
            _timer = Phase == NightPhase.Breather ? ShanhaiRules.WaveBreatherTime : 0f;
        }

        public NightDirector(Func<int, bool> spawnOne)
        {
            _spawnOne = spawnOne ?? throw new ArgumentNullException(nameof(spawnOne));
            ResetToDay();
        }

        public void ResetToDay()
        {
            Phase = NightPhase.Day;
            Night = 0;
            Wave = 0;
            SpawnedInWave = 0;
            _waveCleared = true;
            _timer = 0f;
        }

        /// <summary>白天点火：夜数 +1，从上一夜停下的波次继续。</summary>
        public bool Ignite()
        {
            if (Phase != NightPhase.Day) return false;
            Night++;
            StartNextWave();
            NightStarted?.Invoke(Night);
            return true;
        }

        /// <summary>祈祷完成：回到白天，保留 Wave 与 _waveCleared，让下一次点火接着或重打。</summary>
        public bool Dawn()
        {
            if (Phase == NightPhase.Day) return false;
            Phase = NightPhase.Day;
            _timer = 0f;
            DawnCame?.Invoke();
            return true;
        }

        public void Tick(float dt, int activeCount, int pendingCount)
        {
            switch (Phase)
            {
                case NightPhase.Spawning:
                    _timer -= dt;
                    if (_timer <= 0f)
                    {
                        int slots = ShanhaiRules.MonsterMaxActive - activeCount - pendingCount;
                        int batch = Math.Min(
                            ShanhaiRules.WaveBatch(Wave),
                            Math.Min(slots, WaveCount - SpawnedInWave));
                        for (int i = 0; i < batch; i++)
                        {
                            if (!_spawnOne(SpawnedInWave)) break;
                            SpawnedInWave++;
                        }

                        _timer = ShanhaiRules.WaveSpawnInterval(Wave);
                    }

                    if (SpawnedInWave >= WaveCount && activeCount == 0 && pendingCount == 0)
                        Phase = NightPhase.Clearing;
                    break;

                case NightPhase.Clearing:
                    if (activeCount == 0 && pendingCount == 0)
                    {
                        WaveClearedEvent?.Invoke(Wave);
                        _waveCleared = true;
                        if (Wave >= ShanhaiRules.NightWaveTotal)
                        {
                            Phase = NightPhase.RunWon;
                            RunWonEvent?.Invoke();
                        }
                        else
                        {
                            Phase = NightPhase.Breather;
                            _timer = ShanhaiRules.WaveBreatherTime;
                        }
                    }
                    break;

                case NightPhase.Breather:
                    _timer -= dt;
                    if (_timer <= 0f) StartNextWave();
                    break;
            }
        }

        private void StartNextWave()
        {
            if (_waveCleared) Wave++;
            _waveCleared = false;
            SpawnedInWave = 0;
            Phase = NightPhase.Spawning;
            _timer = 0f;

            int initial = Math.Min(ShanhaiRules.WaveInitialBurst(Wave), WaveCount);
            for (int i = 0; i < initial; i++)
            {
                if (!_spawnOne(SpawnedInWave)) break;
                SpawnedInWave++;
            }

            WaveStarted?.Invoke(Wave, ShanhaiRules.NightWaveTotal);
        }
    }
}
