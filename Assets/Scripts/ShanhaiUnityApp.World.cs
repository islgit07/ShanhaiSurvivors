using System.Collections.Generic;
using Shanhai;
using UnityEngine;

public sealed partial class ShanhaiUnityApp
{
    private const float WorldHalf = ShanhaiRules.WorldHalf;
    private const float CampfireBaseScale = 0.62f;

    private void BuildCamera()
    {
        Camera camera = Camera.main;
        if (camera == null)
        {
            var go = new GameObject("Main Camera");
            camera = go.AddComponent<Camera>();
            go.AddComponent<AudioListener>();
            go.tag = "MainCamera";
        }

        camera.orthographic = true;
        camera.orthographicSize = 6.5f;
        camera.backgroundColor = Paper;
        camera.transform.position = new Vector3(0, 0, -10);
    }

    private void ResetCamera()
    {
        Camera camera = Camera.main;
        if (camera == null) return;
        camera.transform.position = new Vector3(0, 0, -10);
    }

    private void FocusCameraOnPlayer(float dt)
    {
        Camera camera = Camera.main;
        if (camera == null || _player == null) return;
        Vector2 playerPos = _player.transform.position;
        float halfHeight = 6.5f;
        float halfWidth = halfHeight * camera.aspect;
        float targetX = Mathf.Clamp(playerPos.x, -WorldHalf + halfWidth, WorldHalf - halfWidth);
        float targetY = Mathf.Clamp(playerPos.y, -WorldHalf + halfHeight, WorldHalf - halfHeight);
        Vector3 target = new Vector3(targetX, targetY, -10f);
        float t = 1f - Mathf.Exp(-6f * Mathf.Max(0f, dt));
        camera.transform.position = Vector3.Lerp(camera.transform.position, target, t);
    }

