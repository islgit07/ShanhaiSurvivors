using System;
using System.Collections;
using System.Collections.Generic;
using Shanhai;
using UnityEngine;

/// <summary>
/// 山海幻灵 Unity 版入口。保留俯视幸存者核心循环，并开始接入 Godot v0.0023 的波次与灵兽规则。
/// UI 使用 Unity 内置 IMGUI 绘制，不依赖额外包或第三方插件。
/// </summary>
public sealed partial class ShanhaiUnityApp : MonoBehaviour
{
    private const string Version = "0.0023-unity.1";
    private static readonly Color Paper = new(0.985f, 0.985f, 0.975f, 1f);
    private static readonly Color Ink = new(0.08f, 0.08f, 0.075f, 1f);
    private static readonly Color SoftInk = new(0.16f, 0.16f, 0.15f, 1f);

    private enum Screen { Menu, SpiritSelect, Game, Settings, MetaGrowth, Library, Pause, Dialogue, Upgrade, Death, RunWon }
    private static ShanhaiUnityApp _instance;

    private readonly RunLevel _level = new RunLevel();
    private readonly RunRoster _roster = new RunRoster();
    private readonly System.Random _offerRng = new System.Random();
    private readonly List<MonsterRuntime> _monsters = new List<MonsterRuntime>();
    private readonly List<WarningRuntime> _warnings = new List<WarningRuntime>();
    private readonly List<SoulRuntime> _soulItems = new List<SoulRuntime>();
    private readonly List<CompanionRuntime> _companions = new List<CompanionRuntime>();
    private readonly List<ShotRuntime> _shots = new List<ShotRuntime>();
    private readonly List<HazardRuntime> _hazards = new List<HazardRuntime>();
    private readonly List<ChestRuntime> _chests = new List<ChestRuntime>();
    private readonly List<Obstacle> _obstacles = new List<Obstacle>();
    private readonly List<ZoneRuntime> _zones = new List<ZoneRuntime>();
    private readonly Dictionary<string, Sprite> _sprites = new Dictionary<string, Sprite>();
    private readonly Dictionary<string, Sprite> _formalSprites = new Dictionary<string, Sprite>();

    private NightDirector _director;
    private GameObject _worldRoot;
    private GameObject _player;
    private GameObject _campfire;
    private GameObject _campfireEmber;
    private GameObject _merchant;
    private Transform _monsterRoot;
    private int _worldSeed;
    private float _runSaveTimer;
    private Vector2 _merchantHome;
    private bool _merchantArriving;
    private float _settingsMaster = -1f;
    private float _settingsMusic = -1f;
    private float _settingsEffects = -1f;
    private Screen _screen = Screen.Menu;
    private Screen _lastScreen = Screen.Menu;
    private int _hp = ShanhaiRules.MasterMaxHp;
    private int _souls;
    private float _invulnTimer;
    private float _chillTimer;
    private float _chillRecovery;
    private float _poisonTimer;
    private float _poisonTick;
    private float _prayTime;
    private float _campfirePulse;
    private float _fadeAlpha;
    private float _fadeTarget;
    private float _fadeSpeed = 2f;
    private float _hurtFlash;
    private float _noticeTime;
    private string _notice = "";
    private float _deathRevealAt;
    private bool _campfireLit;
    private bool _running;
    private bool _playerDead;
    private bool _startingRun;
    private int _pendingOffers;
    private string[] _offerIds = Array.Empty<string>();
    private int _metaTab;
    private int _merchantDay;
    private bool[] _merchantPurchased = Array.Empty<bool>();

    private GUIStyle _titleStyle;
    private GUIStyle _headingStyle;
    private GUIStyle _bodyStyle;
    private GUIStyle _smallStyle;
    private GUIStyle _leftStyle;
    private GUIStyle _buttonStyle;
    private GUIStyle _boxStyle;
    private GUIStyle _panelStyle;

    private sealed class Obstacle
    {
        public Vector2 Pos;
        public float Radius;
    }

    private sealed class WarningRuntime
    {
        public int Kind;
        public int Hp;
        public float Time;
        public Vector2 Pos;
        public GameObject Object;
    }

