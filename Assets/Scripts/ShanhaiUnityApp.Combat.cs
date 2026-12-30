using System.Collections;
using System.Collections.Generic;
using Shanhai;
using UnityEngine;

public sealed partial class ShanhaiUnityApp
{
    private void UpdateRun(float dt)
    {
        if (_player == null) return;
        if (_noticeTime > 0f) _noticeTime = Mathf.Max(0f, _noticeTime - dt);
        if (_hurtFlash > 0f) _hurtFlash = Mathf.Max(0f, _hurtFlash - dt);
        TickStatuses(dt);
        if (_playerDead) return;

        UpdateZones(dt);
        MovePlayer(dt);
        UpdateMerchantMotion(dt);
        UpdateChests(dt);
        UpdateCampfireInteraction(dt);
        if (_screen != Screen.Game) return;
        UpdateCampfireVisual(dt);
        UpdateWarnings(dt);
        UpdateShots(dt);
        UpdateHazards(dt);
        UpdateMonsters(dt);
        if (_screen != Screen.Game) return;
        UpdateCompanions(dt);
        CleanupDeadMonsters();
        UpdateSoulPickups(dt);
        if (_screen != Screen.Game) return;

        _director.Tick(dt, ActiveMonsterCount(), _warnings.Count);
        if (_screen != Screen.Game) return;
        CleanupDeadMonsters();
        if (_pendingOffers > 0) OpenUpgrade();
    }

    private void TickStatuses(float dt)
    {
        if (_invulnTimer > 0f) _invulnTimer = Mathf.Max(0f, _invulnTimer - dt);
        if (_chillRecovery > 0f) _chillRecovery = Mathf.Max(0f, _chillRecovery - dt);
        if (_chillTimer > 0f) _chillTimer = Mathf.Max(0f, _chillTimer - dt);

        if (_poisonTimer > 0f)
        {
            _poisonTick -= dt;
            if (_poisonTick <= 0f)
            {
                _poisonTick += 1.5f;
                DamagePlayer(1, true);
            }
            _poisonTimer = Mathf.Max(0f, _poisonTimer - dt);
            if (_poisonTimer <= 0f) _poisonTick = 0f;
        }
    }

    private void UpdateCampfireInteraction(float dt)
    {
        UpdateCampfireInteraction(dt, Input.GetKeyDown(KeyCode.E), Input.GetKey(KeyCode.E));
    }

    private void UpdateCampfireInteraction(float dt, bool interactPressed, bool interactHeld)
    {
        if (_player == null || _playerDead) return;
        Vector2 playerPos = _player.transform.position;
        float toCamp = Vector2.Distance(playerPos, Vector2.zero);
        float toMerchant = _merchant != null && _merchant.activeInHierarchy
            ? Vector2.Distance(playerPos, _merchant.transform.position)
            : float.MaxValue;

        if (!_campfireLit && toMerchant <= 1.8f && toMerchant < toCamp && interactPressed)
        {
            OpenDialogue();
            return;
        }

        if (toCamp > ShanhaiRules.CampfireRange)
        {
            _prayTime = 0f;
            return;
        }

        if (!_campfireLit)
        {
            if (interactPressed) _director.Ignite();
            return;
        }

        if (interactHeld)
        {
            _prayTime += dt;
            if (_prayTime >= ShanhaiRules.CampfireHoldTime)
            {
                _prayTime = 0f;
                _director.Dawn();
            }
        }
        else
        {
            _prayTime = Mathf.Max(0f, _prayTime - dt * 2f);
        }
    }

    private void DamagePlayer(int amount, bool bypassInvulnerability = false)
    {
        if (_playerDead || _player == null || amount <= 0) return;
        if (!bypassInvulnerability && _invulnTimer > 0f) return;
        _hp -= amount;
        _prayTime = 0f;
        _hurtFlash = 0.3f;
        PlaySfx("hurt");
        SpawnFeedback(_player.transform.position, new Color(.95f, .22f, .18f, .9f), .34f, .28f);
        if (!bypassInvulnerability) _invulnTimer = ShanhaiRules.MasterInvulnTime;
        if (_hp > 0) return;

        _hp = 0;
        _playerDead = true;
        _running = false;
        RunSave.Clear();
        _screen = Screen.Death;
        _deathRevealAt = Time.unscaledTime + ShanhaiRules.DeathRestartDelay;
        ClearShots();
        ClearWarnings();
    }

    private void HealPlayer(int amount)
    {
        if (_playerDead || amount <= 0) return;
        _hp = Mathf.Min(CurrentMaxHp(), _hp + amount);
    }

    private void ApplyChill()
    {
        if (_playerDead || _chillRecovery > 0f) return;
        _chillTimer = Mathf.Max(_chillTimer, ShanhaiRules.ChillDuration);
        _chillRecovery = ShanhaiRules.ChillRecovery;
    }

