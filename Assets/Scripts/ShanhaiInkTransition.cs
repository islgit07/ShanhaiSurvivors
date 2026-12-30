using System;
using System.IO;
using UnityEngine;
using UnityEngine.Video;

/// <summary>短水墨擦拭层。每次界面切换只播放 1.15 秒片段，不遮住局内战斗。</summary>
[DefaultExecutionOrder(-900)]
public sealed class ShanhaiInkTransition : MonoBehaviour
{
    private static ShanhaiInkTransition _instance;
    private VideoPlayer _player;
    private RenderTexture _texture;
    private bool _visible;
    private float _startedAt;

    public static void Play(string clipFile)
    {
        Ensure();
        _instance.PlayClip(clipFile);
    }

    private static void Ensure()
    {
        if (_instance != null) return;
        GameObject root = new GameObject("InkUiTransition");
        _instance = root.AddComponent<ShanhaiInkTransition>();
        DontDestroyOnLoad(root);
    }

    private void Awake()
    {
        _texture = new RenderTexture(1920, 1080, 0, RenderTextureFormat.ARGB32)
        {
            name = "InkUiTransitionTexture",
            filterMode = FilterMode.Bilinear,
        };
        _player = gameObject.AddComponent<VideoPlayer>();
        _player.playOnAwake = false;
        _player.isLooping = false;
        _player.renderMode = VideoRenderMode.RenderTexture;
        _player.targetTexture = _texture;
        _player.audioOutputMode = VideoAudioOutputMode.None;
        _player.prepareCompleted += OnPrepared;
        _player.loopPointReached += OnFinished;
        _player.errorReceived += OnError;
    }

    private void PlayClip(string clipFile)
    {
        string path = Path.Combine(Application.streamingAssetsPath, "Video", clipFile);
        if (!File.Exists(path)) return;
        _visible = true;
        _startedAt = -1f;
        _player.Stop();
        _player.url = path;
        try { _player.Prepare(); }
        catch (Exception) { _visible = false; }
    }

    private void Update()
    {
        if (!_visible) return;
        if (_startedAt > 0f && Time.unscaledTime - _startedAt > 1.28f)
        {
            _visible = false;
            _player.Stop();
        }
    }

    private void OnPrepared(VideoPlayer source)
    {
        _startedAt = Time.unscaledTime;
        source.Play();
    }

    private void OnFinished(VideoPlayer source)
    {
        _visible = false;
    }

    private void OnError(VideoPlayer source, string message)
    {
        _visible = false;
        Debug.LogWarning($"[SHANHAI-TRANSITION] 水墨转场不可用：{message}");
    }

    private void OnGUI()
    {
        if (!_visible || _texture == null || !_player.isPrepared) return;
        int oldDepth = GUI.depth;
        Color oldColor = GUI.color;
        // Lower depth draws above the app's normal IMGUI panels for the wipe.
        GUI.depth = -100;
        GUI.color = Color.white;
        GUI.DrawTexture(new Rect(0f, 0f, Screen.width, Screen.height), _texture, ScaleMode.ScaleAndCrop, true);
        GUI.color = oldColor;
        GUI.depth = oldDepth;
    }

    private void OnDestroy()
    {
        if (_texture != null) _texture.Release();
        if (_instance == this) _instance = null;
    }
}
