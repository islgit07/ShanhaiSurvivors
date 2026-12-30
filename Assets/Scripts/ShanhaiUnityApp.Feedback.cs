using System.Collections.Generic;
using UnityEngine;

public sealed partial class ShanhaiUnityApp
{
    private sealed class FeedbackRuntime
    {
        public float Time;
        public float Duration;
        public float Scale;
        public Color Color;
        public SpriteRenderer Renderer;
    }

    private readonly List<FeedbackRuntime> _feedback = new List<FeedbackRuntime>();

    private void SpawnFeedback(Vector2 position, Color color, float scale = .28f, float duration = .22f)
    {
        if (_worldRoot == null) return;
        SpriteRenderer renderer = Sprite(_worldRoot.transform, color, true, 12);
        renderer.transform.position = new Vector3(position.x, position.y, -.1f);
        renderer.transform.localScale = Vector3.one * scale;
        _feedback.Add(new FeedbackRuntime
        {
            Duration = duration,
            Scale = scale,
            Color = color,
            Renderer = renderer,
        });
    }

    private void UpdateFeedback(float dt)
    {
        for (int i = _feedback.Count - 1; i >= 0; i--)
        {
            FeedbackRuntime fx = _feedback[i];
            fx.Time += dt;
            float t = Mathf.Clamp01(fx.Time / Mathf.Max(.01f, fx.Duration));
            if (fx.Renderer != null)
            {
                fx.Renderer.transform.localScale = Vector3.one * (fx.Scale * (1f + 2.2f * t));
                Color color = fx.Color;
                color.a *= 1f - t;
                fx.Renderer.color = color;
            }
            if (fx.Time < fx.Duration) continue;
            if (fx.Renderer != null) Destroy(fx.Renderer.gameObject);
            _feedback.RemoveAt(i);
        }
    }

    private void ClearFeedback()
    {
        for (int i = 0; i < _feedback.Count; i++)
            if (_feedback[i].Renderer != null) Destroy(_feedback[i].Renderer.gameObject);
        _feedback.Clear();
    }
}