    private void ApplyPoison()
    {
        if (_playerDead) return;
        _poisonTimer = Mathf.Max(_poisonTimer, 3f);
        if (_poisonTick <= 0f) _poisonTick = 1.5f;
    }

    private void UpdateZones(float dt)
    {
        if (_player == null) return;
        Vector2 playerPos = _player.transform.position;
        for (int i = 0; i < _zones.Count; i++)
        {
            ZoneRuntime zone = _zones[i];
            if (!ZoneContains(zone, playerPos))
            {
                zone.Tick = Mathf.Max(0f, zone.Tick - dt);
                continue;
            }
            zone.Tick -= dt;
            if (zone.Tick > 0f) continue;
            if (zone.Kind == ZoneKind.Spring)
            {
                HealPlayer(1);
                zone.Tick = ShanhaiRules.SpringHealInterval;
            }
            else if (zone.Kind == ZoneKind.Thorns)
            {
                DamagePlayer(ShanhaiRules.ThornsDamage);
                zone.Tick = ShanhaiRules.ThornsInterval;
                if (_screen != Screen.Game) return;
            }
            else
            {
                zone.Tick = .25f;
            }
        }
    }

    private void UpdateChests(float dt)
    {
        if (_player == null) return;
        Vector2 playerPos = _player.transform.position;
        for (int i = 0; i < _chests.Count; i++)
        {
            ChestRuntime chest = _chests[i];
            if (chest.Opened) continue;
            chest.Pulse += dt;
            if (chest.Renderer != null)
            {
                float pulse = 1f + Mathf.Sin(chest.Pulse * 3.4f) * .07f;
                chest.Renderer.transform.localScale = Vector3.one * (.42f * pulse);
            }
            if ((chest.Pos - playerPos).sqrMagnitude <= ShanhaiRules.ChestInteractRadius * ShanhaiRules.ChestInteractRadius)
                OpenChest(chest);
        }
    }

    private void OpenChest(ChestRuntime chest)
    {
        if (chest.Opened) return;
        chest.Opened = true;
        if (chest.Object != null) chest.Object.SetActive(false);
        bool heal = UnityEngine.Random.value < ShanhaiRules.ChestHealChance && _hp < CurrentMaxHp();
        if (heal)
        {
            HealPlayer(ShanhaiRules.ChestHealAmount);
            ShowNotice($"宝箱开启 · 生命 +{ShanhaiRules.ChestHealAmount}");
        }
        else
        {
            _souls += ShanhaiRules.ChestSouls;
            ShowNotice($"宝箱开启 · 魂魄 +{ShanhaiRules.ChestSouls}");
        }
    }

    private bool SpawnWarning(int index)
    {
        if (_player == null) return false;
        int kind = ShanhaiRules.KindForWave(_director.Wave, index);

        Vector2 playerPos = _player.transform.position;
        Vector2 pos = playerPos;
        bool found = false;
        for (int attempt = 0; attempt < 16; attempt++)
        {
            float angle = UnityEngine.Random.value * Mathf.PI * 2f;
            float dist = UnityEngine.Random.Range(ShanhaiRules.MonsterSpawnMinDist, ShanhaiRules.MonsterSpawnMaxDist);
            Vector2 candidate = playerPos + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * dist;
            if (!IsSpawnSpotFree(candidate, .45f)) continue;
            pos = candidate;
            found = true;
            break;
        }
        if (!found) return false;

        GameObject marker = CreateMarker("SpawnWarning", pos, new Color(.12f, .12f, .115f, .88f), .32f, 7);
        marker.transform.rotation = Quaternion.Euler(0f, 0f, 45f);
        _warnings.Add(new WarningRuntime
        {
            Kind = kind,
            Hp = ShanhaiRules.MonsterHpForWave(_director.Wave),
            Time = ShanhaiRules.MonsterSpawnWarnTime,
            Pos = pos,
            Object = marker,
        });
        return true;
    }

    private void UpdateWarnings(float dt)
    {
        for (int i = _warnings.Count - 1; i >= 0; i--)
        {
            WarningRuntime warning = _warnings[i];
            warning.Time -= dt;
            if (warning.Object != null)
            {
                SpriteRenderer renderer = warning.Object.GetComponent<SpriteRenderer>();
                Color color = Color.white;
                color.a = .55f + .45f * Mathf.Abs(Mathf.Sin(warning.Time * ShanhaiRules.WarnBlinkRate));
                renderer.color = color;
            }
            if (warning.Time > 0f) continue;
            if (warning.Object != null) Destroy(warning.Object);
            _warnings.RemoveAt(i);
            SpawnMonster(warning.Kind, warning.Hp, warning.Pos);
        }
    }