    private void BuildWorld()
    {
        ClearWorld();
        _worldRoot = new GameObject("InkWorld");

        SpriteRenderer ground = FormalSprite(_worldRoot.transform, "Art/bg_ash", Vector2.zero, WorldHalf * 2f, -3)
            ?? Sprite(_worldRoot.transform, Paper, false, 0);
        if (ground.sprite != null)
            ground.transform.localScale = new Vector3(
                WorldHalf * 2f / Mathf.Max(.01f, ground.sprite.bounds.size.x),
                WorldHalf * 2f / Mathf.Max(.01f, ground.sprite.bounds.size.y), 1f);
        ground.name = "PaperGround";

        LineRenderer frame = Line(_worldRoot.transform, Ink, .08f, 1);
        frame.loop = true;
        frame.positionCount = 4;
        frame.SetPositions(new[]
        {
            new Vector3(-WorldHalf, -WorldHalf), new Vector3(-WorldHalf, WorldHalf),
            new Vector3(WorldHalf, WorldHalf), new Vector3(WorldHalf, -WorldHalf),
        });

        var rng = new System.Random(_worldSeed == 0
            ? unchecked(System.Environment.TickCount * 31 + 20261229)
            : _worldSeed);
        for (int i = 0; i < 6; i++)
        {
            Vector2 p = new Vector2(Range(rng, -22f, 22f), Range(rng, -22f, 22f));
            SpriteRenderer wash = Sprite(_worldRoot.transform, new Color(.78f, .84f, .85f, .46f), true, -1);
            wash.transform.position = new Vector3(p.x, p.y, .1f);
            wash.transform.localScale = Vector3.one * Range(rng, 1.2f, 2.2f);
        }

        // 可碰撞的焦墨岩石：沿用 PlaneField 的净空、边距、半径和间距口径。
        for (int attempt = 0; attempt < 1600 && _obstacles.Count < 80; attempt++)
        {
            float radius = Range(rng, .6f, 1.3f);
            Vector2 p = new Vector2(Range(rng, -WorldHalf + 1.5f, WorldHalf - 1.5f),
                Range(rng, -WorldHalf + 1.5f, WorldHalf - 1.5f));
            if (p.magnitude < 5f + radius) continue;
            bool overlaps = false;
            for (int i = 0; i < _obstacles.Count; i++)
            {
                Obstacle other = _obstacles[i];
                if (Vector2.Distance(p, other.Pos) < radius + other.Radius + 2f)
                {
                    overlaps = true;
                    break;
                }
            }
            if (overlaps) continue;

            Color rockColor = new Color(.52f, .52f, .50f, Range(rng, .58f, .82f));
            CreateMarker("Rock", p, rockColor, radius * 2f, 2);
            _obstacles.Add(new Obstacle { Pos = p, Radius = radius });
        }

        BuildZones(rng);
        BuildChests(rng);

        _campfire = CreateMarker("Campfire", Vector2.zero, new Color(.12f, .12f, .11f, 1f), CampfireBaseScale, 5);
        SpriteRenderer halo = Sprite(_campfire.transform, new Color(.98f, .98f, .97f, .70f), true, 4);
        halo.transform.localScale = Vector3.one * .54f;
        SpriteRenderer ember = Sprite(_campfire.transform, new Color(.88f, .30f, .16f, .96f), true, 6);
        ember.name = "CampfireEmber";
        ember.transform.localScale = Vector3.one * .42f;
        _campfireEmber = ember.gameObject;
        _campfireEmber.SetActive(false);

        _merchantHome = new Vector2(2.4f, .6f);
        _merchant = CreateMarker("Merchant", _merchantHome, new Color(.42f, .42f, .40f, 1f), .46f, 4);
        BeginMerchantArrival();
        _player = CreateMarker("Player", new Vector2(0f, 1.5f), Ink, .44f, 6);
        SpriteRenderer playerCore = Sprite(_player.transform, Paper, true, 7);
        playerCore.transform.localScale = Vector3.one * .55f;

        LineRenderer mistLine = Line(_worldRoot.transform, new Color(.15f, .15f, .14f, .10f), .16f, -2);
        mistLine.positionCount = 6;
        mistLine.SetPositions(new[]
        {
            new Vector3(-23, 14), new Vector3(-14, 12), new Vector3(-5, 14),
            new Vector3(4, 11), new Vector3(14, 13), new Vector3(23, 10),
        });

        _monsterRoot = new GameObject("Monsters").transform;
        _monsterRoot.SetParent(_worldRoot.transform, false);
        ResetCamera();
        if (Camera.main != null) Camera.main.transform.position = new Vector3(0f, 1.5f, -10f);
    }

    private void ClearWorld()
    {
        _monsters.Clear();
        _warnings.Clear();
        _soulItems.Clear();
        _companions.Clear();
        _shots.Clear();
        _hazards.Clear();
        _chests.Clear();
        _zones.Clear();
        _obstacles.Clear();
        if (_worldRoot != null)
        {
            Destroy(_worldRoot);
            _worldRoot = null;
        }
        _player = null;
        _campfire = null;
        _campfireEmber = null;
        _merchant = null;
        _monsterRoot = null;
    }

    private static float Range(System.Random rng, float min, float max) =>
        min + (float)rng.NextDouble() * (max - min);

