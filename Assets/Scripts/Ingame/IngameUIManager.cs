using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class IngameUIManager : MonoBehaviour
{
    [Header("UI要素の参照")]
    [SerializeField] TextMeshProUGUI timerText;
    [SerializeField] TextMeshProUGUI phaseText;
    [SerializeField] CanvasGroup gamePlayCanvasGroup;

    [Header("セリフのUI")]
    [SerializeField] GameObject NaviUI;
    [SerializeField] TextMeshProUGUI NaviText;
    [SerializeField] RectTransform speechBubble;
    [SerializeField] private Sprite _signboard;
    private Image _guideImage;
    private RectTransform _canvasRect;

    [Header("妖精のオブジェクト")]
    [SerializeField] Transform NaviTransform;

    [Header("NavigationPhase")]
    [SerializeField] Vector3 NaviPosition =
        new Vector3(0f, 4f, -7f);

    [SerializeField] Vector3 NaviRotation =
        new Vector3(-90f, 0f, 0f);

    [SerializeField] Vector3 NaviScale =
        new Vector3(200f, 200f, 200f);

    [Header("IngamePhase")]
    [SerializeField] Vector3 NaviPosition_Ingame =
        new Vector3(0f, 4f, -7f);

    [SerializeField] Vector3 NaviRotation_Ingame =
        new Vector3(-90f, 0f, 0f);

    [SerializeField] Vector3 NaviScale_Ingame =
        new Vector3(200f, 200f, 200f);


    [Header("案内中の吹き出しの設定")]

    [Tooltip("吹き出しの位置")]
    [SerializeField] Vector2 bubblePosition_Navigation =
        new Vector2(100f, 0f);

    [Tooltip("吹き出しの大きさ")]
    [SerializeField] Vector3 bubbleScale_Navigation =
        new Vector3(1.4f, 1.4f, 1f);


    [Header("案内中のフォントの設定")]
    [Tooltip("吹き出しの中心からの文字の位置")]
    [SerializeField] Vector2 fontPosition_Navigation = new Vector2(0f, 20f);
    [Tooltip("吹き出しと文字の余白")]
    [SerializeField] Vector2 fontPadding_Navigation = new Vector2(150f, 120f);

    [Header("プレイ中の吹き出しの設定")]
    [Tooltip("位置")]
    [SerializeField] Vector2 bubblePosition_Ingame = new Vector2(0f, -20f);
    [Tooltip("大きさ")]
    [SerializeField] Vector3 bubbleScale_Ingame = new Vector3(1.6f, 0.5f, 1f);
    
    [Header("プレイ中のフォントの設定")]
    [Tooltip("最大フォントサイズ")]
    [SerializeField] float fontScale_Ingame = 25f;
    [Tooltip("吹き出しの中心からのフォントの位置")]
    [SerializeField] Vector2 fontPosition_Ingame = new Vector2(0f, 10f);


    // 初期設定の保存
    private RectTransform panelRect;

    private RectSettings defaultPanel;
    private RectSettings defaultBubble;
    private RectSettings defaultText;

    private Vector2 defaultPanelSize;

    private float defaultFontSize;
    private float defaultFontSizeMax;
    private bool defaultAutoSizing;

    private string defaultNaviText;


    // RectTransformの初期設定
    private struct RectSettings
    {
        public Vector2 anchorMin;
        public Vector2 anchorMax;
        public Vector2 pivot;
        public Vector2 sizeDelta;
        public Vector3 position;
        public Vector3 scale;
        public Quaternion rotation;

        public RectSettings(RectTransform rect)
        {
            anchorMin = rect.anchorMin;
            anchorMax = rect.anchorMax;
            pivot = rect.pivot;
            sizeDelta = rect.sizeDelta;
            position = rect.anchoredPosition3D;
            scale = rect.localScale;
            rotation = rect.localRotation;
        }

        public void Restore(RectTransform rect)
        {
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.pivot = pivot;
            rect.sizeDelta = sizeDelta;
            rect.anchoredPosition3D = position;
            rect.localScale = scale;
            rect.localRotation = rotation;
        }
    }


    private void Start()
    {
        Canvas.ForceUpdateCanvases();

        SaveDefaultSettings();
        if (_signboard)
        {
            _guideImage = speechBubble.GetComponent<Image>();
            _canvasRect = (RectTransform)GetComponent<Canvas>().transform;
            panelRect.anchorMin = panelRect.anchorMax = new Vector2(0.5f, 0.5f);
        }

        if (IngameGameManager.Instance != null)
        {
            IngameGameManager.Instance.OnTimerUpdated
                += UpdateTimerUI;

            IngameGameManager.Instance.OnPhaseChanged
                += OnPhaseChanged;

            OnPhaseChanged(
                IngameGameManager.Instance.CurrentPhase
            );
        }
        else
        {
            Debug.LogError(
                "IngameGameManager Instance が見つかりません。"
            );
        }
    }


    private void OnDestroy()
    {
        if (IngameGameManager.Instance != null)
        {
            IngameGameManager.Instance.OnTimerUpdated
                -= UpdateTimerUI;

            IngameGameManager.Instance.OnPhaseChanged
                -= OnPhaseChanged;
        }
    }


    // Unityの初期設定を保存
    private void SaveDefaultSettings()
    {
        if (NaviUI != null)
        {
            panelRect =
                NaviUI.GetComponent<RectTransform>();

            if (panelRect != null)
            {
                defaultPanel =
                    new RectSettings(panelRect);

                defaultPanelSize =
                    panelRect.rect.size;
            }
        }

        if (speechBubble != null)
        {
            defaultBubble =
                new RectSettings(speechBubble);
        }

        if (NaviText != null)
        {
            defaultText =
                new RectSettings(NaviText.rectTransform);

            defaultFontSize = NaviText.fontSize;
            defaultFontSizeMax = NaviText.fontSizeMax;
            defaultAutoSizing = NaviText.enableAutoSizing;

            defaultNaviText = NaviText.text;
        }
    }


    // タイマーの更新
    private void UpdateTimerUI(float remainingTime)
    {
        if (timerText == null) return;

        int minutes =
            Mathf.FloorToInt(remainingTime / 60f);

        int seconds =
            Mathf.FloorToInt(remainingTime % 60f);

        timerText.text =
            string.Format("{0:0}:{1:00}", minutes, seconds);
    }


    // フェーズ変更時の処理
    private void OnPhaseChanged(
        IngameGameManager.GamePhase newPhase)
    {
        // ゲーム開始前
        bool isNavigation =
            newPhase == IngameGameManager.GamePhase.Setup ||
            newPhase == IngameGameManager.GamePhase.Navigation;

        // ゲームプレイ中
        bool isPlaying =
            newPhase == IngameGameManager.GamePhase.EatingSnucks ||
            newPhase == IngameGameManager.GamePhase.CleaningTrash;


        SetGameplayUIVisibility(isPlaying);


        // ExplainTextの表示・非表示
        if (phaseText != null)
        {
            phaseText.gameObject.SetActive(
                !(isNavigation || isPlaying)
            );
        }


        // 妖精の設定
        UpdateFairy(isNavigation, isPlaying);

        // 吹き出しの設定
        UpdateNaviUI(isNavigation, isPlaying);
        if (_guideImage && (isNavigation || isPlaying))
        {
            NaviText.color = newPhase == IngameGameManager.GamePhase.CleaningTrash
                ? new Color32(55, 31, 16, 255)
                : new Color32(255, 160, 0, 255);
        }


        switch (newPhase)
        {
            case IngameGameManager.GamePhase.Setup:
            case IngameGameManager.GamePhase.Navigation:

                if (NaviText != null)
                    NaviText.text = _signboard ? "がめんからはなれてね" : defaultNaviText;

                break;


            case IngameGameManager.GamePhase.EatingSnucks:

                if (NaviText != null)
                    NaviText.text =
                        "おかしをたくさんたべよう！";

                break;


            case IngameGameManager.GamePhase.VideoTransition1:

                if (phaseText != null)
                    phaseText.text = "";

                break;


            case IngameGameManager.GamePhase.CleaningTrash:

                if (NaviText != null)
                    NaviText.text =
                        "うさぎがモンスターになっちゃった！\nごみをそうじしてきれいにしよう！";

                break;


            case IngameGameManager.GamePhase.VideoTransition2:

                if (phaseText != null)
                    phaseText.text = "";

                break;


            case IngameGameManager.GamePhase.GameEnd:

                if (phaseText != null)
                    phaseText.text = "おしまい！";

                break;
        }
    }


    // 吹き出しの表示管理
    private void UpdateNaviUI(
        bool isNavigation, bool isPlaying)
    {
        if (NaviUI == null) return;

        bool visible = isNavigation || isPlaying;

        NaviUI.SetActive(visible);

        if (!visible) return;


        // CanvasGroupの設定
        CanvasGroup naviGroup =
            NaviUI.GetComponent<CanvasGroup>();

        if (naviGroup == null)
        {
            naviGroup =
                NaviUI.AddComponent<CanvasGroup>();
        }

        naviGroup.alpha = 1f;
        naviGroup.ignoreParentGroups = true;
        naviGroup.blocksRaycasts = false;
        naviGroup.interactable = false;


        // 吹き出し画像を表示
        if (speechBubble != null)
        {
            speechBubble.gameObject.SetActive(true);

            Image bubbleImage =
                speechBubble.GetComponent<Image>();

            if (bubbleImage != null)
            {
                bubbleImage.enabled = true;

                Color color = bubbleImage.color;
                color.a = 1f;
                bubbleImage.color = color;

                bubbleImage.preserveAspect = false;
            }
        }


        // フォントを表示
        if (NaviText != null)
        {
            NaviText.gameObject.SetActive(true);
            NaviText.enabled = true;
        }


        if (_guideImage)
        {
            _guideImage.overrideSprite = isNavigation ? _signboard : null;
            speechBubble.localScale = isNavigation ? Vector3.one : new Vector3(-1f, 1f, 1f);
            NaviText.alignment = TextAlignmentOptions.Center;
            NaviText.enableWordWrapping = false;
            NaviText.enableAutoSizing = true;
            NaviText.fontSizeMin = 1f;
            NaviText.fontSizeMax = isNavigation ? 86f : 56f;
            LayoutGuide();
        }
        else if (isNavigation)
        {
            SetNavigationBubble();
        }

        // ゲームプレイ中
        else if (isPlaying)
        {
            SetIngameBubble();
        }


        // 描画順の設定
        NaviUI.transform.SetAsLastSibling();

        if (NaviText != null)
        {
            NaviText.transform.SetAsLastSibling();
        }

        Canvas.ForceUpdateCanvases();
    }


    // ゲーム開始前の吹き出し
    private void SetNavigationBubble()
    {
        if (panelRect == null) return;

        // Panelの初期設定を復元
        defaultPanel.Restore(panelRect);


        // 吹き出し画像の設定
        if (speechBubble != null)
        {
            defaultBubble.Restore(speechBubble);

            // 修正前のAnchor・Pivotを維持
            speechBubble.anchoredPosition =
                bubblePosition_Navigation;

            // 吹き出しの拡大と反転
            speechBubble.localScale = new Vector3(
                -Mathf.Abs(bubbleScale_Navigation.x),
                Mathf.Abs(bubbleScale_Navigation.y),
                bubbleScale_Navigation.z
            );
        }


        Canvas.ForceUpdateCanvases();


        // フォントを吹き出しの内側に配置
        if (NaviText != null && speechBubble != null)
        {
            RectTransform textRect =
                NaviText.rectTransform;

            defaultText.Restore(textRect);

            RectTransform textParent =
                textRect.parent as RectTransform;

            if (textParent == null) return;


            // フォントの基準を中央に設定
            textRect.anchorMin =
                new Vector2(0.5f, 0.5f);

            textRect.anchorMax =
                new Vector2(0.5f, 0.5f);

            textRect.pivot =
                new Vector2(0.5f, 0.5f);

            // フォントは反転させない
            textRect.localScale = Vector3.one;
            textRect.localRotation = Quaternion.identity;


            // 吹き出しの四隅を取得
            Vector3[] corners = new Vector3[4];

            speechBubble.GetWorldCorners(corners);

            Vector2 min = new Vector2(
                float.PositiveInfinity,
                float.PositiveInfinity
            );

            Vector2 max = new Vector2(
                float.NegativeInfinity,
                float.NegativeInfinity
            );


            // フォントの親の座標に変換
            for (int i = 0; i < 4; i++)
            {
                Vector3 point =
                    textParent.InverseTransformPoint(
                        corners[i]
                    );

                min = Vector2.Min(
                    min,
                    new Vector2(point.x, point.y)
                );

                max = Vector2.Max(
                    max,
                    new Vector2(point.x, point.y)
                );
            }


            // 吹き出しの実際の中心位置
            Vector2 bubbleCenter =
                (min + max) * 0.5f;


            // 吹き出しの中心にフォントを配置
            Vector2 textPosition =
                bubbleCenter + fontPosition_Navigation;

            textRect.localPosition = new Vector3(
                textPosition.x,
                textPosition.y,
                0f
            );


            // 吹き出しの実際の表示サイズ
            float width = max.x - min.x;
            float height = max.y - min.y;


            // 吹き出しの内側に文字領域を設定
            textRect.sizeDelta = new Vector2(
                Mathf.Max(
                    1f,
                    width - fontPadding_Navigation.x
                ),

                Mathf.Max(
                    1f,
                    height - fontPadding_Navigation.y
                )
            );


            // フォントサイズの自動調整
            float maxFontSize = defaultAutoSizing
                ? defaultFontSizeMax
                : defaultFontSize;

            NaviText.enableAutoSizing = true;

            NaviText.fontSizeMax =
                Mathf.Max(1f, maxFontSize);

            NaviText.fontSizeMin =
                Mathf.Min(10f, NaviText.fontSizeMax);

            NaviText.alignment =
                TextAlignmentOptions.Center;
        }
    }


    // プレイ中の吹き出し
private void SetIngameBubble()
{
    if (panelRect == null) return;

    defaultPanel.Restore(panelRect);

    // 画面最上部の中央を基準にする
    panelRect.anchorMin = new Vector2(0.5f, 1f);
    panelRect.anchorMax = new Vector2(0.5f, 1f);
    panelRect.pivot = new Vector2(0.5f, 1f);

    panelRect.localScale = Vector3.one;
    panelRect.localRotation = Quaternion.identity;

    // Panelの元のサイズを維持
    panelRect.sizeDelta = new Vector2(
        defaultPanelSize.x > 1f
            ? defaultPanelSize.x : 750f,

        defaultPanelSize.y > 1f
            ? defaultPanelSize.y : 350f
    );

    // 吹き出しの位置
    panelRect.anchoredPosition3D = new Vector3(
        bubblePosition_Ingame.x,
        bubblePosition_Ingame.y,
        0f
    );

    // 吹き出し画像の設定
    if (speechBubble != null)
    {
        defaultBubble.Restore(speechBubble);

        speechBubble.anchorMin =
            new Vector2(0.5f, 1f);

        speechBubble.anchorMax =
            new Vector2(0.5f, 1f);

        speechBubble.pivot =
            new Vector2(0.5f, 1f);

        speechBubble.sizeDelta =
            panelRect.sizeDelta;

        speechBubble.anchoredPosition3D =
            Vector3.zero;

        speechBubble.localRotation =
            Quaternion.identity;

        speechBubble.localScale =
            bubbleScale_Ingame;
    }

    Canvas.ForceUpdateCanvases();

    // フォントの設定
    if (NaviText != null && speechBubble != null)
    {
        RectTransform textRect =
            NaviText.rectTransform;

        defaultText.Restore(textRect);

        RectTransform textParent =
            textRect.parent as RectTransform;

        if (textParent == null) return;

        // フォントの基準を中央にする
        textRect.anchorMin =
            new Vector2(0.5f, 0.5f);

        textRect.anchorMax =
            new Vector2(0.5f, 0.5f);

        textRect.pivot =
            new Vector2(0.5f, 0.5f);

        // フォントは反転させない
        textRect.localScale = Vector3.one;
        textRect.localRotation = Quaternion.identity;

        // 吹き出しの四隅を取得
        Vector3[] corners = new Vector3[4];

        speechBubble.GetWorldCorners(corners);

        Vector2 min = new Vector2(
            float.PositiveInfinity,
            float.PositiveInfinity
        );

        Vector2 max = new Vector2(
            float.NegativeInfinity,
            float.NegativeInfinity
        );

        // フォントの親の座標に変換
        for (int i = 0; i < 4; i++)
        {
            Vector3 point =
                textParent.InverseTransformPoint(
                    corners[i]
                );

            min = Vector2.Min(
                min,
                new Vector2(point.x, point.y)
            );

            max = Vector2.Max(
                max,
                new Vector2(point.x, point.y)
            );
        }

        // 吹き出しの実際の中心位置
        Vector2 bubbleCenter =
            (min + max) * 0.5f;

        // フォントを吹き出しの中央に配置
        Vector2 textPosition =
            bubbleCenter + fontPosition_Ingame;

        textRect.localPosition = new Vector3(
            textPosition.x,
            textPosition.y,
            0f
        );

        // 吹き出しの表示サイズ
        float width = max.x - min.x;
        float height = max.y - min.y;

        // フォントの表示領域
        textRect.sizeDelta = new Vector2(
            Mathf.Max(1f, width - 100f),
            Mathf.Max(1f, height - 30f)
        );

        // フォントの余白をリセット
        NaviText.margin = Vector4.zero;

        // フォントサイズの自動調整
        NaviText.enableAutoSizing = true;
        NaviText.fontSizeMin = 10f;
        NaviText.fontSizeMax = fontScale_Ingame;

        // 上下左右の中央揃え
        NaviText.alignment =
            TextAlignmentOptions.Center;

        // プレイ中は改行しない
        NaviText.enableWordWrapping = false;
    }
}

    // 妖精の設定
    private void UpdateFairy(
        bool isNavigation, bool isPlaying)
    {
        if (NaviTransform == null) return;

        NaviTransform.gameObject.SetActive(
            isNavigation || isPlaying
        );


        // ゲーム開始前
        if (isNavigation)
        {
            NaviTransform.localPosition =
                NaviPosition;

            NaviTransform.localScale =
                NaviScale;

            NaviTransform.localRotation =
                Quaternion.Euler(NaviRotation);
        }


        // ゲームプレイ中
        else if (isPlaying)
        {
            NaviTransform.localPosition =
                NaviPosition_Ingame;

            NaviTransform.localScale =
                NaviScale_Ingame;

            NaviTransform.localRotation =
                Quaternion.Euler(NaviRotation_Ingame);
        }
    }


    private void OnRectTransformDimensionsChange()
    {
        if (_guideImage && _canvasRect)
            LayoutGuide();
    }

    private void LayoutGuide()
    {
        bool board = _guideImage.overrideSprite == _signboard;
        Vector2 canvasSize = _canvasRect.rect.size;
        float width = Mathf.Min(canvasSize.x * 0.58f, canvasSize.y * 1.1f);
        float height = width * (board ? 0.47f : 0.23f);
        panelRect.sizeDelta = new Vector2(width, height);
        panelRect.anchoredPosition = new Vector2(width * 0.09f,
            board ? 0f : canvasSize.y * 0.48f - height * 0.5f);
        speechBubble.sizeDelta = panelRect.sizeDelta;

        // 看板のひもと吹き出しのしっぽを避けて文字を収める。
        RectTransform label = NaviText.rectTransform;
        label.anchoredPosition = board
            ? new Vector2(width * 0.055f, -height * 0.10f)
            : new Vector2(0f, height * 0.035f);
        label.sizeDelta = new Vector2(width * 0.74f, height * (board ? 0.39f : 0.48f));
    }

    // ゲームプレイUIの表示・非表示
    private void SetGameplayUIVisibility(bool visible)
    {
        if (gamePlayCanvasGroup == null) return;

        gamePlayCanvasGroup.alpha =
            visible ? 1f : 0f;

        gamePlayCanvasGroup.blocksRaycasts =
            visible;

        gamePlayCanvasGroup.interactable =
            visible;
    }
}