    private void SpawnMonster(int kind, int hp, Vector2 pos)
    {
        if (_monsters.Count >= ShanhaiRules.MonsterMaxActive || _worldRoot == null) return;
        float scale = kind switch
        {
            ShanhaiRules.ArmorKind => .43f,
            ShanhaiRules.RangedKind => .35f,
            ShanhaiRules.SlowKind => .39f,
            ShanhaiRules.ZhengKind => .43f,
            ShanhaiRules.QinyuanKind => .32f,
            ShanhaiRules.BifangKind => .42f,
            ShanhaiRules.MengjiKind => .38f,
            ShanhaiRules.ZiyuKind => .45f,
            ShanhaiRules.ZhujianKind => .46f,
            _ => .36f,
        };
        string art = kind switch
        {
            ShanhaiRules.ArmorKind => "Art/enemy_brute",
            ShanhaiRules.RangedKind => "Art/enemy_spitter",
            ShanhaiRules.SlowKind => "Art/enemy_floater",
            ShanhaiRules.ZhengKind => "Art/enemy_elite",
            ShanhaiRules.QinyuanKind => "Art/enemy_runner",
            ShanhaiRules.BifangKind => "Art/boss",
            ShanhaiRules.MengjiKind => "Art/enemy_runner",
            ShanhaiRules.ZiyuKind => "Art/enemy_elite",
            ShanhaiRules.ZhujianKind => "Art/boss",
            _ => "Art/enemy_shambler",
        };
        SpriteRenderer formal = FormalSprite(_monsterRoot, art, pos, scale, 4);
        GameObject obj = formal != null
            ? formal.gameObject
            : CreateMarker("Monster", pos, MonsterColor(kind), scale, 4);
        var monster = new MonsterRuntime
        {
            Kind = kind,
            Pos = pos,
            Hp = hp,
            Armor = kind == ShanhaiRules.ArmorKind ? ShanhaiRules.MonsterArmor : 0,
            RangedCooldown = ShanhaiRules.RangedCooldown * .5f,
            SpecialTimer = kind == ShanhaiRules.MengjiKind ? .1f : 0f,
            SpecialPhase = kind == ShanhaiRules.MengjiKind ? 1 : 0,
            Object = obj,
            Renderer = obj.GetComponent<SpriteRenderer>(),
            FormalArt = formal != null,
        };
        _monsters.Add(monster);
    }

    private static Color MonsterColor(int kind)
    {
        return kind switch
        {
            ShanhaiRules.ArmorKind => new Color(.91f, .78f, .58f, 1f),
            ShanhaiRules.RangedKind => new Color(1f, .60f, .76f, 1f),
            ShanhaiRules.SlowKind => new Color(.55f, .85f, 1f, 1f),
            ShanhaiRules.ZhengKind => new Color(.95f, .46f, .36f, 1f),
            ShanhaiRules.QinyuanKind => new Color(.72f, .42f, .92f, 1f),
            ShanhaiRules.BifangKind => new Color(1f, .52f, .28f, 1f),
            ShanhaiRules.MengjiKind => new Color(.78f, .78f, .84f, 1f),
            ShanhaiRules.ZiyuKind => new Color(.98f, .84f, .40f, 1f),
            ShanhaiRules.ZhujianKind => new Color(.82f, .50f, .78f, 1f),
            _ => new Color(.18f, .18f, .17f, 1f),
        };
    }

    private int ActiveMonsterCount()
    {
        int count = 0;
        for (int i = 0; i < _monsters.Count; i++)
            if (!_monsters[i].Dead && _monsters[i].CharmTimer <= 0f) count++;
        return count;
    }

