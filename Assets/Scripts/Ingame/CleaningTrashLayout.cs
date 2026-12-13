using System;

internal static class CleaningTrashLayout
{
    internal static (float x, float y)[] Generate(int count, float width, float height,
        float spacing, Func<float, float, float> randomRange)
    {
        var positions = new (float x, float y)[count];
        for (int index = 0; index < count; index++)
        {
            float bestDistance = -1f;
            // 狭い範囲でも個数を維持し、間隔を確保できない場合は最も空いた候補を使う。
            for (int attempt = 0; attempt < 200; attempt++)
            {
                // 山頂を一つ確保し、残りは低い位置ほど候補を多くする。
                float level = index == 0
                    ? randomRange(0.85f, 1f)
                    : Math.Min(randomRange(0f, 1f), randomRange(0f, 1f));
                float halfWidth = width * 0.5f * (1f - level);
                float x = randomRange(-halfWidth, halfWidth);
                float y = height * (level - 0.5f);
                float nearest = float.PositiveInfinity;
                for (int i = 0; i < index; i++)
                {
                    float dx = x - positions[i].x;
                    // ごみの正面から見た形に合わせ、縦方向の間隔は横の約6割にする。
                    float dy = (y - positions[i].y) / 0.62f;
                    nearest = Math.Min(nearest, dx * dx + dy * dy);
                }

                if (nearest <= bestDistance) continue;
                bestDistance = nearest;
                positions[index] = (x, y);
                if (nearest >= spacing * spacing) break;
            }
        }
        return positions;
    }
}
