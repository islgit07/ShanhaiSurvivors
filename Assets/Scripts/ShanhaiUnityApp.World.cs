using System.Collections.Generic;
using Shanhai;
using UnityEngine;

public sealed partial class ShanhaiUnityApp
{
    private const float WorldHalf = ShanhaiRules.WorldHalf;
    private const float CampfireBaseScale = 0.62f;

    private enum FormationKind { Ring, Wall, Boulders, Pond }

    private sealed class FormationLayout
    {
        public FormationKind Kind;
        public Vector2 Center;
        public float Extent;
    }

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
        camera.renderingPath = RenderingPath.Forward;
        camera.transparencySortMode = TransparencySortMode.Orthographic;
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.orthographicSize = 6.5f;
        camera.backgroundColor = Paper;
        camera.allowHDR = false;
        camera.allowMSAA = false;
        camera.useOcclusionCulling = false;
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

        var rng = new System.Random(_worldSeed == 0
            ? unchecked(System.Environment.TickCount * 31 + 20261229)
            : _worldSeed);
        BuildInkLandscape(rng);

        // 先摆 PlaneField 的四种形态，再摆效果区、宝箱和散点。
        BuildFormations(rng);
        BuildZones(rng);
        BuildChests(rng);
        ScatterNaturalObstacles(rng);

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