    private void UpdateMonsters(float dt)
    {
        Vector2 playerPos = _player.transform.position;
        for (int i = 0; i < _monsters.Count; i++)
        {
            MonsterRuntime monster = _monsters[i];
            if (monster.Dead) continue;
            if (monster.BlindTimer > 0f) monster.BlindTimer = Mathf.Max(0f, monster.BlindTimer - dt);
            if (monster.SpeedBuffTimer > 0f)
            {
                monster.SpeedBuffTimer = Mathf.Max(0f, monster.SpeedBuffTimer - dt);
                if (monster.SpeedBuffTimer <= 0f) monster.SpeedBuffMul = 1f;
            }
            UpdateMonsterColor(monster);

            if (monster.CharmTimer > 0f)
            {
                monster.CharmTimer -= dt;
                UpdateCharmedMonster(monster, dt);
                continue;
            }

            Vector2 toPlayer = playerPos - monster.Pos;
            float dist = toPlayer.magnitude;
            bool specialMovement = TrySpecialMonster(monster, dt, toPlayer, dist);
            if (specialMovement)
            {
                SetMonsterPos(monster, monster.Pos);
            }
            else if (monster.Kind == ShanhaiRules.RangedKind)
            {
                monster.RangedCooldown = Mathf.Max(0f, monster.RangedCooldown - dt);
                if (dist <= ShanhaiRules.RangedReach)
                {
                    if (monster.RangedCooldown <= 0f && monster.BlindTimer <= 0f)
                    {
                        SpawnShot(monster.Pos, playerPos);
                        monster.RangedCooldown = ShanhaiRules.RangedCooldown;
                    }
                    SetMonsterPos(monster, monster.Pos);
                }
                else if (monster.BlindTimer <= 0f)
                {
                    MoveMonsterToward(monster, toPlayer.normalized, dist, dt);
                }
            }
            else if (monster.BlindTimer <= 0f)
            {
                MoveMonsterToward(monster, dist > .0001f ? toPlayer / dist : Vector2.zero, dist, dt);
            }

            if (monster.Dead) continue;
            if (monster.Kind == ShanhaiRules.RangedKind || monster.Kind == ShanhaiRules.ZiyuKind ||
                monster.BlindTimer > 0f) continue;
            if ((monster.Pos - playerPos).sqrMagnitude > .72f * .72f) continue;
            if (monster.Kind == ShanhaiRules.SlowKind) ApplyChill();
            if (monster.Kind == ShanhaiRules.QinyuanKind) ApplyPoison();
            DamagePlayer(ShanhaiRules.MonsterContactDamage);
            if (_screen != Screen.Game) return;
        }
    }

    private bool TrySpecialMonster(MonsterRuntime monster, float dt, Vector2 toPlayer, float dist)
    {
        if (monster.BlindTimer > 0f) return false;
        switch (monster.Kind)
        {
            case ShanhaiRules.ZhengKind:
                if (monster.SpecialPhase == 0 && monster.SpecialTimer <= 0f && dist <= ShanhaiRules.DashTriggerRange)
                {
                    monster.SpecialPhase = 1;
                    monster.SpecialTimer = ShanhaiRules.DashChargeTime;
                    return true;
                }
                if (monster.SpecialPhase == 1)
                {
                    monster.SpecialTimer -= dt;
                    if (monster.SpecialTimer <= 0f)
                    {
                        monster.SpecialPhase = 2;
                        monster.SpecialTimer = ShanhaiRules.DashDuration;
                        monster.LockedDirection = toPlayer.sqrMagnitude > .001f ? toPlayer.normalized : Vector2.right;
                    }
                    return true;
                }
                if (monster.SpecialPhase == 2)
                {
                    monster.SpecialTimer -= dt;
                    monster.Pos += monster.LockedDirection * (ShanhaiRules.DashSpeed * monster.SpeedBuffMul * dt);
                    ResolveObstacles(ref monster.Pos, .3f);
                    if (monster.SpecialTimer <= 0f)
                    {
                        monster.SpecialPhase = 0;
                        monster.SpecialTimer = ShanhaiRules.DashCooldown;
                    }
                    return true;
                }
                break;
            case ShanhaiRules.MengjiKind:
                if (monster.SpecialPhase == 1)
                {
                    if (dist <= ShanhaiRules.LurkTriggerRange)
                    {
                        monster.SpecialPhase = 2;
                        monster.SpecialTimer = ShanhaiRules.DashDuration;
                        monster.LockedDirection = toPlayer.sqrMagnitude > .001f ? toPlayer.normalized : Vector2.right;
                    }
                    return true;
                }
                if (monster.SpecialPhase == 2)
                {
                    monster.SpecialTimer -= dt;
                    monster.Pos += monster.LockedDirection * (ShanhaiRules.DashSpeed * monster.SpeedBuffMul * dt);
                    ResolveObstacles(ref monster.Pos, .3f);
                    if (monster.SpecialTimer <= 0f) monster.SpecialPhase = 0;
                    return true;
                }
                break;
            case ShanhaiRules.ZiyuKind:
                monster.SpecialTimer -= dt;
                if (monster.SpecialTimer <= 0f)
                {
                    monster.SpecialTimer = ShanhaiRules.HornInterval;
                    for (int i = 0; i < _monsters.Count; i++)
                    {
                        MonsterRuntime other = _monsters[i];
                        if (other == monster || other.Dead) continue;
                        if ((other.Pos - monster.Pos).sqrMagnitude > ShanhaiRules.HornRadius * ShanhaiRules.HornRadius) continue;
                        other.SpeedBuffMul = ShanhaiRules.HornSpeedMul;
                        other.SpeedBuffTimer = ShanhaiRules.HornBuffDuration;
                    }
                }
                break;
            case ShanhaiRules.ZhujianKind:
                monster.SpecialTimer -= dt;
                if (monster.SpecialTimer <= 0f && dist <= ShanhaiRules.RoarRadius)
                {
                    monster.SpecialTimer = ShanhaiRules.RoarInterval;
                    Vector2 push = toPlayer.sqrMagnitude > .001f ? toPlayer.normalized : Vector2.right;
                    Vector2 playerPos = _player.transform.position;
                    playerPos += push * ShanhaiRules.RoarKnockback;
                    ResolveObstacles(ref playerPos, ShanhaiRules.MasterBodyRadius);
                    playerPos.x = Mathf.Clamp(playerPos.x, -WorldHalf + ShanhaiRules.MasterBodyRadius, WorldHalf - ShanhaiRules.MasterBodyRadius);
                    playerPos.y = Mathf.Clamp(playerPos.y, -WorldHalf + ShanhaiRules.MasterBodyRadius, WorldHalf - ShanhaiRules.MasterBodyRadius);
                    _player.transform.position = new Vector3(playerPos.x, playerPos.y, 0f);
                }
                break;
        }
        return false;
    }

