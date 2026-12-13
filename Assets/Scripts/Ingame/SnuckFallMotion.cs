using System;

public sealed class SnuckFallMotion
{
    private readonly float _distance;
    private readonly float _duration;
    private readonly float _amplitude;
    private readonly float _period;
    private readonly float _phase;

    public SnuckFallMotion(float distance, float duration, float amplitude, float period, float phase)
    {
        if (duration <= 0f) throw new ArgumentOutOfRangeException(nameof(duration));
        if (period <= 0f) throw new ArgumentOutOfRangeException(nameof(period));
        _distance = distance;
        _duration = duration;
        _amplitude = amplitude;
        _period = period;
        _phase = phase;
    }

    public bool HasLanded(float elapsed) => _distance <= 0f || elapsed >= _duration;

    public float Drop(float elapsed) => _distance * Math.Min(1f, elapsed / _duration);

    public float Sway(float elapsed)
    {
        // 位相が異なっても出現位置から飛び移らないよう、最初の1/4周期で揺れを広げる。
        float strength = Math.Min(1f, 4f * elapsed / _period);
        return _amplitude * strength * (float)Math.Sin(2d * Math.PI * elapsed / _period + _phase);
    }
}
