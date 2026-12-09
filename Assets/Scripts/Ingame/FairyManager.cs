using UnityEngine;

public class FairyManager : MonoBehaviour
{
    [Header("妖精の移動設定")]

    [Tooltip("上下に動く速さ")]
    [SerializeField] float move_speed = 2.5f;

    [Tooltip("上下に動く幅（画面に対する割合）")]
    [SerializeField] float move_distance = 0.03f;

    [Tooltip("画面上の左右位置")]
    [Range(0f, 1f)]
    [SerializeField] float right_position = 0.9f;

    [Tooltip("上下移動の中心位置")]
    [Range(0f, 1f)]
    [SerializeField] float center_height = 0.8f;


    [Header("吹き出しの設定")]

    [SerializeField] RectTransform naviUI;
    [SerializeField] Canvas canvas;
    [SerializeField] Camera mainCamera;

    [SerializeField] Vector2 bubbleOffset =
        new Vector2(650f, 0f);


    private bool FairyMove;
    private bool isNavigation;

    private float cameraDepth;


    private void Start()
    {
        if (mainCamera == null)
        {
            mainCamera = Camera.main;
        }

        if (IngameGameManager.Instance != null)
        {
            IngameGameManager.Instance.OnPhaseChanged
                += OnPhaseChanged;

            OnPhaseChanged(
                IngameGameManager.Instance.CurrentPhase
            );
        }
    }


    private void Update()
    {
        // プレイ中だけ妖精を移動
        if (!FairyMove || mainCamera == null)
            return;

        // 上下移動
        float yOffset =
            Mathf.Sin(Time.time * move_speed)
            * move_distance;

        // 画面上の位置を指定
        Vector3 viewportPosition = new Vector3(
            Mathf.Clamp01(right_position),
            Mathf.Clamp01(center_height + yOffset),
            cameraDepth
        );

        // 画面座標からワールド座標に変換
        transform.position =
            mainCamera.ViewportToWorldPoint(
                viewportPosition
            );
    }


    private void LateUpdate()
    {
        // ゲーム開始前だけ吹き出しを追従
        if (isNavigation)
        {
            FollowFairy();
        }
    }


    // 吹き出しを妖精に追従させる
    private void FollowFairy()
    {
        if (naviUI == null ||
            mainCamera == null ||
            canvas == null)
            return;

        Vector3 screenPos =
            mainCamera.WorldToScreenPoint(
                transform.position
            );

        if (screenPos.z <= 0f)
            return;

        RectTransform parentRect =
            naviUI.parent as RectTransform;

        if (parentRect == null)
            return;

        Camera uiCamera =
            canvas.renderMode ==
            RenderMode.ScreenSpaceOverlay
            ? null
            : canvas.worldCamera;

        if (RectTransformUtility
            .ScreenPointToLocalPointInRectangle(
                parentRect,
                screenPos,
                uiCamera,
                out Vector2 localPos))
        {
            naviUI.localPosition = new Vector3(
                localPos.x + bubbleOffset.x,
                localPos.y + bubbleOffset.y,
                0f
            );
        }
    }


    // フェーズ変更時の処理
    private void OnPhaseChanged(
        IngameGameManager.GamePhase newPhase)
    {
        // ゲーム開始前
        isNavigation =
            newPhase ==
                IngameGameManager.GamePhase.Setup ||
            newPhase ==
                IngameGameManager.GamePhase.Navigation;

        // ゲームプレイ中
        FairyMove =
            newPhase ==
                IngameGameManager.GamePhase.EatingSnucks ||
            newPhase ==
                IngameGameManager.GamePhase.CleaningTrash;

        if (FairyMove && mainCamera != null)
        {
            // カメラから妖精までの奥行きを取得
            cameraDepth =
                mainCamera.WorldToViewportPoint(
                    transform.position
                ).z;

            // カメラの描画範囲内に補正
            cameraDepth = Mathf.Clamp(
                cameraDepth,
                mainCamera.nearClipPlane + 0.1f,
                mainCamera.farClipPlane - 0.1f
            );
        }
    }


    private void OnDestroy()
    {
        if (IngameGameManager.Instance != null)
        {
            IngameGameManager.Instance.OnPhaseChanged
                -= OnPhaseChanged;
        }
    }
}