    private void MoveMonsterToward(MonsterRuntime monster, Vector2 direction, float dist, float dt)
    {
        if (dist > .0001f && direction.sqrMagnitude > .0001f)
        {
            float zoneSpeed = ZoneSpeedMultiplier(monster.Pos, direction);
            monster.Pos += direction.normalized * (ShanhaiRules.MonsterMoveSpeed * monster.SpeedBuffMul * zoneSpeed * dt);
        }
        ResolveObstacles(ref monster.Pos, .30f);
        monster.Pos.x = Mathf.Clamp(monster.Pos.x, -WorldHalf + .3f, WorldHalf - .3f);
        monster.Pos.y = Mathf.Clamp(monster.Pos.y, -WorldHalf + .3f, WorldHalf - .3f);
        SetMonsterPos(monster, monster.Pos);
    }

    private void SetMonsterPos(MonsterRuntime monster, Vector2 pos)
    {
        monster.Pos = pos;
        if (monster.Object != null)
            monster.Object.transform.position = new Vector3(pos.x, pos.y, 0f);
    }

    private void UpdateMonsterColor(MonsterRuntime monster)
    {
        if (monster.Renderer == null) return;
        Color color = monster.FormalArt ? Color.white : MonsterColor(monster.Kind);
        if (monster.SpecialPhase == 1 && monster.Kind == ShanhaiRules.ZhengKind)
            color = new Color(1f, .62f, .32f, 1f);
        else if (monster.SpecialPhase == 1 && monster.Kind == ShanhaiRules.MengjiKind)
            color = new Color(.55f, .60f, .68f, .45f);
        else if (monster.SpeedBuffTimer > 0f)
            color = Color.Lerp(color, new Color(1f, .85f, .40f, 1f), .55f);
        if (monster.CharmTimer > 0f) color = new Color(.78f, .86f, .68f, .95f);
        else if (monster.BlindTimer > 0f) color = new Color(.60f, .60f, .60f, .50f);
        monster.Renderer.color = color;
    }

    private void UpdateCharmedMonster(MonsterRuntime monster, float dt)
    {
        Vector2 playerPos = _player.transform.position;
        MonsterRuntime target = NearestEnemyTo(monster.Pos, 7f);
        monster.AllyStrikeTimer = Mathf.Max(0f, monster.AllyStrikeTimer - dt);
        Vector2 desired;
        if (target != null)
        {
            Vector2 delta = target.Pos - monster.Pos;
            float dist = delta.magnitude;
            desired = dist > .75f ? delta / dist : Vector2.zero;
            if (dist <= .80f && monster.AllyStrikeTimer <= 0f)
            {
                monster.AllyStrikeTimer = ShanhaiRules.AllyStrikeInterval;
                DamageMonster(target, 1, 0);
            }
        }
        else
        {
            Vector2 delta = playerPos - monster.Pos;
            desired = delta.magnitude > 2.4f ? delta.normalized : Vector2.zero;
        }

        if (desired.sqrMagnitude > .0001f) monster.Pos += desired * (ShanhaiRules.MonsterMoveSpeed * dt);
        ResolveObstacles(ref monster.Pos, .30f);
        SetMonsterPos(monster, monster.Pos);
    }

    private MonsterRuntime NearestEnemyTo(Vector2 origin, float maxDistance)
    {
        MonsterRuntime best = null;
        float bestSq = maxDistance * maxDistance;
        for (int i = 0; i < _monsters.Count; i++)
        {
            MonsterRuntime candidate = _monsters[i];
            if (candidate.Dead || candidate.CharmTimer > 0f) continue;
            float sq = (candidate.Pos - origin).sqrMagnitude;
            if (sq >= bestSq) continue;
            bestSq = sq;
            best = candidate;
        }
        return best;
    }

