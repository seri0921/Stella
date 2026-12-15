using System.Collections;
using UnityEngine;

[RequireComponent(typeof(Collider))]
public class TrashObject : MonoBehaviour
{
    [Header("消去演出の設定")]
    [SerializeField, Min(0f)] private float cleanAnimDuration = 0.2f;
    [SerializeField, Range(0f, 1f)] private float suctionLeft = 0.15f;
    [SerializeField, Range(0f, 1f)] private float suctionRight = 0.85f;
    [SerializeField, Range(0f, 1f)] private float suctionHeight = 0.9f;

    [Header("ワープ後の自動消去（秒）")]
    [SerializeField, Min(0f)] private float autoDisposeDelay = 2f;

    private bool isCleaned = false;
    private bool isRegistered = false;
    private bool isDisposed = false;
    private Vector3 initialScale;
    private CollisionDetectionMode? _dropCollisionMode;

    private void Start()
    {
        var game = IngameGameManager.Instance;
        if (game == null || isRegistered) return;

        if (game.UsesCleaningSpawner)
        {
            // 食べ終わる演出が動画開始後に完了する場合もある。
            if (game.CurrentPhase != IngameGameManager.GamePhase.EatingSnucks)
                Destroy(gameObject);
            return;
        }

        Register();
    }

    internal void PrepareForCleaning()
    {
        if (TryGetComponent(out Rigidbody body))
        {
            // 落下用の Continuous はキネマティック状態では使用できない。
            _dropCollisionMode = body.collisionDetectionMode;
            body.collisionDetectionMode = CollisionDetectionMode.Discrete;
            body.isKinematic = true;
        }
        Register();
    }

    private void Register()
    {
        IngameGameManager.Instance.RegisterTrash();
        isRegistered = true;
    }

    private void OnDestroy()
    {
        Unregister();
    }

    /// <summary>
    /// GameManagerからゴミの登録を解除します。
    /// </summary>
    private void Unregister()
    {
        if (isRegistered && IngameGameManager.Instance != null)
        {
            IngameGameManager.Instance.UnregisterTrash();
            isRegistered = false;
        }
    }

    /// <summary>
    /// ゴミを掃除（スワイプ）する処理。
    /// </summary>
    public void Clean()
    {
        if (isCleaned) return;
        isCleaned = true;

        StartCoroutine(CleanRoutine());
    }

    private IEnumerator CleanRoutine()
    {
        float cleanStartedAt = Time.time;
        Vector3 cleanStartPosition = transform.position;
        var manager = TrashWarpManager.Instance;
        var gate = manager ? manager.ActiveGate : null;
        Vector3 suctionTarget = gate ? gate.Target : GetSuctionTarget(cleanStartPosition);
        float duration = gate ? gate.Duration : cleanAnimDuration;
        Quaternion startRotation = transform.rotation;
        float phase = Mathf.Atan2(cleanStartPosition.y - suctionTarget.y, cleanStartPosition.x - suctionTarget.x);
        if (gate) gate.BeginSuction();
        initialScale = transform.localScale;
        float elapsedTime = 0f;

        // 重複判定を防ぐためにコライダーを即座に無効化
        Collider col = GetComponent<Collider>();
        if (col != null)
        {
            col.enabled = false;
        }

        Rigidbody rb = GetComponent<Rigidbody>();
        if (rb != null)
        {
            rb.isKinematic = true;
        }

        while (elapsedTime < duration)
        {
            yield return null;
            elapsedTime = Time.time - cleanStartedAt;
            if (gate)
            {
                if (!gate.IsOpen)
                {
                    Destroy(gameObject);
                    yield break;
                }

                var motion = gate.Sample(elapsedTime, phase);
                transform.position = Vector3.Lerp(cleanStartPosition, suctionTarget, motion.progress)
                    + new Vector3(motion.x, motion.y, 0f);
                transform.rotation = Quaternion.AngleAxis(motion.rotation, Vector3.forward) * startRotation;
                transform.localScale = initialScale * motion.scale;
            }
            else
            {
                float progress = Mathf.Clamp01(elapsedTime / duration);
                transform.position = Vector3.Lerp(cleanStartPosition, suctionTarget, progress * progress);
                transform.localScale = initialScale * (1f - progress * progress);
            }
        }

        transform.position = suctionTarget;
        transform.localScale = Vector3.zero;

        // ワープ管理が設定されている場合は、ゴミ箱の上へ移動させます。
        // 未設定の場合は従来どおり破棄します。
        if (TrashWarpManager.Instance != null &&
            TrashWarpManager.Instance.TryWarpTrash(this, cleanStartedAt, cleanStartPosition))
        {
            yield break;
        }

        Destroy(gameObject);
    }

    private Vector3 GetSuctionTarget(Vector3 startPosition)
    {
        Camera camera = Camera.main;
        if (camera == null)
        {
            Debug.LogWarning("吸い込み演出に使う MainCamera が見つかりません。", this);
            return startPosition;
        }

        Vector3 viewportPosition = camera.WorldToViewportPoint(startPosition);
        float left = Mathf.Min(suctionLeft, suctionRight);
        float right = Mathf.Max(suctionLeft, suctionRight);
        viewportPosition.x = Mathf.Clamp(viewportPosition.x, left, right);
        viewportPosition.y = suctionHeight;
        return camera.ViewportToWorldPoint(viewportPosition);
    }

    /// <summary>
    /// ワープ後のゴミを表示し、落下できる状態へ戻します。
    /// </summary>
    public void BeginBinDrop()
    {
        if (!isCleaned || isDisposed) return;

        transform.localScale = initialScale;

        Collider col = GetComponent<Collider>();
        if (col != null)
        {
            col.enabled = true;
        }

        Rigidbody rb = GetComponent<Rigidbody>();
        if (rb != null)
        {
            rb.isKinematic = false;
            if (_dropCollisionMode.HasValue)
                rb.collisionDetectionMode = _dropCollisionMode.Value;
            rb.velocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
            rb.useGravity = true;
        }

        Invoke(nameof(DisposeInTrashBin), autoDisposeDelay);
    }

    /// <summary>
    /// ゴミ箱への接触時またはワープ後の時間経過でゴミを消去し、GameManagerから登録解除します。
    /// </summary>
    public void DisposeInTrashBin()
    {
        if (!isCleaned || isDisposed) return;
        isDisposed = true;

        Collider col = GetComponent<Collider>();
        if (col != null)
        {
            col.enabled = false;
        }

        Unregister();
        Destroy(gameObject);
    }

    // デバッグ用：マウスでなぞる（ホバー）またはクリックで消去
    private void OnMouseEnter()
    {
        // マウスがドラッグ（長押し）された状態でホバーした時に消去する（スワイプのエミュレーション）
        if (Input.GetMouseButton(0))
        {
            TryCleanDebug();
        }
    }

    private void OnMouseDown()
    {
        // 単純クリックでも消去可能にしておく
        TryCleanDebug();
    }

    private void TryCleanDebug()
    {
        if (IngameGameManager.Instance != null && IngameGameManager.Instance.CurrentPhase == IngameGameManager.GamePhase.CleaningTrash)
        {
            Clean();
        }
    }
}
