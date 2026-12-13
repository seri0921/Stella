using UnityEngine;
using UnityEngine.UI;

internal sealed class HandCursorView
{
    private readonly RawImage _right;
    private readonly RawImage _left;

    private readonly GameObject _root;

    public HandCursorView()
    {
        _root = new GameObject("Hand Cursors", typeof(RectTransform), typeof(Canvas));
        var canvas = _root.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        // 操作ガイドより手前、スタート画面の暗転より奥。
        canvas.sortingOrder = 100;
        _right = CreateHand(_root.transform, "Right Hand");
        _left = CreateHand(_root.transform, "Left Hand");
        _left.uvRect = new Rect(1f, 0f, -1f, 1f);
    }

    private static RawImage CreateHand(Transform parent, string name)
    {
        var hand = new GameObject(name, typeof(RectTransform), typeof(RawImage));
        hand.transform.SetParent(parent, false);
        var image = hand.GetComponent<RawImage>();
        image.raycastTarget = false;
        image.enabled = false;
        return image;
    }

    public void Draw(Texture2D frame, Vector2? right, Vector2? left, float size)
    {
        DrawHand(_right, frame, right, size);
        DrawHand(_left, frame, left, size);
    }

    private static void DrawHand(RawImage image, Texture2D frame, Vector2? position, float size)
    {
        image.enabled = position.HasValue;
        if (!position.HasValue) return;

        image.texture = frame;
        image.rectTransform.position = position.Value;
        image.rectTransform.sizeDelta = Vector2.one * size;
    }

    public void Hide()
    {
        if (_root) _right.enabled = _left.enabled = false;
    }

    public void Destroy() => Object.Destroy(_root);
}