    private void SpawnShot(Vector2 origin, Vector2 target)
    {
        GameObject marker = CreateMarker("RangedTarget", target,
            new Color(.62f, .18f, .28f, .55f), ShanhaiRules.RangedRadius * 2f, 3);
        _shots.Add(new ShotRuntime { Target = target, Time = 0f, Object = marker });
    }

    private void UpdateShots(float dt)
    {
        Vector2 playerPos = _player.transform.position;
        for (int i = _shots.Count - 1; i >= 0; i--)
        {
            ShotRuntime shot = _shots[i];
            shot.Time += dt;
            if (shot.Object != null)
            {
                SpriteRenderer renderer = shot.Object.GetComponent<SpriteRenderer>();
                Color color = Color.white;
                color.a = .55f + .45f * Mathf.Abs(Mathf.Sin(shot.Time * 12f));
                renderer.color = color;
            }
            if (shot.Time < ShanhaiRules.RangedWindup) continue;
            if ((playerPos - shot.Target).sqrMagnitude <= ShanhaiRules.RangedRadius * ShanhaiRules.RangedRadius)
                DamagePlayer(ShanhaiRules.RangedDamage);
            if (_screen != Screen.Game) return;
            if (shot.Object != null) Destroy(shot.Object);
            _shots.RemoveAt(i);
        }
    }

    private void ClearShots()
    {
        for (int i = 0; i < _shots.Count; i++)
            if (_shots[i].Object != null) Destroy(_shots[i].Object);
        _shots.Clear();
    }

    private void SpawnFireZone(Vector2 pos)
    {
        GameObject marker = CreateMarker("BifangFireZone", pos, new Color(.76f, .20f, .12f, .48f), ShanhaiRules.FireZoneRadius * 2f, 2);
        _hazards.Add(new HazardRuntime
        {
            Pos = pos,
            Radius = ShanhaiRules.FireZoneRadius,
            Time = ShanhaiRules.FireZoneDuration,
            Tick = 0f,
            Object = marker,
        });
    }

    private void UpdateHazards(float dt)
    {
        Vector2 playerPos = _player.transform.position;
        for (int i = _hazards.Count - 1; i >= 0; i--)
        {
            HazardRuntime hazard = _hazards[i];
            hazard.Time -= dt;
            hazard.Tick -= dt;
            if (hazard.Object != null)
            {
                SpriteRenderer renderer = hazard.Object.GetComponent<SpriteRenderer>();
                Color color = new Color(.76f, .20f, .12f, .30f + .20f * Mathf.Abs(Mathf.Sin(Time.time * 8f)));
                renderer.color = color;
            }
            if (hazard.Tick <= 0f && (playerPos - hazard.Pos).sqrMagnitude <= hazard.Radius * hazard.Radius)
            {
                hazard.Tick = ShanhaiRules.FireZoneTickInterval;
                DamagePlayer(ShanhaiRules.FireZoneDamage);
                if (_screen != Screen.Game) return;
            }
            if (hazard.Time > 0f) continue;
            if (hazard.Object != null) Destroy(hazard.Object);
            _hazards.RemoveAt(i);
        }
    }

    private void ClearWarnings()
    {
        for (int i = 0; i < _warnings.Count; i++)
            if (_warnings[i].Object != null) Destroy(_warnings[i].Object);
        _warnings.Clear();
    }

    private void ClearHazards()
    {
        for (int i = 0; i < _hazards.Count; i++)
            if (_hazards[i].Object != null) Destroy(_hazards[i].Object);
        _hazards.Clear();
    }

    private bool DamageMonster(MonsterRuntime monster, int amount, int sourceCompanionKey)
    {
        if (monster == null || monster.Dead || amount <= 0) return false;
        SpawnFeedback(monster.Pos, new Color(.12f, .12f, .10f, .75f), .20f, .16f);
        PlaySfx("hit", .18f);
        if (monster.Armor > 0)
        {
            monster.Armor--;
            return false;
        }

        monster.Hp -= amount;
        if (monster.Hp > 0) return false;
        monster.Hp = 0;
        KillMonster(monster, sourceCompanionKey);
        return true;
    }

    private void KillMonster(MonsterRuntime monster, int sourceCompanionKey)
    {
        if (monster.Dead) return;
        SpawnFeedback(monster.Pos, new Color(.82f, .72f, .48f, .85f), .34f, .3f);
        monster.Dead = true;
        if (monster.Object != null) monster.Object.SetActive(false);
        if (monster.Kind == ShanhaiRules.BifangKind) SpawnFireZone(monster.Pos);
        SpawnSoul(monster.Pos);
        _level.AddXp(ShanhaiRules.LevelXpPerKill, out int levelsGained);
        _pendingOffers += levelsGained;
        if (sourceCompanionKey != 0)
        {
            RunCompanion source = _roster.FindByKey(sourceCompanionKey);
            if (source != null && source.Special == BeastSpecial.Devour)
                HealPlayer(ShanhaiRules.DevourHeal[(int)source.Rarity]);
        }
    }