        _monsterRoot = new GameObject("Monsters").transform;
        _monsterRoot.SetParent(_worldRoot.transform, false);
        ResetCamera();
        if (Camera.main != null) Camera.main.transform.position = new Vector3(0f, 1.5f, -10f);
    }

    private void BuildInkLandscape(System.Random rng)
    {
        // Godot PlaneField 的 GridLines + InkLandscape 合并迁移。所有装饰层
        // 只画在 sortingOrder -4~-1，不参与碰撞和刷怪，种子固定后构图稳定。
        for (int i = 0; i < 42; i++)
        {
            Vector2 pos = new Vector2(Range(rng, -WorldHalf + 3f, WorldHalf - 3f),
                Range(rng, -WorldHalf + 3f, WorldHalf - 3f));
            if (pos.magnitude < 7f) continue;
            float radius = Range(rng, 2.4f, 6.2f);
            Color[] washes =
            {
                new Color(.12f, .11f, .10f, .045f),
                new Color(.22f, .21f, .19f, .032f),
                new Color(.30f, .35f, .35f, .035f),
                new Color(.72f, .72f, .68f, .045f),
            };
            SpriteRenderer wash = Sprite(_worldRoot.transform, washes[i % washes.Length], true, -4);
            wash.transform.position = new Vector3(pos.x, pos.y, .2f);
            wash.transform.localScale = new Vector3(radius * Range(rng, 1.0f, 1.8f), radius, 1f);
        }

        // 远山与墨溪是原版的视觉主轴，压在世界边缘后方。
        Vector3[] farMountain = new Vector3[17];
        Vector3[] nearMountain = new Vector3[17];
        for (int i = 0; i < 17; i++)
        {
            float t = i / 16f;
            float x = Mathf.Lerp(-WorldHalf - 2f, WorldHalf + 2f, t);
            farMountain[i] = new Vector3(x, -WorldHalf + 1.5f + Range(rng, .8f, 2.8f), .15f);
            nearMountain[i] = new Vector3(x, -WorldHalf + .4f + Range(rng, .7f, 2.2f), .10f);
        }
        AddLandscapeStroke(farMountain, new Color(.10f, .09f, .08f, .13f), .55f, -3);
        AddLandscapeStroke(nearMountain, new Color(.07f, .06f, .055f, .20f), .72f, -2);
        AddLandscapeStroke(nearMountain, new Color(.08f, .08f, .075f, .12f), .10f, -1);

        Vector3[] river = new Vector3[9];
        float riverBase = Range(rng, 10.5f, 14.5f);
        for (int i = 0; i < river.Length; i++)
        {
            float t = i / 8f;
            river[i] = new Vector3(Mathf.Lerp(-WorldHalf - 3f, WorldHalf + 3f, t),
                riverBase + Mathf.Sin(t * Mathf.PI * 1.25f + Range(rng, -.35f, .35f)) * 3f, .12f);
        }
        AddLandscapeStroke(river, new Color(.20f, .28f, .29f, .08f), 1.05f, -3);
        AddLandscapeStroke(river, new Color(.46f, .58f, .59f, .16f), .28f, -2);
        AddLandscapeStroke(river, new Color(.92f, .95f, .94f, .28f), .055f, -1);

        DrawSanctuaryCourtyard();
        DrawMeadowDetails(rng);
        DrawLandscapeShrines(rng);
        DrawLandscapeMist(rng);
        DrawLandscapeFrame();
    }

    private void DrawSanctuaryCourtyard()
    {
        DrawLandscapeRing(Vector2.zero, 4.75f, new Color(.08f, .08f, .075f, .22f), .07f, -2);
        DrawLandscapeRing(Vector2.zero, 4.42f, new Color(.08f, .08f, .075f, .09f), .035f, -2);
        DrawLandscapeRing(Vector2.zero, 2.45f, new Color(.08f, .08f, .075f, .22f), .045f, -2);
        SpriteRenderer altar = Sprite(_worldRoot.transform, new Color(.98f, .98f, .97f, .66f), true, -2);
        altar.transform.position = new Vector3(0f, 0f, .2f);
        altar.transform.localScale = Vector3.one * 2.35f;
        SpriteRenderer yin = Sprite(_worldRoot.transform, new Color(.08f, .08f, .075f, .52f), true, -1);
        yin.transform.position = new Vector3(0f, -.28f, .1f);
        yin.transform.localScale = Vector3.one * 1.16f;
        SpriteRenderer yang = Sprite(_worldRoot.transform, new Color(.98f, .98f, .97f, .86f), true, 0);
        yang.transform.position = new Vector3(0f, .28f, .08f);
        yang.transform.localScale = Vector3.one * 1.16f;
        foreach (Vector2 dir in new[] { Vector2.left, Vector2.right, Vector2.up, Vector2.down })
            AddLandscapeStroke(new[]
            {
                new Vector3(dir.x * 4.9f, dir.y * 4.9f, .2f),
                new Vector3(dir.x * 7.0f, dir.y * 7.0f, .2f),
            }, new Color(.08f, .08f, .075f, .10f), .08f, -2);
    }

    private void DrawMeadowDetails(System.Random rng)
    {
        for (int i = 0; i < 72; i++)
        {
            Vector2 p = new Vector2(Range(rng, -WorldHalf + 1.5f, WorldHalf - 1.5f),
                Range(rng, -WorldHalf + 1.5f, WorldHalf - 1.5f));
            if (p.magnitude < 6.5f) continue;
            float lean = Range(rng, -.18f, .18f);
            AddLandscapeStroke(new[]
            {
                new Vector3(p.x, p.y, .1f),
                new Vector3(p.x + lean, p.y - Range(rng, .18f, .34f), .1f),
            }, new Color(.08f, .08f, .075f, i % 3 == 0 ? .22f : .11f), .045f, -1);
        }
        for (int i = 0; i < 8; i++)
        {
            Vector2 p = new Vector2(Range(rng, -WorldHalf + 2f, WorldHalf - 2f),
                Range(rng, -WorldHalf + 2f, WorldHalf - 2f));
            if (p.magnitude < 9f) { i--; continue; }
            float height = Range(rng, 1.2f, 2.5f);
            AddLandscapeStroke(new[]
            {
                new Vector3(p.x, p.y, .1f), new Vector3(p.x + Range(rng, -.35f, .35f), p.y + height, .1f),
            }, new Color(.08f, .08f, .075f, .26f), .08f, -1);
            for (int leaf = 0; leaf < 4; leaf++)
            {
                float y = p.y + height * (leaf + 1) / 5f;
                AddLandscapeStroke(new[]
                {
                    new Vector3(p.x, y, .1f), new Vector3(p.x + (leaf % 2 == 0 ? .55f : -.55f), y + .18f, .1f),
                }, new Color(.08f, .08f, .075f, .20f), .045f, -1);
            }
        }
    }

    private void DrawLandscapeShrines(System.Random rng)
    {
        for (int i = 0; i < 4; i++)
        {
            Vector2 p = new Vector2(Range(rng, -WorldHalf + 4f, WorldHalf - 4f),
                Range(rng, -WorldHalf + 4f, WorldHalf - 4f));
            if (p.magnitude < 10f) { i--; continue; }
            DrawLandscapeRing(p, .62f, new Color(.08f, .08f, .075f, .20f), .045f, -1);
            AddLandscapeStroke(new[]
            {
                new Vector3(p.x, p.y - .36f, .1f), new Vector3(p.x, p.y + .52f, .1f),
            }, new Color(.08f, .08f, .075f, .18f), .055f, -1);
            AddLandscapeStroke(new[]
            {
                new Vector3(p.x - .36f, p.y + .10f, .1f), new Vector3(p.x + .36f, p.y + .10f, .1f),
            }, new Color(.08f, .08f, .075f, .14f), .035f, -1);
        }
    }

    private void DrawLandscapeMist(System.Random rng)
    {
        for (int i = 0; i < 10; i++)
        {
            Vector2 p = new Vector2(Range(rng, -WorldHalf + 2f, WorldHalf - 2f),
                Range(rng, -WorldHalf + 2f, WorldHalf - 2f));
            if (p.magnitude < 8f) { i--; continue; }
            float radius = Range(rng, 1.2f, 3.4f);
            SpriteRenderer mist = Sprite(_worldRoot.transform, new Color(.86f, .89f, .88f, .055f), true, -1);
            mist.transform.position = new Vector3(p.x, p.y, .18f);
            mist.transform.localScale = new Vector3(radius * 1.8f, radius * .45f, 1f);
            Vector3[] curl = new Vector3[5];
            for (int point = 0; point < curl.Length; point++)
            {
                float t = point / 4f;
                curl[point] = new Vector3(p.x - radius + t * radius * 2f,
                    p.y + Mathf.Sin(t * Mathf.PI * 1.4f + i) * .24f, .12f);
            }
            AddLandscapeStroke(curl, new Color(.18f, .20f, .19f, .08f), .12f, -1);
        }
    }

    private void DrawLandscapeFrame()
    {
        AddLandscapeStroke(new[]
        {
            new Vector3(-WorldHalf, -WorldHalf), new Vector3(-WorldHalf, WorldHalf),
            new Vector3(WorldHalf, WorldHalf), new Vector3(WorldHalf, -WorldHalf), new Vector3(-WorldHalf, -WorldHalf),
        }, new Color(.08f, .08f, .075f, .30f), .22f, 1);
        AddLandscapeStroke(new[]
        {
            new Vector3(-WorldHalf + .34f, -WorldHalf + .34f), new Vector3(-WorldHalf + .34f, WorldHalf - .34f),
            new Vector3(WorldHalf - .34f, WorldHalf - .34f), new Vector3(WorldHalf - .34f, -WorldHalf + .34f),
            new Vector3(-WorldHalf + .34f, -WorldHalf + .34f),
        }, new Color(.08f, .08f, .075f, .12f), .05f, 1);
    }

    private void AddLandscapeStroke(Vector3[] positions, Color color, float width, int order)
    {
        LineRenderer stroke = Line(_worldRoot.transform, color, width, order);
        stroke.positionCount = positions.Length;
        stroke.SetPositions(positions);
    }

    private void DrawLandscapeRing(Vector2 center, float radius, Color color, float width, int order)
    {
        Vector3[] points = new Vector3[49];
        for (int i = 0; i < points.Length; i++)
        {
            float a = Mathf.PI * 2f * i / 48f;
            points[i] = new Vector3(center.x + Mathf.Cos(a) * radius, center.y + Mathf.Sin(a) * radius, .2f);
        }
        AddLandscapeStroke(points, color, width, order);
    }

    private void BuildFormations(System.Random rng)
    {
        var bag = new List<FormationKind>
        {
            FormationKind.Ring, FormationKind.Wall, FormationKind.Boulders, FormationKind.Pond,
        };
        for (int i = bag.Count - 1; i > 0; i--)
        {
            int j = rng.Next(i + 1);
            FormationKind swap = bag[i];
            bag[i] = bag[j];
            bag[j] = swap;
        }
        int wanted = 4 + rng.Next(2);
        if (wanted > bag.Count) bag.Add((FormationKind)rng.Next(4));
        var layouts = new List<FormationLayout>(wanted);

        for (int index = 0; index < wanted; index++)
        {
            FormationKind kind = bag[index];
            float extent = FormationExtent(kind);
            float limit = WorldHalf - 1.5f - extent;
            bool placed = false;
            for (int attempt = 0; attempt < 1600 && !placed; attempt++)
            {
                float relax = attempt < 300 ? 1f : attempt < 700 ? .6f : .3f;
                Vector2 center = new Vector2(Range(rng, -limit, limit), Range(rng, -limit, limit));
                if (center.magnitude < 5f + extent + 1f) continue;
                bool crowded = false;
                for (int i = 0; i < layouts.Count; i++)
                {
                    FormationLayout other = layouts[i];
                    if (Vector2.Distance(center, other.Center) < (6f + extent + other.Extent) * relax)
                    {
                        crowded = true;
                        break;
                    }
                }
                if (crowded) continue;
                if (!TryPlaceFormation(kind, center, rng, out List<Obstacle> pieces)) continue;
                CommitFormation(kind, pieces, index, rng);
                layouts.Add(new FormationLayout { Kind = kind, Center = center, Extent = extent });
                placed = true;
            }
            if (!placed)
            {
                Vector2 fallback = index switch
                {
                    0 => new Vector2(0f, 16f),
                    1 => new Vector2(16f, 0f),
                    2 => new Vector2(0f, -16f),
                    _ => new Vector2(-16f, 0f),
                };
                if (TryPlaceFormation(kind, fallback, rng, out List<Obstacle> pieces))
                {
                    CommitFormation(kind, pieces, index, rng);
                    layouts.Add(new FormationLayout { Kind = kind, Center = fallback, Extent = extent });
                }
            }
        }
    }

    private static float FormationExtent(FormationKind kind) => kind switch
    {
        FormationKind.Ring => 4.2f,
        FormationKind.Wall => 8.4f,
        FormationKind.Boulders => 4f,
        _ => 3f,
    };

    private bool TryPlaceFormation(FormationKind kind, Vector2 center, System.Random rng,
        out List<Obstacle> pieces)
    {
        List<Obstacle> staged = new List<Obstacle>();
        pieces = staged;
        bool TryStage(Vector2 pos, float radius)
        {
            if (!IsMapObstacleSpotFree(pos, radius, 2f, 1f, staged)) return false;
            staged.Add(new Obstacle { Pos = pos, Radius = radius });
            return true;
        }

        switch (kind)
        {
            case FormationKind.Ring:
            {
                const float ringRadius = 3.4f;
                const float stoneRadius = .62f;
                float start = Range(rng, 0f, Mathf.PI * 2f);
                float openingAngle = 3f / ringRadius;
                float need = stoneRadius * 2f + 1f + .05f;
                float step = 2f * Mathf.Asin(Mathf.Min(1f, need / (2f * ringRadius)));
                for (float angle = openingAngle * .5f;
                     angle < Mathf.PI * 2f - openingAngle * .5f;
                     angle += step)
                {
                    Vector2 pos = center + new Vector2(Mathf.Cos(start + angle), Mathf.Sin(start + angle)) * ringRadius;
                    TryStage(pos, stoneRadius);
                }
                if (pieces.Count < 6) { pieces.Clear(); return false; }
                return true;
            }
            case FormationKind.Wall:
            {
                int count = 4 + rng.Next(3);
                float angle = Range(rng, 0f, Mathf.PI * 2f);
                Vector2 direction = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                for (int i = 0; i < count; i++)
                {
                    if (i == count / 2) continue;
                    Vector2 pos = center + direction * ((i - (count - 1) * .5f) * 3f);
                    TryStage(pos, Range(rng, .6f, .9f));
                }
                if (pieces.Count < count - 1) { pieces.Clear(); return false; }
                return true;
            }
            case FormationKind.Boulders:
            {
                int count = 3 + rng.Next(2);
                float offset = Range(rng, 0f, Mathf.PI * 2f);
                for (int i = 0; i < count; i++)
                {
                    float angle = offset + Mathf.PI * 2f * i / count;
                    Vector2 pos = center + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * 2.6f;
                    TryStage(pos, Range(rng, 1f, 1.3f));
                }
                if (pieces.Count < 3) { pieces.Clear(); return false; }
                return true;
            }
            default:
                return TryStage(center, Range(rng, 2f, 3f));
        }
    }

    private void CommitFormation(FormationKind kind, List<Obstacle> pieces, int id, System.Random rng)
    {
        bool pond = kind == FormationKind.Pond;
        Color color = pond
            ? new Color(.56f, .68f, .70f, .62f)
            : new Color(.35f, .35f, .33f, Range(rng, .58f, .82f));
        for (int i = 0; i < pieces.Count; i++)
        {
            Obstacle piece = pieces[i];
            GameObject marker = CreateMarker(pond ? "Pond" : "Rock", piece.Pos, color, piece.Radius * 2f, 2);
            marker.name = $"Formation_{kind}_{id}_{i}";
            if (pond)
            {
                SpriteRenderer sheen = Sprite(marker.transform, new Color(.9f, .94f, .93f, .24f), true, 3);
                sheen.transform.localScale = new Vector3(.52f, .16f, 1f);
                sheen.transform.localPosition = new Vector3(-.15f, .17f, -.02f);
            }
            DecorateObstacle(piece.Pos, piece.Radius, pond, rng);
            _obstacles.Add(piece);
        }
    }

    private void ScatterNaturalObstacles(System.Random rng)
    {
        int deadwoodWanted = 6 + rng.Next(5);
        int deadwoodPlaced = 0;
        for (int attempt = 0; attempt < 2400 && _obstacles.Count < 80; attempt++)
        {
            bool deadwood = deadwoodPlaced < deadwoodWanted;
            float radius = deadwood ? .7f : Range(rng, .6f, 1.3f);
            Vector2 pos = new Vector2(Range(rng, -WorldHalf + 1.5f, WorldHalf - 1.5f),
                Range(rng, -WorldHalf + 1.5f, WorldHalf - 1.5f));
            if (!IsMapObstacleSpotFree(pos, radius, 2f, 1f, null)) continue;
            if (IsNearZone(pos, radius + .2f)) continue;
            bool chestOverlap = false;
            for (int i = 0; i < _chests.Count; i++)
                if (Vector2.Distance(pos, _chests[i].Pos) < radius + .9f) { chestOverlap = true; break; }
            if (chestOverlap) continue;
            Color color = deadwood
                ? new Color(.18f, .17f, .15f, .90f)
                : new Color(.52f, .52f, .50f, Range(rng, .58f, .82f));
            GameObject marker = CreateMarker(deadwood ? "Deadwood" : "Rock", pos, color, radius * 2f, 2);
            marker.name = deadwood ? $"Deadwood_{deadwoodPlaced}" : $"ScatteredRock_{attempt}";
            if (deadwood)
            {
                DrawDeadwoodCross(pos);
                deadwoodPlaced++;
            }
            DecorateObstacle(pos, radius, deadwood, rng);
            _obstacles.Add(new Obstacle { Pos = pos, Radius = radius });
        }
    }

    private void DecorateObstacle(Vector2 position, float radius, bool pondOrDeadwood, System.Random rng)
    {
        Color edge = new Color(.08f, .08f, .075f, pondOrDeadwood ? .38f : .48f);
        DrawLandscapeRing(position, radius * .90f, edge, .045f, 3);
        if (pondOrDeadwood)
        {
            DrawLandscapeRing(position, radius * .57f, new Color(.98f, .98f, .97f, .34f), .028f, 3);
            SpriteRenderer mark = Sprite(_worldRoot.transform, new Color(.08f, .08f, .075f, .22f), true, 4);
            mark.transform.position = new Vector3(position.x - radius * .25f, position.y + radius * .18f, -.04f);
            mark.transform.localScale = Vector3.one * radius * .22f;
            return;
        }
        Vector2 a = position + new Vector2(-radius * .42f, -radius * .58f);
        Vector2 b = position + new Vector2(radius * .16f, -radius * .10f);
        Vector2 c = position + new Vector2(radius * .52f, radius * .42f);
        AddLandscapeStroke(new[]
        {
            new Vector3(a.x, a.y, -.04f), new Vector3(b.x, b.y, -.04f), new Vector3(c.x, c.y, -.04f),
        }, new Color(.08f, .08f, .075f, .34f), .035f, 3);
        if (rng.NextDouble() > .45)
        {
            SpriteRenderer fleck = Sprite(_worldRoot.transform, new Color(.08f, .08f, .075f, .24f), true, 3);
            fleck.transform.position = new Vector3(position.x + Range(rng, -.35f, .35f) * radius,
                position.y + Range(rng, -.35f, .35f) * radius, -.04f);
            fleck.transform.localScale = Vector3.one * radius * .12f;
        }
    }

    private bool IsMapObstacleSpotFree(Vector2 pos, float radius, float globalGap,
        float localGap, List<Obstacle> local)
    {
        if (Mathf.Abs(pos.x) > WorldHalf - 1.5f || Mathf.Abs(pos.y) > WorldHalf - 1.5f) return false;
        if (pos.magnitude < 5f + radius) return false;
        for (int i = 0; i < _obstacles.Count; i++)
        {
            Obstacle other = _obstacles[i];
            if (Vector2.Distance(pos, other.Pos) < radius + other.Radius + globalGap) return false;
        }
        if (local == null) return true;
        for (int i = 0; i < local.Count; i++)
            if (Vector2.Distance(pos, local[i].Pos) < radius + local[i].Radius + localGap) return false;
        return true;
    }

    private bool IsNearZone(Vector2 position, float pad)
    {
        for (int i = 0; i < _zones.Count; i++)
        {
            ZoneRuntime zone = _zones[i];
            if (zone.Kind != ZoneKind.Wind)
            {
                if (Vector2.Distance(position, zone.Pos) <= zone.Radius + pad) return true;
                continue;
            }
            Vector2 local = position - zone.Pos;
            float along = Vector2.Dot(local, zone.WindDir);
            float across = Mathf.Abs(Vector2.Dot(local, new Vector2(-zone.WindDir.y, zone.WindDir.x)));
            if (Mathf.Abs(along) <= zone.Length * .5f + pad && across <= zone.Radius + pad) return true;
        }
        return false;
    }

    private void DrawDeadwoodCross(Vector2 position)
    {
        LineRenderer slash = Line(_worldRoot.transform, new Color(.08f, .08f, .07f, .72f), .045f, 3);
        slash.positionCount = 2;
        slash.SetPositions(new[]
        {
            new Vector3(position.x - .34f, position.y - .27f, -.03f),
            new Vector3(position.x + .34f, position.y + .27f, -.03f),
        });
        LineRenderer cross = Line(_worldRoot.transform, new Color(.08f, .08f, .07f, .55f), .035f, 3);
        cross.positionCount = 2;
        cross.SetPositions(new[]
        {
            new Vector3(position.x - .25f, position.y + .25f, -.03f),
            new Vector3(position.x + .25f, position.y - .25f, -.03f),
        });
    }

    private void ClearWorld()
    {
        ClearFeedback();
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
        // Godot PlaneField 的原始配额：泥地 3~5、灵泉 2、荆棘 3~5、疾风带 1~2。
        // 区域先于散点障碍生成，并且互相留出间距，保证每一类地图玩法都能稳定出现。
        AddZonesOfKind(ZoneKind.Mud, 3 + rng.Next(3), rng);
        AddZonesOfKind(ZoneKind.Spring, 2, rng);
        AddZonesOfKind(ZoneKind.Thorns, 3 + rng.Next(3), rng);
        AddZonesOfKind(ZoneKind.Wind, 1 + rng.Next(2), rng);
    }

    private void AddZonesOfKind(ZoneKind kind, int wanted, System.Random rng)
    {
        int placed = 0;
        for (int attempt = 0; attempt < 600 && placed < wanted; attempt++)
        {
            Vector2 pos = Vector2.zero;
            bool found = false;
            bool wind = kind == ZoneKind.Wind;
            float radius = kind switch
            {
                ZoneKind.Mud => Range(rng, 2f, 3.5f),
                ZoneKind.Spring => 1.5f,
                ZoneKind.Thorns => Range(rng, 1.2f, 2f),
                _ => 1.25f,
            };
            float length = wind ? Range(rng, 8f, 12f) : 0f;
            float angle = wind ? Range(rng, 0f, Mathf.PI * 2f) : 0f;
            float extent = radius + length * .5f;
            float limit = WorldHalf - 1.5f - extent;
            for (int sample = 0; sample < 80; sample++)
            {
                Vector2 candidate = new Vector2(Range(rng, -limit, limit), Range(rng, -limit, limit));
                if (candidate.magnitude < 5f + extent + .5f) continue;
                if (!IsSpawnSpotFree(candidate, extent + .4f)) continue;
                if (ZoneTooClose(candidate, radius, length, .5f)) continue;
                pos = candidate;
                found = true;
                break;
            }
            if (!found) continue;
            Color color = kind switch
            {
                ZoneKind.Mud => new Color(.22f, .22f, .20f, .30f),
                ZoneKind.Spring => new Color(.68f, .74f, .74f, .34f),
                ZoneKind.Thorns => new Color(.16f, .16f, .15f, .30f),
                _ => new Color(.42f, .46f, .48f, .22f),
            };
            SpriteRenderer visual = Sprite(_worldRoot.transform, color, !wind, -1);
            visual.name = $"Zone_{kind}_{placed}";
            visual.transform.position = new Vector3(pos.x, pos.y, .15f);
            visual.transform.localScale = wind
                ? new Vector3(length, radius * 2f, 1f)
                : Vector3.one * radius * 2f;
            if (wind) visual.transform.rotation = Quaternion.Euler(0f, 0f, angle * Mathf.Rad2Deg);
            AddZoneDetails(visual.transform, kind, radius, length);
            _zones.Add(new ZoneRuntime
            {
                Kind = kind, Pos = pos, Radius = radius, Length = length,
                WindDir = wind ? new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) : Vector2.zero,
                Tick = 0f, Object = visual.gameObject,
            });
            placed++;
        }
    }

    private bool ZoneTooClose(Vector2 candidate, float radius, float length, float gap)
    {
        float extent = radius + length * .5f;
        for (int i = 0; i < _zones.Count; i++)
        {
            ZoneRuntime other = _zones[i];
            float otherExtent = other.Radius + other.Length * .5f;
            if (Vector2.Distance(candidate, other.Pos) < extent + otherExtent + gap) return true;
        }
        return false;
    }

    private void AddZoneDetails(Transform parent, ZoneKind kind, float radius, float length)
    {
        if (kind == ZoneKind.Spring)
        {
            SpriteRenderer ripple = Sprite(parent, new Color(.94f, .97f, .96f, .48f), false, 1);
            ripple.transform.localScale = new Vector3(.78f, .18f, 1f);
            ripple.transform.localPosition = new Vector3(0f, .14f, -.02f);
            return;
        }
        if (kind == ZoneKind.Thorns)
        {
            for (int i = 0; i < 4; i++)
            {
                float angle = Mathf.PI * .5f * i;
                SpriteRenderer thorn = Sprite(parent, new Color(.08f, .08f, .07f, .72f), false, 1);
                thorn.transform.localScale = new Vector3(.08f, radius * .72f, 1f);
                thorn.transform.localPosition = new Vector3(Mathf.Cos(angle) * radius * .33f,
                    Mathf.Sin(angle) * radius * .33f, -.02f);
                thorn.transform.rotation = Quaternion.Euler(0f, 0f, angle * Mathf.Rad2Deg);
            }
            return;
        }
        if (kind == ZoneKind.Wind)
        {
            for (int i = -1; i <= 1; i++)
            {
                SpriteRenderer stroke = Sprite(parent, new Color(.86f, .88f, .88f, .22f), false, 1);
                stroke.transform.localScale = new Vector3(length * .34f, .035f, 1f);
                stroke.transform.localPosition = new Vector3(-length * .16f, i * radius * .5f, -.02f);
            }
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
                if (ZoneTooClose(candidate, .7f, 0f, .25f)) continue;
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
