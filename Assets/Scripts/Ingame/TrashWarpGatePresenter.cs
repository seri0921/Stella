using UnityEngine;

public sealed class TrashWarpGatePresenter : MonoBehaviour
{
    [SerializeField] private IngameGameManager _game;
    [SerializeField] private Camera _mainCamera;
    [SerializeField] private GameObject _gatePrefab;
    [SerializeField, Min(0.1f)] private float _gateChangeInterval = 5f;
    [SerializeField, Min(0.01f)] private float _gateScale = 1f;
    [SerializeField, Range(0f, 1f)] private float _spawnMinX = 0.15f;
    [SerializeField, Range(0f, 1f)] private float _spawnMaxX = 0.85f;
    [SerializeField, Range(0f, 1f)] private float _spawnMinY = 0.55f;
    [SerializeField, Range(0f, 1f)] private float _spawnMaxY = 0.85f;

    [Header("吸い込み")]
    [SerializeField, Min(0.01f)] private float _suctionDuration = 0.8f;
    [SerializeField, Min(0f)] private float _spiralRadius = 0.3f;
    [SerializeField, Min(0f)] private float _spiralTurns = 1.5f;
    [SerializeField] private float _rotationSpeed = 720f;

    private GameObject _gate;
    private float _nextMove;
    private float _lastSuctionStart = float.NegativeInfinity;

    internal bool IsOpen => _gate != null;
    internal Vector3 Target => _gate.transform.position;
    internal float Duration => _suctionDuration;

    private void OnEnable()
    {
        _game.OnPhaseChanged += HandlePhase;
        HandlePhase(_game.CurrentPhase);
    }

    private void OnDisable()
    {
        _game.OnPhaseChanged -= HandlePhase;
        Close();
    }

    private void HandlePhase(IngameGameManager.GamePhase phase)
    {
        if (phase != IngameGameManager.GamePhase.CleaningTrash)
        {
            Close();
            return;
        }

        if (IsOpen) return;
        _gate = Instantiate(_gatePrefab, Vector3.zero, _mainCamera.transform.rotation);
        _gate.transform.localScale *= _gateScale;
        MoveGate();
    }

    private void Close()
    {
        if (IsOpen) Destroy(_gate);
        _gate = null;
        _lastSuctionStart = float.NegativeInfinity;
    }

    private void LateUpdate()
    {
        if (IsOpen && Time.time >= _nextMove && Time.time - _lastSuctionStart >= _suctionDuration)
            MoveGate();
    }

    private void MoveGate()
    {
        // ごみと同じZ=0の面で、発光部分を含む表示範囲を確保する。
        var bounds = new Bounds(Target, Vector3.zero);
        foreach (var visual in _gate.GetComponentsInChildren<Renderer>())
            bounds.Encapsulate(visual.bounds);

        Vector3 center = _mainCamera.WorldToViewportPoint(Target);
        Vector3 edge = _mainCamera.WorldToViewportPoint(Target + bounds.extents);
        float marginX = Mathf.Abs(edge.x - center.x);
        float marginY = Mathf.Abs(edge.y - center.y);
        float minX = Mathf.Max(_spawnMinX, marginX);
        float maxX = Mathf.Min(_spawnMaxX, 1f - marginX);
        float minY = Mathf.Max(_spawnMinY, marginY);
        float maxY = Mathf.Min(_spawnMaxY, 1f - marginY);
        if (minX > maxX || minY > maxY)
        {
            Debug.LogError("ゲートのサイズと出現範囲を確認してください。", this);
            Close();
            return;
        }

        _gate.transform.position = _mainCamera.ViewportToWorldPoint(
            new Vector3(Random.Range(minX, maxX), Random.Range(minY, maxY), center.z));
        _nextMove = Time.time + _gateChangeInterval;
    }

    internal void BeginSuction()
    {
        // 最後の吸収が完了するフレームのLateUpdateまで移動を保留する。
        _lastSuctionStart = Time.time;
    }

    internal (float progress, float x, float y, float rotation, float scale) Sample(float elapsed, float phase)
    {
        return TrashSuctionMotion.Evaluate(elapsed, _suctionDuration, _spiralRadius,
            _spiralTurns, _rotationSpeed, phase);
    }
}