    private void CleanupDeadMonsters()
    {
        for (int i = _monsters.Count - 1; i >= 0; i--)
        {
            if (!_monsters[i].Dead) continue;
            if (_monsters[i].Object != null) Destroy(_monsters[i].Object);
            _monsters.RemoveAt(i);
        }
    }

    private void SpawnSoul(Vector2 pos)
    {
        if (_soulItems.Count >= ShanhaiRules.SoulPickupPoolSize)
        {
            _soulItems[0].Value += ShanhaiRules.SoulPickupValue;
            return;
        }
        GameObject obj = CreateMarker("Soul", pos, new Color(.22f, .22f, .20f, .68f), .24f, 3);
        _soulItems.Add(new SoulRuntime { Pos = pos, Value = ShanhaiRules.SoulPickupValue, Object = obj });
    }

    private void UpdateSoulPickups(float dt)
    {
        Vector2 playerPos = _player.transform.position;
        for (int i = _soulItems.Count - 1; i >= 0; i--)
        {
            SoulRuntime soul = _soulItems[i];
            if ((soul.Pos - playerPos).sqrMagnitude > .75f * .75f) continue;
            _souls += soul.Value;
            PlaySfx("soul", .5f);
            if (soul.Object != null) Destroy(soul.Object);
            _soulItems.RemoveAt(i);
        }
    }

    private void DissolveMonstersToSouls()
    {
        for (int i = 0; i < _monsters.Count; i++)
        {
            MonsterRuntime monster = _monsters[i];
            if (monster.Dead) continue;
            monster.Dead = true;
            if (monster.Object != null) monster.Object.SetActive(false);
            SpawnSoul(monster.Pos);
        }
        CleanupDeadMonsters();
    }

    private void OnNightStarted(int night)
    {
        PlayMusic("night");
        PlaySfx("night", .35f);
        SetCampfireLit(true);
        ShowNotice($"第 {night} 夜 · 守住篝火");
    }

    private void OnWaveStarted(int wave, int total)
    {
        ShowNotice($"第 {wave} / {total} 波 · {_director.WaveCount} 只", 1.8f);
    }

    private void OnWaveCleared(int wave)
    {
        if (wave < ShanhaiRules.NightWaveTotal) ShowNotice($"第 {wave} 波已清 · 休整片刻", 1.8f);
    }

    private void OnDawnCame()
    {
        PlayMusic("hearth");
        PlaySfx("dawn", .65f);
        ClearWarnings();
        ClearShots();
        ClearHazards();
        ResetMerchantStock();
        SetCampfireLit(false);
        _prayTime = 0f;
        DissolveMonstersToSouls();
        ShowNotice("天亮了 · 未清的波次会在今夜重来", 2.8f);
    }

    private void OnRunWon()
    {
        ClearWarnings();
        ClearShots();
        SetCampfireLit(false);
        _running = false;
        _screen = Screen.RunWon;
        ShowNotice("二十波已清 · 山海暂宁", 3f);
        StartCoroutine(VictoryThenMenu());
    }

    private IEnumerator VictoryThenMenu()
    {
        yield return new WaitForSecondsRealtime(ShanhaiRules.VictoryRestartDelay);
        yield return ReturnToMenu();
    }

    private void SyncCompanions()
    {
        if (_player == null) return;
        for (int i = _companions.Count - 1; i >= 0; i--)
        {
            if (_roster.FindByKey(_companions[i].Key) != null) continue;
            if (_companions[i].Object != null) Destroy(_companions[i].Object);
            _companions.RemoveAt(i);
        }

        for (int i = 0; i < _roster.Members.Count; i++)
        {
            RunCompanion member = _roster.Members[i];
            bool exists = false;
            for (int j = 0; j < _companions.Count; j++)
                if (_companions[j].Key == member.Key) exists = true;
            if (exists) continue;

            Vector2 pos = _player.transform.position;
            GameObject obj = CreateMarker("Companion", pos, CompanionColor(member.Id), .34f, 5);
            SpriteRenderer core = Sprite(obj.transform, Paper, true, 6);
            core.transform.localScale = Vector3.one * .48f;
            _companions.Add(new CompanionRuntime
            {
                Key = member.Key,
                Pos = pos,
                Object = obj,
                Renderer = obj.GetComponent<SpriteRenderer>(),
            });
        }
    }

