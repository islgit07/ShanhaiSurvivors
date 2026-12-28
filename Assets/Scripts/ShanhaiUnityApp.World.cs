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

        SpriteRenderer ground = Sprite(_worldRoot.transform, Paper, false, 0);
        ground.transform.localScale = new Vector3(WorldHalf * 2f, WorldHalf * 2f, 1f);
        ground.name = "PaperGround";

        LineRenderer frame = Line(_worldRoot.transform, Ink, .08f, 1);
        frame.loop = true;
        frame.positionCount = 4;
        frame.SetPositions(new[]
        {
            new Vector3(-WorldHalf, -WorldHalf), new Vector3(-WorldHalf, WorldHalf),
            new Vector3(WorldHalf, WorldHalf), new Vector3(WorldHalf, -WorldHalf),
        });

        var rng = new System.Random(unchecked(System.Environment.TickCount * 31 + 20261229));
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

        _campfire = CreateMarker("Campfire", Vector2.zero, new Color(.12f, .12f, .11f, 1f), CampfireBaseScale, 5);
        SpriteRenderer halo = Sprite(_campfire.transform, new Color(.98f, .98f, .97f, .70f), true, 4);
        halo.transform.localScale = Vector3.one * .54f;
        SpriteRenderer ember = Sprite(_campfire.transform, new Color(.88f, .30f, .16f, .96f), true, 6);
        ember.name = "CampfireEmber";
        ember.transform.localScale = Vector3.one * .42f;
        _campfireEmber = ember.gameObject;
        _campfireEmber.SetActive(false);

        _merchant = CreateMarker("Merchant", new Vector2(2.4f, .6f), new Color(.42f, .42f, .40f, 1f), .46f, 4);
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
        float speed = ShanhaiRules.MasterMoveSpeed;
        if (_chillTimer > 0f) speed *= ShanhaiRules.ChillSpeedMul;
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
        if (_merchant != null) _merchant.SetActive(!lit);
    }

    private GameObject CreateMarker(string name, Vector2 position, Color color, float scale, int order)
    {
        SpriteRenderer sprite = Sprite(_worldRoot.transform, color, true, order);
        sprite.name = name;
        sprite.transform.position = new Vector3(position.x, position.y, 0f);
        sprite.transform.localScale = Vector3.one * scale;
        return sprite.gameObject;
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
