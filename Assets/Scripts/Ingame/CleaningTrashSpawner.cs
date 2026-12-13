using UnityEngine;

public sealed class CleaningTrashSpawner : MonoBehaviour
{
    [SerializeField] private Camera _mainCamera;
    [SerializeField] private GameObject _monster;
    [SerializeField] private TrashObject[] _trashPrefabs;
    [SerializeField, Min(1)] private int _trashCount = 30;

    [Header("配置範囲（ワールド座標）")]
    [SerializeField] private float _spawnCenterX;
    [SerializeField] private float _spawnCenterY = 0.85f;
    [SerializeField] private float _spawnZ;
    [SerializeField, Min(0.01f)] private float _spawnWidth = 2.8f;
    [SerializeField, Min(0.01f)] private float _spawnHeight = 0.5f;
    [SerializeField, Min(0.01f)] private float _spacing = 0.15f;
    [SerializeField, Range(0f, 0.45f)] private float _screenMargin = 0.05f;

    private Vector3 Center => new Vector3(_spawnCenterX, _spawnCenterY, _spawnZ);

    internal void Spawn()
    {
        if (!_mainCamera || !_monster || _trashPrefabs == null ||
            _trashPrefabs.Length == 0 || System.Array.Exists(_trashPrefabs, prefab => !prefab))
        {
            Debug.LogError("掃除用のカメラ、モンスター、ごみPrefabを設定してください。", this);
            return;
        }

        if (!TryGetSpawnArea(out Rect area))
        {
            Debug.LogError("掃除用ごみの配置範囲をカメラ内かつモンスターの手前に設定してください。", this);
            return;
        }

        var positions = CleaningTrashLayout.Generate(_trashCount, area.width, area.height, _spacing, Random.Range);
        foreach (var offset in positions)
        {
            var position = new Vector3(area.center.x + offset.x, area.center.y + offset.y, _spawnZ);
            var prefab = _trashPrefabs[Random.Range(0, _trashPrefabs.Length)];
            var trash = Instantiate(prefab, position, prefab.transform.rotation);
            trash.PrepareForCleaning();
        }
    }

    private bool TryGetSpawnArea(out Rect area)
    {
        area = default;
        float depth = _mainCamera.WorldToViewportPoint(Center).z;
        float monsterDepth = _mainCamera.WorldToViewportPoint(_monster.transform.position).z;
        if (depth <= _mainCamera.nearClipPlane || depth >= _mainCamera.farClipPlane ||
            depth >= monsterDepth) return false;

        // Ingameのカメラは-Zを向くため、画面の左右とワールドXの大小が逆になる。
        // 手前側の角まで余白に収めるため、中心からの最大寸法を差し引く。
        Vector3 padding = GetTrashPadding();
        depth -= padding.z;
        if (depth <= _mainCamera.nearClipPlane) return false;
        Vector3 first = _mainCamera.ViewportToWorldPoint(new Vector3(_screenMargin, _screenMargin, depth));
        Vector3 last = _mainCamera.ViewportToWorldPoint(new Vector3(1f - _screenMargin, 1f - _screenMargin, depth));
        var halfSize = new Vector3(_spawnWidth, _spawnHeight, 0f) * 0.5f;
        Vector3 min = Vector3.Max(Center - halfSize, Vector3.Min(first, last) + padding);
        Vector3 max = Vector3.Min(Center + halfSize, Vector3.Max(first, last) - padding);
        area = Rect.MinMaxRect(min.x, min.y, max.x, max.y);
        return area.width > 0f && area.height > 0f;
    }

    private Vector3 GetTrashPadding()
    {
        Vector3 padding = Vector3.zero;
        foreach (var prefab in _trashPrefabs)
        {
            if (!prefab || !prefab.TryGetComponent(out BoxCollider box)) continue;
            var half = box.size * 0.5f;
            for (int i = 0; i < 8; i++)
            {
                var corner = new Vector3((i & 1) == 0 ? half.x : -half.x,
                    (i & 2) == 0 ? half.y : -half.y, (i & 4) == 0 ? half.z : -half.z);
                Vector3 offset = box.transform.TransformVector(box.center + corner);
                padding = Vector3.Max(padding, Vector3.Max(offset, -offset));
            }
        }
        return padding;
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        DrawPile(Center, _spawnWidth, _spawnHeight);
        if (!_mainCamera || !_monster || _trashPrefabs == null || !TryGetSpawnArea(out Rect area)) return;

        Gizmos.color = Color.cyan;
        DrawPile(new Vector3(area.center.x, area.center.y, _spawnZ), area.width, area.height);
    }

    private static void DrawPile(Vector3 center, float width, float height)
    {
        Vector3 left = center + new Vector3(-width, -height, 0f) * 0.5f;
        Vector3 right = center + new Vector3(width, -height, 0f) * 0.5f;
        Vector3 peak = center + Vector3.up * (height * 0.5f);
        Gizmos.DrawLine(left, peak);
        Gizmos.DrawLine(peak, right);
        Gizmos.DrawLine(right, left);
    }
}