    private static Color CompanionColor(string id)
    {
        return id switch
        {
            "taotie" => new Color(.50f, .50f, .48f, 1f),
            "zhulong" => new Color(.30f, .33f, .37f, 1f),
            "qiongqi" => new Color(.46f, .36f, .40f, 1f),
            "A" => new Color(.94f, .64f, .26f, 1f),
            "B" => new Color(.38f, .72f, .54f, 1f),
            "C" => new Color(.65f, .45f, .84f, 1f),
            "D" => new Color(.84f, .40f, .40f, 1f),
            "E" => new Color(.36f, .60f, .84f, 1f),
            "F" => new Color(.75f, .70f, .28f, 1f),
            _ => new Color(.35f, .35f, .33f, 1f),
        };
    }

    private void UpdateCompanions(float dt)
    {
        Vector2 playerPos = _player.transform.position;
        for (int i = 0; i < _companions.Count; i++)
        {
            CompanionRuntime runtime = _companions[i];
            RunCompanion member = _roster.FindByKey(runtime.Key);
            if (member == null) continue;
            int rarity = (int)member.Rarity;

            if (member.Special == BeastSpecial.Mist)
            {
                runtime.MistCooldown -= dt;
                if (runtime.MistCooldown <= 0f)
                {
                    runtime.MistCooldown = ShanhaiRules.MistCooldown[rarity];
                    CastMist(runtime.Pos, ShanhaiRules.MistRadius[rarity], ShanhaiRules.MistDuration[rarity]);
                }
            }

            runtime.AttackCooldown = Mathf.Max(0f, runtime.AttackCooldown - dt);
            MonsterRuntime target = NearestEnemyTo(runtime.Pos, ShanhaiRules.SpiritEngageRange);
            Vector2 desired;
            if (target != null)
            {
                Vector2 delta = target.Pos - runtime.Pos;
                float dist = delta.magnitude;
                float range = ShanhaiRules.BeastRange[rarity];
                desired = dist > range ? delta / dist : Vector2.zero;
                if (dist <= range && runtime.AttackCooldown <= 0f)
                {
                    runtime.AttackCooldown = CurrentCompanionCooldown(member, rarity);
                    bool killed = DamageMonster(target, CurrentCompanionDamage(member, rarity), runtime.Key);
                    if (!killed && member.Special == BeastSpecial.Charm && target.CharmTimer <= 0f &&
                        UnityEngine.Random.value < ShanhaiRules.CharmChance[rarity])
                    {
                        target.CharmTimer = ShanhaiRules.CharmDuration[rarity];
                        target.Hp += ShanhaiRules.CharmBonusHp;
                        target.BlindTimer = 0f;
                        target.AllyStrikeTimer = 0f;
                    }
                }
            }
            else
            {
                float angle = Mathf.PI * 2f * i / Mathf.Max(1, _companions.Count);
                float radius = 1.10f + .22f * i;
                desired = playerPos + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius - runtime.Pos;
            }

            float toDesired = desired.magnitude;
            if (toDesired > ShanhaiRules.SpiritFollowStopRadius)
            {
                float speed = Mathf.Min(16f, ShanhaiRules.SpiritFollowBaseSpeed + toDesired * 3f);
                runtime.Pos += desired / toDesired * (speed * dt);
                ResolveObstacles(ref runtime.Pos, .24f);
                runtime.Pos.x = Mathf.Clamp(runtime.Pos.x, -WorldHalf + .24f, WorldHalf - .24f);
                runtime.Pos.y = Mathf.Clamp(runtime.Pos.y, -WorldHalf + .24f, WorldHalf - .24f);
            }
            if (runtime.Object != null)
                runtime.Object.transform.position = new Vector3(runtime.Pos.x, runtime.Pos.y, 0f);
        }
    }

    private void CastMist(Vector2 center, float radius, float duration)
    {
        float sq = radius * radius;
        for (int i = 0; i < _monsters.Count; i++)
        {
            MonsterRuntime monster = _monsters[i];
            if (monster.Dead || monster.CharmTimer > 0f) continue;
            if ((monster.Pos - center).sqrMagnitude > sq) continue;
            monster.BlindTimer = Mathf.Max(monster.BlindTimer, duration);
        }
    }

    private void OpenUpgrade()
    {
        if (_pendingOffers <= 0 || !_running) return;
        _offerIds = _roster.PickOffer(_offerRng);
        _screen = Screen.Upgrade;
    }

    private void ChooseOffer(string id)
    {
        if (_screen != Screen.Upgrade) return;
        if (!_roster.TryApply(id, out string message))
        {
            ShowNotice(message);
            return;
        }

        _pendingOffers = Mathf.Max(0, _pendingOffers - 1);
        SyncCompanions();
        ShowNotice(message);
        _screen = Screen.Game;
        if (_pendingOffers > 0) OpenUpgrade();
    }
}