    private sealed class MonsterRuntime
    {
        public int Kind;
        public Vector2 Pos;
        public int Hp;
        public int Armor;
        public bool Dead;
        public float BlindTimer;
        public float CharmTimer;
        public float AllyStrikeTimer;
        public float RangedCooldown;
        public float SpecialTimer;
        public float SpeedBuffTimer;
        public float SpeedBuffMul = 1f;
        public Vector2 LockedDirection;
        public int SpecialPhase;
        public bool FormalArt;
        public GameObject Object;
        public SpriteRenderer Renderer;
    }

    private sealed class CompanionRuntime
    {
        public int Key;
        public Vector2 Pos;
        public float AttackCooldown;
        public float MistCooldown;
        public GameObject Object;
        public SpriteRenderer Renderer;
    }

    private sealed class SoulRuntime
    {
        public Vector2 Pos;
        public int Value;
        public GameObject Object;
    }

    private sealed class ShotRuntime
    {
        public Vector2 Target;
        public float Time;
        public GameObject Object;
    }

    private sealed class HazardRuntime
    {
        public Vector2 Pos;
        public float Radius;
        public float Time;
        public float Tick;
        public GameObject Object;
    }

    private sealed class ChestRuntime
    {
        public Vector2 Pos;
        public bool Opened;
        public float Pulse;
        public GameObject Object;
        public SpriteRenderer Renderer;
    }

    private enum ZoneKind { Mud, Spring, Thorns, Wind }

    private sealed class ZoneRuntime
    {
        public ZoneKind Kind;
        public Vector2 Pos;
        public float Radius;
        public float Length;
        public Vector2 WindDir;
        public float Tick;
        public GameObject Object;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Bootstrap()
    {
        if (FindFirstObjectByType<ShanhaiUnityApp>() != null) return;
        _instance = new GameObject("ShanhaiUnityApp").AddComponent<ShanhaiUnityApp>();
    }

    private void Awake()
    {
        if (_instance != null && _instance != this)
        {
            Destroy(gameObject);
            return;
        }

        _instance = this;
        MetaProgress.Load();
        Application.targetFrameRate = 60;
        RenderSettings.fog = false;
        RenderSettings.skybox = null;
        RenderSettings.ambientIntensity = 0f;
        BuildCamera();
        ShanhaiVideoIntro.Ensure();
        BuildAudio();
        _director = new NightDirector(SpawnWarning);
        _director.NightStarted += OnNightStarted;
        _director.WaveStarted += OnWaveStarted;
        _director.WaveClearedEvent += OnWaveCleared;
        _director.DawnCame += OnDawnCame;
        _director.RunWonEvent += OnRunWon;
        ShowMainMenu();
#if DEVELOPMENT_BUILD || UNITY_EDITOR
        if (Array.IndexOf(Environment.GetCommandLineArgs(), "--migration-runtime-smoke") >= 0)
            StartCoroutine(RunMigrationRuntimeSmoke());
#endif
    }

    private void Update()
    {
        if (_screen != _lastScreen)
        {
            if (_screen == Screen.Menu && _lastScreen != Screen.Menu)
                ShanhaiVideoIntro.Replay();
            string transition = TransitionClipFor(_screen);
            if (!string.IsNullOrEmpty(transition)) ShanhaiInkTransition.Play(transition);
            _lastScreen = _screen;
        }
        ShanhaiVideoIntro.Visible = _screen == Screen.Menu;
        if (_worldRoot != null) UpdateFeedback(Time.unscaledDeltaTime);
        _fadeAlpha = Mathf.MoveTowards(_fadeAlpha, _fadeTarget, _fadeSpeed * Time.unscaledDeltaTime);
        if (_running && (_screen == Screen.Game || _screen == Screen.Pause || _screen == Screen.Dialogue))
        {
            _runSaveTimer -= Time.unscaledDeltaTime;
            if (_runSaveTimer <= 0f)
            {
                _runSaveTimer = 2f;
                SaveRunSnapshot();
            }
        }
        if (_screen == Screen.Game && _running)
        {
            if (Input.GetKeyDown(KeyCode.Escape))
            {
                TogglePause();
                return;
            }
            UpdateRun(Time.deltaTime);
        }
        else if (_screen == Screen.Pause && Input.GetKeyDown(KeyCode.Escape))
        {
            TogglePause();
        }
        else if (_screen == Screen.Dialogue && Input.GetKeyDown(KeyCode.Escape))
        {
            CloseDialogue();
        }
        else if (_screen == Screen.SpiritSelect && Input.GetKeyDown(KeyCode.Escape) && !_startingRun)
        {
            _screen = Screen.Menu;
        }
        else if (_screen == Screen.MetaGrowth && Input.GetKeyDown(KeyCode.Escape))
        {
            _screen = Screen.Menu;
        }
        else if (_screen == Screen.Library && Input.GetKeyDown(KeyCode.Escape))
        {
            _screen = Screen.Menu;
        }
    }

