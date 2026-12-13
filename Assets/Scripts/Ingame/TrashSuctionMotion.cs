using System;

internal static class TrashSuctionMotion
{
    internal static (float progress, float x, float y, float rotation, float scale) Evaluate(
        float elapsed, float duration, float radius, float turns, float rotationSpeed, float phase)
    {
        float t = Math.Min(1f, elapsed / duration);
        float progress = t * t;
        // 始点と終点で半径をゼロにし、途中だけ軌道を膨らませる。
        float distance = radius * 4f * t * (1f - t);
        double angle = phase + 2d * Math.PI * turns * t;
        return (progress, distance * (float)Math.Cos(angle), distance * (float)Math.Sin(angle),
            rotationSpeed * duration * t, 1f - progress);
    }
}