    private void BuildZones(System.Random rng)
    {
        ZoneKind[] kinds = { ZoneKind.Mud, ZoneKind.Spring, ZoneKind.Thorns, ZoneKind.Wind, ZoneKind.Mud };
        for (int i = 0; i < kinds.Length; i++)
        {
            Vector2 pos = Vector2.zero;
            bool found = false;
            for (int attempt = 0; attempt < 80; attempt++)
            {
                Vector2 candidate = new Vector2(Range(rng, -21f, 21f), Range(rng, -21f, 21f));
                if (candidate.magnitude < 7f || !IsSpawnSpotFree(candidate, 2.2f)) continue;
                pos = candidate;
                found = true;
                break;
            }
            if (!found) continue;
            float radius = kinds[i] == ZoneKind.Wind ? 1.4f : Range(rng, 1.2f, 2f);
            float length = kinds[i] == ZoneKind.Wind ? Range(rng, 5f, 8f) : 0f;
            float angle = kinds[i] == ZoneKind.Wind ? Range(rng, 0f, Mathf.PI * 2f) : 0f;
            Color color = kinds[i] switch
            {
                ZoneKind.Mud => new Color(.36f, .36f, .34f, .20f),
                ZoneKind.Spring => new Color(.68f, .72f, .70f, .28f),
                ZoneKind.Thorns => new Color(.18f, .18f, .16f, .24f),
                _ => new Color(.55f, .58f, .58f, .17f),
            };
            SpriteRenderer visual = Sprite(_worldRoot.transform, color, kinds[i] != ZoneKind.Wind, -1);
            visual.name = $"Zone_{kinds[i]}";
            visual.transform.position = new Vector3(pos.x, pos.y, .15f);
            visual.transform.localScale = kinds[i] == ZoneKind.Wind
                ? new Vector3(length, radius * 2f, 1f)
                : Vector3.one * radius * 2f;
            if (kinds[i] == ZoneKind.Wind) visual.transform.rotation = Quaternion.Euler(0f, 0f, angle * Mathf.Rad2Deg);
            _zones.Add(new ZoneRuntime
            {
                Kind = kinds[i], Pos = pos, Radius = radius, Length = length,
                WindDir = kinds[i] == ZoneKind.Wind ? new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) : Vector2.zero,
                Tick = 0f, Object = visual.gameObject,
            });
        }
    }

    private void BuildChests(System.Random rng)
    {
        int count = rng.Next(ShanhaiRules.ChestCountMin, ShanhaiRules.ChestCountMax + 1);
        for (int i = 0; i < count; i++)
        {
            for (int attempt = 0; attempt < 80; attempt++)
            {
                Vector2 candidate = new Vector2(Range(rng, -21f, 21f), Range(rng, -21f, 21f));
                if (candidate.magnitude < 7f || !IsSpawnSpotFree(candidate, .9f)) continue;
                bool overlaps = false;
                for (int j = 0; j < _chests.Count; j++)
                    if ((_chests[j].Pos - candidate).sqrMagnitude < 3.2f * 3.2f) overlaps = true;
                if (overlaps) continue;

                GameObject chest = CreateMarker("Chest", candidate, new Color(.64f, .48f, .20f, 1f), .42f, 3);
                SpriteRenderer lid = Sprite(chest.transform, new Color(.92f, .84f, .62f, .9f), true, 4);
                lid.transform.localScale = Vector3.one * .48f;
                _chests.Add(new ChestRuntime
                {
                    Pos = candidate,
                    Object = chest,
                    Renderer = chest.GetComponent<SpriteRenderer>(),
                });
                break;
            }
        }
    }

    private bool ZoneContains(ZoneRuntime zone, Vector2 position)
    {
        if (zone.Kind != ZoneKind.Wind)
            return (position - zone.Pos).sqrMagnitude <= zone.Radius * zone.Radius;
        Vector2 local = position - zone.Pos;
        float along = Vector2.Dot(local, zone.WindDir);
        float across = Mathf.Abs(Vector2.Dot(local, new Vector2(-zone.WindDir.y, zone.WindDir.x)));
        return Mathf.Abs(along) <= zone.Length * .5f && across <= zone.Radius;
    }

    private float ZoneSpeedMultiplier(Vector2 position, Vector2 movement)
    {
        float multiplier = 1f;
        for (int i = 0; i < _zones.Count; i++)
        {
            ZoneRuntime zone = _zones[i];
            if (!ZoneContains(zone, position)) continue;
            if (zone.Kind == ZoneKind.Mud) multiplier *= ShanhaiRules.MudSpeedMul;
            if (zone.Kind == ZoneKind.Wind && movement.sqrMagnitude > .001f)
                multiplier *= Vector2.Dot(movement.normalized, zone.WindDir) >= 0f
                    ? ShanhaiRules.WindSpeedMul : 1f / ShanhaiRules.WindSpeedMul;
        }
        return multiplier;
    }

    private void MovePlayer(float dt)
    {
        if (_player == null || _playerDead) return;
        float x = (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow) ? 1f : 0f)
                  - (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow) ? 1f : 0f);
        float y = (Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow) ? 1f : 0f)
                  - (Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow) ? 1f : 0f);
        Vector2 input = new Vector2(x, y);
        ApplyPlayerMovement(input, dt);
    }

    private void ApplyPlayerMovement(Vector2 input, float dt)
    {
        if (_player == null || _playerDead) return;
        if (input.sqrMagnitude > 1f) input.Normalize();
        float speed = CurrentMoveSpeed();
        if (_chillTimer > 0f) speed *= ShanhaiRules.ChillSpeedMul;
        speed *= ZoneSpeedMultiplier(_player.transform.position, input);
        Vector2 p = _player.transform.position;
        p += input * (speed * dt);
        ResolveObstacles(ref p, ShanhaiRules.MasterBodyRadius);
        p.x = Mathf.Clamp(p.x, -WorldHalf + ShanhaiRules.MasterBodyRadius, WorldHalf - ShanhaiRules.MasterBodyRadius);
        p.y = Mathf.Clamp(p.y, -WorldHalf + ShanhaiRules.MasterBodyRadius, WorldHalf - ShanhaiRules.MasterBodyRadius);
        _player.transform.position = new Vector3(p.x, p.y, 0f);
        FocusCameraOnPlayer(dt);
    }

    private void ResolveObstacles(ref Vector2 pos, float bodyRadius)
    {
        for (int i = 0; i < _obstacles.Count; i++)
        {
            Obstacle obstacle = _obstacles[i];
            Vector2 delta = pos - obstacle.Pos;
            float minDist = obstacle.Radius + bodyRadius;
            float sqr = delta.sqrMagnitude;
            if (sqr >= minDist * minDist) continue;
            float dist = Mathf.Sqrt(sqr);
            Vector2 normal = dist > .0001f ? delta / dist : Vector2.right;
            pos = obstacle.Pos + normal * minDist;
        }
    }

    private bool IsSpawnSpotFree(Vector2 pos, float margin)
    {
        if (Mathf.Abs(pos.x) > WorldHalf - 1.5f || Mathf.Abs(pos.y) > WorldHalf - 1.5f) return false;
        for (int i = 0; i < _obstacles.Count; i++)
        {
            Obstacle obstacle = _obstacles[i];
            float minDist = obstacle.Radius + margin;
            if ((pos - obstacle.Pos).sqrMagnitude < minDist * minDist) return false;
        }
        return true;
    }

    private void UpdateCampfireVisual(float dt)
    {
        _campfirePulse += dt;
        if (_campfire != null)
        {
            float scale = CampfireBaseScale * (1f + Mathf.Sin(_campfirePulse * 3.2f) * .06f);
            _campfire.transform.localScale = Vector3.one * scale;
        }
    }

    private void SetCampfireLit(bool lit)
    {
        _campfireLit = lit;
        if (_campfireEmber != null) _campfireEmber.SetActive(lit);
        if (_merchant != null)
        {
            if (lit)
            {
                _merchantArriving = false;
                _merchant.SetActive(false);
            }
            else BeginMerchantArrival();
        }
    }

    private void BeginMerchantArrival()
    {
        if (_merchant == null) return;
        Vector2 direction = new Vector2(.96f, -.28f).normalized;
        _merchant.transform.position = new Vector3(
            _merchantHome.x + direction.x * 14.5f,
            _merchantHome.y + direction.y * 14.5f, 0f);
        _merchant.SetActive(true);
        _merchantArriving = true;
    }

    private void UpdateMerchantMotion(float dt)
    {
        if (!_merchantArriving || _merchant == null || !_merchant.activeSelf) return;
        Vector2 current = _merchant.transform.position;
        Vector2 delta = _merchantHome - current;
        float distance = delta.magnitude;
        if (distance <= .08f)
        {
            _merchant.transform.position = new Vector3(_merchantHome.x, _merchantHome.y, 0f);
            _merchantArriving = false;
            return;
        }
        float speed = distance < 2.2f ? Mathf.Lerp(2.5f, 12f, distance / 2.2f) : 12f;
        current += delta / distance * speed * dt;
        _merchant.transform.position = new Vector3(current.x, current.y, 0f);
    }

    private GameObject CreateMarker(string name, Vector2 position, Color color, float scale, int order)
    {
        string formalResource = name switch
        {
            "Chest" => "Art/chest",
            "Merchant" => "Art/merchant",
            "Player" => "Art/player",
            "Companion" => "Art/pet",
            "Soul" => "Art/coin",
            _ => "",
        };
        if (!string.IsNullOrEmpty(formalResource))
        {
            SpriteRenderer formal = FormalSprite(_worldRoot.transform, formalResource, position, scale, order);
            if (formal != null) return formal.gameObject;
        }
        SpriteRenderer sprite = Sprite(_worldRoot.transform, color, true, order);
        sprite.name = name;
        sprite.transform.position = new Vector3(position.x, position.y, 0f);
        sprite.transform.localScale = Vector3.one * scale;
        return sprite.gameObject;
    }

    private SpriteRenderer FormalSprite(Transform parent, string resource, Vector2 position, float scale, int order)
    {
        if (!_formalSprites.TryGetValue(resource, out Sprite sprite))
        {
            Texture2D texture = Resources.Load<Texture2D>(resource);
            if (texture == null) return null;
            float pixelsPerUnit = Mathf.Max(texture.width, texture.height);
            sprite = UnityEngine.Sprite.Create(texture,
                new Rect(0f, 0f, texture.width, texture.height), new Vector2(.5f, .5f), pixelsPerUnit);
            _formalSprites[resource] = sprite;
        }
        var go = new GameObject("FormalSprite");
        go.transform.SetParent(parent, false);
        go.transform.position = new Vector3(position.x, position.y, 0f);
        go.transform.localScale = Vector3.one * scale;
        SpriteRenderer renderer = go.AddComponent<SpriteRenderer>();
        renderer.sprite = sprite;
        renderer.color = Color.white;
        renderer.sortingOrder = order;
        return renderer;
    }

    private SpriteRenderer Sprite(Transform parent, Color color, bool circle, int order)
    {
        string key = $"{circle}:{ColorUtility.ToHtmlStringRGBA(color)}";
        if (!_sprites.TryGetValue(key, out Sprite sprite))
        {
            int size = circle ? 64 : 1;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear };
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = (x + .5f) / size * 2f - 1f;
                    float dy = (y + .5f) / size * 2f - 1f;
                    float a = circle ? Mathf.Clamp01((1f - Mathf.Sqrt(dx * dx + dy * dy)) * 10f) : 1f;
                    Color pixel = color;
                    pixel.a *= a;
                    texture.SetPixel(x, y, pixel);
                }
            }
            texture.Apply();
            sprite = UnityEngine.Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(.5f, .5f), size);
            _sprites[key] = sprite;
        }

        var go = new GameObject("InkSprite");
        go.transform.SetParent(parent, false);
        SpriteRenderer renderer = go.AddComponent<SpriteRenderer>();
        renderer.sprite = sprite;
        renderer.sortingOrder = order;
        return renderer;
    }

    private LineRenderer Line(Transform parent, Color color, float width, int order)
    {
        var go = new GameObject("InkLine");
        go.transform.SetParent(parent, false);
        LineRenderer line = go.AddComponent<LineRenderer>();
        line.material = new Material(Shader.Find("Sprites/Default"));
        line.startColor = color;
        line.endColor = color;
        line.startWidth = width;
        line.endWidth = width;
        line.useWorldSpace = true;
        line.sortingOrder = order;
        return line;
    }
}