    private static string TransitionClipFor(Screen screen) => screen switch
    {
        Screen.SpiritSelect => "ink_transition_p2.mp4",
        Screen.Settings => "ink_transition_p4.mp4",
        Screen.MetaGrowth => "ink_transition_p7.mp4",
        Screen.Library => "ink_transition_p7.mp4",
        Screen.Dialogue => "ink_transition_p3.mp4",
        Screen.Upgrade => "ink_transition_p10.mp4",
        Screen.Pause => "ink_transition_p20.mp4",
        Screen.Death => "ink_transition_p10.mp4",
        Screen.RunWon => "ink_transition_p20.mp4",
        _ => "",
    };

    private void OnGUI()
    {
        EnsureStyles();
        GUI.matrix = Matrix4x4.TRS(Vector3.zero, Quaternion.identity,
            new Vector3(UnityEngine.Screen.width / 1280f, UnityEngine.Screen.height / 720f, 1f));
        if (_screen == Screen.Menu) DrawMenu();
        else if (_screen == Screen.Settings)
        {
            GUI.enabled = false;
            DrawMenu();
            GUI.enabled = true;
            DrawSettings();
        }
        else if (_screen == Screen.SpiritSelect) DrawSpiritSelect();
        else if (_screen == Screen.MetaGrowth) DrawMetaGrowth();
        else if (_screen == Screen.Library) DrawLibrary();
        else if (_screen == Screen.Game) DrawGameHud();
        else if (_screen == Screen.Pause) { DrawGameHud(); DrawPause(); }
        else if (_screen == Screen.Dialogue) { DrawGameHud(); DrawDialogue(); }
        else if (_screen == Screen.Upgrade) { DrawGameHud(); DrawUpgrade(); }
        else if (_screen == Screen.Death) { DrawGameHud(); DrawDeath(); }
        else if (_screen == Screen.RunWon) { DrawGameHud(); DrawVictory(); }

        if (_fadeAlpha > .001f)
        {
            DrawPanel(new Rect(0, 0, 1280, 720), new Color(.02f, .02f, .02f, _fadeAlpha));
        }
        GUI.matrix = Matrix4x4.identity;
    }

    private void EnsureStyles()
    {
        if (_titleStyle != null) return;
        _titleStyle = new GUIStyle(GUI.skin.label) { fontSize = 64, alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold };
        _headingStyle = new GUIStyle(GUI.skin.label) { fontSize = 30, alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold };
        _bodyStyle = new GUIStyle(GUI.skin.label) { fontSize = 18, alignment = TextAnchor.MiddleCenter, wordWrap = true };
        _smallStyle = new GUIStyle(GUI.skin.label) { fontSize = 14, alignment = TextAnchor.MiddleCenter, wordWrap = true };
        _leftStyle = new GUIStyle(GUI.skin.label) { fontSize = 15, alignment = TextAnchor.MiddleLeft, wordWrap = true };
        _buttonStyle = new GUIStyle(GUI.skin.button) { fontSize = 20, alignment = TextAnchor.MiddleCenter, padding = new RectOffset(16, 16, 8, 8) };
        _boxStyle = new GUIStyle(GUI.skin.box);
        _panelStyle = new GUIStyle(GUI.skin.box);
        _titleStyle.normal.textColor = Ink;
        _headingStyle.normal.textColor = Ink;
        _bodyStyle.normal.textColor = SoftInk;
        _smallStyle.normal.textColor = SoftInk;
        _leftStyle.normal.textColor = Ink;
        _buttonStyle.normal.textColor = Ink;
        _buttonStyle.hover.textColor = Color.white;
        _buttonStyle.active.textColor = Color.white;
        _buttonStyle.normal.background = MakeTexture(new Color(.90f, .90f, .88f, .98f));
        _buttonStyle.hover.background = MakeTexture(new Color(.28f, .28f, .27f, .98f));
        _buttonStyle.active.background = MakeTexture(Ink);
        _boxStyle.normal.background = MakeTexture(Color.clear);
        _panelStyle.normal.background = MakeTexture(new Color(.955f, .955f, .94f, .97f));
    }

