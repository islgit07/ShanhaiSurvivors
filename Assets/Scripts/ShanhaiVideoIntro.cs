using System;
using System.IO;
using UnityEngine;
using UnityEngine.Video;

/// <summary>水墨开场背景。只播放一次，菜单 UI 在视频上方渐显，结束后保留最后一帧。</summary>
[DefaultExecutionOrder(-1000)]
public sealed class ShanhaiVideoIntro : MonoBehaviour
{
    private static ShanhaiVideoIntro _instance;
    private VideoPlayer _player;
    private RenderTexture _texture;
    private float _startedAt;
    private float _uiAlpha;
    private bool _ready;
    public static bool Visible { get; set; } = true;

    public static float UiAlpha => _instance == null ? 1f : _instance._uiAlpha;
    public static bool IsReady => _instance == null || _instance._ready;

    public static void Ensure()
    {
        if (_instance != null) return;
        var root = new GameObject("InkOpeningVideo");
        _instance = root.AddComponent<ShanhaiVideoIntro>();
        DontDestroyOnLoad(root);
    }

    public static void Replay()
    {
        Ensure();
        _instance.ReplayClip();
    }

    private void Awake()
    {
        _texture = new RenderTexture(1920, 1080, 0, RenderTextureFormat.ARGB32)
        {
            name = "InkOpeningVideoTexture",
            filterMode = FilterMode.Bilinear,
        };
        _player = gameObject.AddComponent<VideoPlayer>();
        _player.playOnAwake = false;
        _player.isLooping = false;
        _player.renderMode = VideoRenderMode.RenderTexture;
        _player.targetTexture = _texture;
        _player.audioOutputMode = VideoAudioOutputMode.None;
        _player.prepareCompleted += OnPrepared;
        _player.errorReceived += OnError;
        _player.loopPointReached += OnFinished;
        // Unity 6 Windows builds do not ship a Theora decoder. Keep the source
        // clips as MP4/H.264 so the same opening works in the editor and player.
        string path = Path.Combine(Application.streamingAssetsPath, "Video", "ink_opening.mp4");
        _player.url = path;
        _startedAt = Time.unscaledTime;
        try { _player.Prepare(); }
        catch (Exception) { _ready = true; }
    }

    private void Update()
    {
        // The menu is the video surface. Reveal the title as soon as playback
        // starts so the video remains a living background behind the UI.
        if (!_ready && _player == null) _ready = true;
        if (!_ready && !_player.isPrepared && Time.unscaledTime - _startedAt > 6f) _ready = true;
        _uiAlpha = Mathf.MoveTowards(_uiAlpha, _ready ? 1f : 0f, 1.8f * Time.unscaledDeltaTime);
    }

    private void OnPrepared(VideoPlayer source)
    {
        _startedAt = Time.unscaledTime;
        _ready = true;
        source.Play();
    }

    private void ReplayClip()
    {
        if (_player == null) return;
        _ready = false;
        _uiAlpha = 0f;
        _startedAt = Time.unscaledTime;
        _player.Stop();
        _player.time = 0f;
        try { _player.Prepare(); }
        catch (Exception) { _ready = true; }
    }

    private void OnFinished(VideoPlayer source) => _ready = true;

    private void OnError(VideoPlayer source, string message)
    {
        _ready = true;
        Debug.LogWarning($"[SHANHAI-VIDEO] 开场视频不可用，使用静态水墨背景：{message}");
    }

    private void OnGUI()
    {
        if (!Visible || _texture == null || !_player.isPrepared) return;
        int oldDepth = GUI.depth;
        Color oldColor = GUI.color;
        GUI.depth = 100;
        GUI.color = Color.white;
        GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), _texture, ScaleMode.ScaleAndCrop, true);
        GUI.color = oldColor;
        GUI.depth = oldDepth;
    }

    private void OnDestroy()
    {
        if (_texture != null) _texture.Release();
        if (_instance == this) _instance = null;
    }
}
