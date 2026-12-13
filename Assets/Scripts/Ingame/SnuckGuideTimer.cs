internal sealed class SnuckGuideTimer
{
    private float? _idleStart;

    public void Reset() => _idleStart = null;

    // 負の値は表示開始までの待機中、または対象フェーズ外を表す。
    public float GetPlaybackTime(bool eating, float now, float idleSeconds)
    {
        if (!eating)
        {
            Reset();
            return -1f;
        }

        _idleStart ??= now;
        return now - _idleStart.Value - idleSeconds;
    }
}