    private Texture2D MakeTexture(Color color)
    {
        var texture = new Texture2D(1, 1) { hideFlags = HideFlags.HideAndDontSave };
        texture.SetPixel(0, 0, color);
        texture.Apply();
        return texture;
    }

    private bool InkButton(Rect rect, string text)
    {
        bool clicked = GUI.Button(rect, text, _buttonStyle);
        if (clicked) PlaySfx("tap", .55f);
        return clicked;
    }

    private IEnumerator BeginRun(string spiritId)
    {
        if (_startingRun) yield break;
        _startingRun = true;
        RunSave.Clear();
        _worldSeed = unchecked(Environment.TickCount * 31 + 20261229);
        Fade(1f, .35f);
        yield return new WaitForSecondsRealtime(.36f);
        _roster.SetFate(spiritId);
        ResetRunState();
        ResetMerchantStock();
        BuildWorld();
        SyncCompanions();
        _screen = Screen.Game;
        _running = true;
        _startingRun = false;
        Fade(0f, .7f);
    }

    private void ResetRunState()
    {
        _level.Reset();
        _hp = CurrentMaxHp();
        _souls = 0;
        _invulnTimer = 0f;
        _chillTimer = 0f;
        _chillRecovery = 0f;
        _poisonTimer = 0f;
        _poisonTick = 0f;
        _prayTime = 0f;
        _hurtFlash = 0f;
        _notice = "";
        _noticeTime = 0f;
        _pendingOffers = 0;
        _offerIds = Array.Empty<string>();
        _campfireLit = false;
        _playerDead = false;
        _running = false;
        _director.ResetToDay();
        _runSaveTimer = 2f;
    }

    private IEnumerator ReturnToMenu()
    {
        MetaProgress.AddSouls(_souls);
        RunSave.Clear();
        Fade(1f, .55f);
        yield return new WaitForSecondsRealtime(.6f);
        ClearWorld();
        _roster.Clear();
        _level.Reset();
        _hp = ShanhaiRules.MasterMaxHp;
        _souls = 0;
        _pendingOffers = 0;
        _offerIds = Array.Empty<string>();
        _campfireLit = false;
        _playerDead = false;
        _running = false;
        _notice = "";
        _screen = Screen.Menu;
        ResetCamera();
        Fade(0f, .7f);
    }

    private void TogglePause()
    {
        if (!_running) return;
        _screen = _screen == Screen.Pause ? Screen.Game : Screen.Pause;
        if (_screen == Screen.Pause) SaveRunSnapshot();
    }

    private void OpenDialogue()
    {
        if (!_running || _campfireLit || _screen != Screen.Game) return;
        _screen = Screen.Dialogue;
    }

    private void CloseDialogue()
    {
        if (_screen == Screen.Dialogue) _screen = Screen.Game;
    }

    private void ShowMainMenu()
    {
        _running = false;
        _screen = Screen.Menu;
        Fade(0f, .5f);
    }

    private void Fade(float alpha, float duration)
    {
        _fadeTarget = alpha;
        _fadeSpeed = 1f / Mathf.Max(.01f, duration);
    }

    private void ShowNotice(string text, float seconds = 2.4f)
    {
        _notice = text;
        _noticeTime = seconds;
    }
}
