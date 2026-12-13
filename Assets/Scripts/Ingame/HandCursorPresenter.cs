using UnityEngine;

public sealed class HandCursorPresenter : MonoBehaviour
{
    [SerializeField] private Texture2D[] _frames;
    [SerializeField, Min(1f)] private float _framesPerSecond = 10f;
    [SerializeField, Min(1f)] private float _size = 150f;
    [SerializeField] private Vector2 _offset;

    private HandCursorView _view;
    private Vector2? _right;
    private Vector2? _left;
    private bool? _previousVisibility;

    private void Awake()
    {
        if (_frames == null || _frames.Length == 0 || System.Array.Exists(_frames, frame => !frame))
        {
            Debug.LogError("手カーソルの連番画像が未設定です。", this);
            enabled = false;
            return;
        }

        _view = new HandCursorView();
    }

    public void ShowMouse(Camera camera)
    {
        if (camera && camera.pixelRect.Contains(Input.mousePosition))
            _right = Input.mousePosition;
    }

    public void ShowHands(Camera camera, Vector3 right, Vector3 left)
    {
        if (!camera) return;
        _right = Project(camera, right);
        _left = Project(camera, left);
    }

    private static Vector2? Project(Camera camera, Vector3 hand)
    {
        if (hand.sqrMagnitude < 0.001f) return null;

        Vector3 point = camera.WorldToScreenPoint(hand);
        if (point.z < camera.nearClipPlane || point.z > camera.farClipPlane ||
            !camera.pixelRect.Contains(point)) return null;

        return (Vector2)point;
    }

    private void LateUpdate()
    {
        if (Application.isFocused && (_right.HasValue || _left.HasValue))
        {
            _previousVisibility ??= Cursor.visible;
            Cursor.visible = false;
            int index = (int)(Time.unscaledTime * _framesPerSecond) % _frames.Length;
            _view.Draw(_frames[index], _right + _offset, _left + _offset, _size);
        }
        else
        {
            Hide();
        }

        // 操作対象外のフェーズでは入力側から座標が届かない。
        _right = _left = null;
    }

    private void OnDestroy() => _view?.Destroy();

    private void OnDisable()
    {
        _right = _left = null;
        Hide();
    }

    private void Hide()
    {
        _view?.Hide();
        if (!_previousVisibility.HasValue) return;
        Cursor.visible = _previousVisibility.Value;
        _previousVisibility = null;
    }
}
