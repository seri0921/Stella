using UnityEngine;

public class KinectInteractionManager : MonoBehaviour
{
    private struct SwipeTracker
    {
        public float cumulativeDistance;
        public Vector3 startPosition;

        public void Reset(Vector3 currentPosition)
        {
            cumulativeDistance = 0f;
            startPosition = currentPosition;
        }
    }

    [Header("Kinect 接続設定")]
    [SerializeField] private TrackerHandler trackerHandler;

    [Header("スワイプ判定設定")]
    [SerializeField] private float swipeSpeedThreshold = 1.2f; // スワイプ平均速度（m/s）
    [SerializeField] private float swipeDistanceThreshold = 0.12f; // 最低移動距離（m）
    [SerializeField, Min(1f)] private float _swipeRadiusPixels = 60f;
    private TrashObject[] _cleaningTargets;

    [Header("デバッグ用（マウス）設定")]
    [SerializeField] private bool enableMouseDebug = true;
    [SerializeField] private Camera mainCamera;
    [SerializeField] private HandCursorPresenter _handCursor;

    // 前フレームの手の状態
    private Vector3 prevRightHandPos;
    private Vector3 prevLeftHandPos;

    // スワイプトラッカー
    private SwipeTracker rightHandSwipeTracker;
    private SwipeTracker leftHandSwipeTracker;

    private RaycastHit[] _touchHits = new RaycastHit[16];
    private bool isFirstFrame = true;

    private void Start()
    {
        if (mainCamera == null)
        {
            mainCamera = Camera.main;
        }

        if (trackerHandler == null)
        {
            trackerHandler = FindObjectOfType<TrackerHandler>();
        }
    }

    private void Update()
    {
        if (IngameGameManager.Instance == null) return;

        IngameGameManager.GamePhase phase = IngameGameManager.Instance.CurrentPhase;

        // プレイ中（前半お菓子、後半ゴミ掃除）以外のフェーズではインタラクション処理をしない
        if (phase != IngameGameManager.GamePhase.EatingSnucks && phase != IngameGameManager.GamePhase.CleaningTrash)
        {
            isFirstFrame = true;
            return;
        }

        // --- 1. Kinectによる操作処理 ---
        bool hasKinectData = ProcessKinectInteractions(phase);

        // --- 2. Kinectデータが無い場合のデバッグ用マウス操作（オプション） ---
        if (!hasKinectData)
        {
            isFirstFrame = true;
            if (enableMouseDebug)
            {
                _handCursor?.ShowMouse(mainCamera);
                ProcessMouseDebugInteractions(phase);
            }
        }
    }

    /// <summary>
    /// Kinectのデータに基づいてインタラクションを処理します。
    /// トラッキングデータが存在して処理が行われた場合は true を返します。
    /// </summary>
    private bool ProcessKinectInteractions(IngameGameManager.GamePhase phase)
    {
        // TrackerHandlerがアタッチされていない、または有効な関節情報が得られない場合はスキップ
        if (trackerHandler == null ||
            !trackerHandler.TryGetHandPositions(out var rightHand, out var leftHand)) return false;

        _handCursor?.ShowHands(mainCamera, rightHand, leftHand);

        if (phase == IngameGameManager.GamePhase.EatingSnucks)
        {
            // 掃除開始時は、食事中の手の移動をスワイプに含めない。
            isFirstFrame = true;
            if (mainCamera != null && Time.deltaTime > 0f)
            {
                EatAtHandPosition(rightHand);
                EatAtHandPosition(leftHand);
            }
            return true;
        }

        if (isFirstFrame)
        {
            _cleaningTargets = FindObjectsOfType<TrashObject>();
            rightHandSwipeTracker.Reset(rightHand);
            leftHandSwipeTracker.Reset(leftHand);
            prevRightHandPos = rightHand;
            prevLeftHandPos = leftHand;
            isFirstFrame = false;
            return true;
        }

        float deltaTime = Time.deltaTime;
        if (deltaTime > 0f)
        {
            // 右手のスワイプ更新と判定
            UpdateSwipeTracking(rightHand, prevRightHandPos, ref rightHandSwipeTracker);
            ProcessSwipeInteraction(rightHand, ref rightHandSwipeTracker, deltaTime);

            // 左手のスワイプ更新と判定
            UpdateSwipeTracking(leftHand, prevLeftHandPos, ref leftHandSwipeTracker);
            ProcessSwipeInteraction(leftHand, ref leftHandSwipeTracker, deltaTime);
        }

        prevRightHandPos = rightHand;
        prevLeftHandPos = leftHand;
        return true;
    }

    private void EatAtHandPosition(Vector3 hand)
    {
        if (!TryGetHandRay(hand, out Ray ray)) return;

        // 手とお菓子の奥行きが違っても、画面上で重なるお菓子をすべて拾う。
        int count;
        while ((count = Physics.RaycastNonAlloc(ray, _touchHits, mainCamera.farClipPlane)) == _touchHits.Length)
        {
            System.Array.Resize(ref _touchHits, _touchHits.Length * 2);
        }

        for (int i = 0; i < count; i++)
        {
            if (_touchHits[i].collider.TryGetComponent(out SnuckObject snuck) && !snuck.IsEaten)
                snuck.Eat();
        }
    }

