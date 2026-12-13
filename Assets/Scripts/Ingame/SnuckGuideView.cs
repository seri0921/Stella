using UnityEngine;
using UnityEngine.UI;

internal sealed class SnuckGuideView
{
    private readonly RectTransform _canvas;
    private readonly RawImage _image;

    public SnuckGuideView(RectTransform canvas)
    {
        _canvas = canvas;
        var guide = new GameObject("Snuck Hand Guide", typeof(RectTransform), typeof(RawImage));
        guide.layer = canvas.gameObject.layer;
        guide.transform.SetParent(canvas, false);
        _image = guide.GetComponent<RawImage>();
        _image.raycastTarget = false;
        Hide();
    }

    public void Show(Texture2D frame, Vector2 screenPosition, float width, Vector2 offset)
    {
        // Screen Space - Overlay の座標変換にはカメラを渡さない。
        RectTransformUtility.ScreenPointToLocalPointInRectangle(
            _canvas, screenPosition, null, out Vector2 localPosition);
        _image.rectTransform.localPosition = localPosition + offset;
        _image.rectTransform.sizeDelta = new Vector2(width, width * frame.height / frame.width);
        _image.texture = frame;
        _image.enabled = true;
    }

    public void Hide() => _image.enabled = false;
}
