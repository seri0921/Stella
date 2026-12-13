using UnityEngine;

[RequireComponent(typeof(Canvas))]
public sealed class SnuckGuidePresenter : MonoBehaviour
{
    [SerializeField] private SnuckSpawner _spawner;
    [SerializeField] private Camera _camera;
    [SerializeField, Min(0f)] private float _idleSeconds = 5f;
    [SerializeField] private Texture2D[] _frames;
    [SerializeField, Min(1f)] private float _framesPerSecond = 10f;
    [SerializeField, Min(1f)] private float _width = 180f;
    [SerializeField] private Vector2 _offset;

    private SnuckGuideView _view;
    private readonly SnuckGuideTimer _timer = new SnuckGuideTimer();

    private void Awake()
    {
        if (!_spawner || !_camera || _frames == null || _frames.Length == 0 ||
            System.Array.Exists(_frames, frame => !frame))
        {
            Debug.LogError("手のガイドの参照または連番画像が未設定です。", this);
            enabled = false;
            return;
        }

        _view = new SnuckGuideView((RectTransform)transform);
    }

    private void OnEnable()
    {
        _spawner.SnuckEaten += ResetGuide;
        ResetGuide();
    }

    private void OnDisable()
    {
        if (_spawner) _spawner.SnuckEaten -= ResetGuide;
        _view?.Hide();
    }

    private void ResetGuide()
    {
        _timer.Reset();
        _view.Hide();
    }

    private void LateUpdate()
    {
        bool eating = IngameGameManager.Instance.CurrentPhase == IngameGameManager.GamePhase.EatingSnucks;
        float elapsed = _timer.GetPlaybackTime(eating, Time.time, _idleSeconds);
        if (elapsed >= 0f && TryFindTarget(out Vector2 position))
        {
            int index = (int)(elapsed * _framesPerSecond) % _frames.Length;
            _view.Show(_frames[index], position, _width, _offset);
        }
        else
        {
            _view.Hide();
        }
    }

    private bool TryFindTarget(out Vector2 position)
    {
        position = default;
        Rect screen = _camera.pixelRect;
        float nearest = float.PositiveInfinity;
        var snacks = _spawner.SpawnedSnucks;
        for (int i = 0; i < snacks.Count; i++)
        {
            var snack = snacks[i];
            if (!snack || !snack.isActiveAndEnabled || snack.IsEaten) continue;

            Vector3 point = _camera.WorldToScreenPoint(snack.transform.position);
            if (point.z < _camera.nearClipPlane || point.z > _camera.farClipPlane ||
                !screen.Contains(point)) continue;

            float distance = ((Vector2)point - screen.center).sqrMagnitude;
            if (distance >= nearest) continue;

            nearest = distance;
            position = point;
        }
        return nearest < float.PositiveInfinity;
    }
}