    private bool TryGetHandRay(Vector3 hand, out Ray ray)
    {
        ray = default;
        if (!TryProjectHand(hand, out Vector2 point)) return false;
        ray = mainCamera.ScreenPointToRay(point);
        return true;
    }

    private bool TryProjectHand(Vector3 hand, out Vector2 screenPosition)
    {
        screenPosition = default;
        if (hand.sqrMagnitude < 0.001f) return false;

        Vector3 point = mainCamera.WorldToScreenPoint(hand);
        if (point.z < mainCamera.nearClipPlane || point.z > mainCamera.farClipPlane ||
            !mainCamera.pixelRect.Contains(point)) return false;

        screenPosition = point;
        return true;
    }

    /// <summary>
    /// 手のスワイプ移動量を累積します。
    /// </summary>
    private void UpdateSwipeTracking(Vector3 currHandPos, Vector3 prevHandPos, ref SwipeTracker tracker)
    {
        float distance = Vector3.Distance(currHandPos, prevHandPos);
        
        // 動きが検知されている場合は累積
        if (distance > 0.01f)
        {
            tracker.cumulativeDistance += distance;
        }
        else
        {
            // 動いていない場合は開始地点をリセット
            tracker.Reset(currHandPos);
        }
    }

    /// <summary>
    /// 手の移動がスワイプ速度と距離を満たしている場合、その軌道上のゴミを消去します。
    /// </summary>
    private void ProcessSwipeInteraction(Vector3 currHandPos, ref SwipeTracker tracker, float deltaTime)
    {
        if (!mainCamera || !TryProjectHand(currHandPos, out Vector2 end) ||
            !TryProjectHand(tracker.startPosition, out Vector2 start))
        {
            tracker.Reset(currHandPos);
            return;
        }

        float velocity = Vector3.Distance(currHandPos, tracker.startPosition) / deltaTime;

        // 一定速度以上かつ一定距離以上の移動をスワイプと判定
        if (velocity > swipeSpeedThreshold && tracker.cumulativeDistance >= swipeDistanceThreshold)
        {
            Vector2 segment = end - start;
            foreach (var trash in _cleaningTargets)
            {
                if (!trash || !trash.isActiveAndEnabled) continue;
                Vector3 point = mainCamera.WorldToScreenPoint(trash.transform.position);
                if (point.z < mainCamera.nearClipPlane || point.z > mainCamera.farClipPlane) continue;

                Vector2 offset = (Vector2)point - start;
                float progress = segment.sqrMagnitude > 0f
                    ? Mathf.Clamp01(Vector2.Dot(offset, segment) / segment.sqrMagnitude)
                    : 0f;
                if ((offset - segment * progress).sqrMagnitude <= _swipeRadiusPixels * _swipeRadiusPixels)
                    trash.Clean();
            }

            // 判定後にトラッカーをリセット
            tracker.Reset(currHandPos);
        }
    }

    /// <summary>
    /// マウスによるデバッグ用のインタラクション処理。
    /// </summary>
    private void ProcessMouseDebugInteractions(IngameGameManager.GamePhase phase)
    {
        if (mainCamera == null) return;

        // --- 前半：お菓子を食べる ---
        if (phase == IngameGameManager.GamePhase.EatingSnucks)
        {
            // 左クリックした瞬間にRayを投射
            if (Input.GetMouseButtonDown(0))
            {
                Ray ray = mainCamera.ScreenPointToRay(Input.mousePosition);
                if (Physics.Raycast(ray, out RaycastHit hit))
                {
                    SnuckObject snuck = hit.collider.GetComponent<SnuckObject>();
                    if (snuck != null)
                    {
                        snuck.Eat();
                    }
                }
            }
        }
        
        // --- 後半：ゴミ掃除 ---
        else if (phase == IngameGameManager.GamePhase.CleaningTrash)
        {
            // ドラッグ中（ホバー）にRayを投射
            if (Input.GetMouseButton(0))
            {
                Ray ray = mainCamera.ScreenPointToRay(Input.mousePosition);
                if (Physics.Raycast(ray, out RaycastHit hit))
                {
                    TrashObject trash = hit.collider.GetComponent<TrashObject>();
                    if (trash != null)
                    {
                        trash.Clean();
                        Debug.Log("Mouse Swipe: ゴミを掃除しました。");
                    }
                }
            }
        }
    }

    private void OnDrawGizmos()
    {
        if (mainCamera == null || trackerHandler == null ||
            !trackerHandler.TryGetHandPositions(out var right, out var left)) return;

        Gizmos.color = Color.red;
        if (TryGetHandRay(right, out Ray rightRay))
            Gizmos.DrawRay(rightRay.origin, rightRay.direction * mainCamera.farClipPlane);
        if (TryGetHandRay(left, out Ray leftRay))
            Gizmos.DrawRay(leftRay.origin, leftRay.direction * mainCamera.farClipPlane);
    }
}
