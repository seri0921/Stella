using System;
using UnityEngine;
using UnityEngine.SceneManagement;

public class IngameGameManager : MonoBehaviour
{
    public static IngameGameManager Instance { get; private set; }

    public enum GamePhase
    {
        Setup,             // 準備
        Navigation = 1,    // 案内
        EatingSnucks = 2,  // お菓子を食べる
        VideoTransition1,  // 映像再生
        CleaningTrash,     // ゴミ掃除（90秒）
        VideoTransition2,  // 映像再生
        GameEnd            // 終了
    }

    [Header("フェーズ管理")]
    [SerializeField] private GamePhase currentPhase = GamePhase.Setup;
    public GamePhase CurrentPhase => currentPhase;
    [SerializeField] private CleaningTrashSpawner _cleaningTrashSpawner;
    [Tooltip("食事終了時にこの個数以上のごみがあれば、そのまま掃除に引き継ぎます。")]
    [SerializeField, Min(1)] private int _minimumTrashToCarryOver = 100;
    internal bool UsesCleaningSpawner => _cleaningTrashSpawner != null;

    [Header("掃除フェーズ連動オブジェクト")]
    [SerializeField] private GameObject[] cleaningPhaseObjects;

    [Header("制限時間設定 (秒)")]
    [SerializeField] private float NaviDuration = 5f;
    [SerializeField] private float EatDuration = 90f;
    [SerializeField] private float CleanDuration = 90f;

    [Header("デバッグ機能")]
    [SerializeField] private bool useShortTimeForTest = false;
    [SerializeField] private float testDuration = 5f;

    // タイマー変数
    private float timer;
    public float CurrentTimer => timer;
    public float CurrentPhaseDuration { get; private set; }

    // シーン内のアクティブなゴミの数
    private int activeTrashCount = 0;
    public int ActiveTrashCount => activeTrashCount;

    // 進行状況のイベント
    public event Action<GamePhase> OnPhaseChanged;
    public event Action<float> OnTimerUpdated; // 残り時間の通知（UI更新用）

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            currentPhase = GamePhase.Setup;
        }
        else
        {
            Destroy(gameObject);
        }
    }

    private void Start()
    {
        StartGame();
    }

    private void Update()
    {
        UpdateTimer();
    }

    // ゲームの開始処理
    public void StartGame()
    {
        ChangePhase(GamePhase.Setup);
        ChangePhase(GamePhase.Navigation);
    }

    // 各フェーズのタイマー処理
    private void UpdateTimer()
    {
        if (currentPhase == GamePhase.Navigation ||
            currentPhase == GamePhase.EatingSnucks ||
            currentPhase == GamePhase.CleaningTrash)
        {
            timer -= Time.deltaTime;
            if (timer <= 0f)
            {
                timer = 0f;
                OnTimerUpdated?.Invoke(timer);
                OnTimeUp();
            }
            else
            {
                OnTimerUpdated?.Invoke(timer);
            }
        }
    }

    // タイマーが0になった時の処理
    private void OnTimeUp()
    {
        Debug.Log($"【TimeUp】フェーズ {currentPhase} が終了しました。");

        if (currentPhase == GamePhase.Navigation)
        {
            ChangePhase(GamePhase.EatingSnucks);
        }
        else if (currentPhase == GamePhase.EatingSnucks)
        {
            // 前半終了 ➔ 動画遷移1へ
            ChangePhase(GamePhase.VideoTransition1);
        }
        else if (currentPhase == GamePhase.CleaningTrash)
        {
            // 後半終了 ➔ 動画遷移2へ
            ChangePhase(GamePhase.VideoTransition2);
        }
    }

    // ゲームフェーズを変更し、各フェーズの初期化処理
    public void ChangePhase(GamePhase newPhase)
    {
        currentPhase = newPhase;
        CurrentPhaseDuration = 0f;
        Debug.Log($"【Phase Changed】現在のフェーズ: {currentPhase}");

        UpdateCleaningPhaseObjects(newPhase);

        // 各フェーズの開始処理
        switch (currentPhase)
        {
            case GamePhase.Setup:
                // 初期化処理
                break;

            case GamePhase.Navigation:
                timer = CurrentPhaseDuration = useShortTimeForTest ? testDuration : NaviDuration;
                break;

            case GamePhase.EatingSnucks:
                // お菓子フェーズ開始
                timer = CurrentPhaseDuration = useShortTimeForTest ? testDuration : EatDuration;
                break;

            case GamePhase.VideoTransition1:
                // 動画遷移1開始
                if (UsesCleaningSpawner)
                    PrepareRemainingTrash();
                break;

            case GamePhase.CleaningTrash:
                // ゴミ掃除フェーズ開始
                timer = CurrentPhaseDuration = useShortTimeForTest ? testDuration : CleanDuration;
                if (UsesCleaningSpawner && activeTrashCount == 0)
                    _cleaningTrashSpawner.Spawn();
                break;

            case GamePhase.VideoTransition2:
                // 動画遷移2開始
                break;

            case GamePhase.GameEnd:
                // タイトルシーンへ戻る
                Transition_Endgame();
                break;
        }

        OnPhaseChanged?.Invoke(currentPhase);
    }

    private void PrepareRemainingTrash()
    {
        var remainingTrash = Array.FindAll(FindObjectsOfType<TrashObject>(),
            trash => trash.gameObject.scene == gameObject.scene);
        bool carryOver = remainingTrash.Length >= _minimumTrashToCarryOver;

        foreach (var trash in remainingTrash)
        {
            if (carryOver)
                trash.PrepareForCleaning();
            else
                Destroy(trash.gameObject);
        }
    }

    /// <summary>
    /// 掃除フェーズ中だけ対象オブジェクトを有効にします。
    /// </summary>
    private void UpdateCleaningPhaseObjects(GamePhase phase)
    {
        bool shouldBeActive = phase == GamePhase.CleaningTrash;

        if (cleaningPhaseObjects == null) return;

        foreach (GameObject targetObject in cleaningPhaseObjects)
        {
            if (targetObject != null)
            {
                targetObject.SetActive(shouldBeActive);
            }
        }
    }

    /// <summary>
    /// 動画再生が完了したときに外部（VideoTransitionManager等）から呼ばれるメソッド。
    /// </summary>
    public void OnVideoComplete()
    {
        if (currentPhase == GamePhase.VideoTransition1)
        {
            // 動画1が終わったら、ゴミ掃除へ
            ChangePhase(GamePhase.CleaningTrash);
        }
        else if (currentPhase == GamePhase.VideoTransition2)
        {
            // 動画2が終わったらタイトルへ
            ChangePhase(GamePhase.GameEnd);
        }
    }

    /// <summary>
    /// タイトルシーンへ戻る処理
    /// </summary>
    private void Transition_Endgame()
    {
        SceneManager.LoadSceneAsync("Endgame");
    }

    /// <summary>
    /// シーン内にゴミが生成された時に登録する処理
    /// </summary>
    public void RegisterTrash()
    {
        activeTrashCount++;
        Debug.Log($"【Trash Registered】現在のゴミの数: {activeTrashCount}");
    }

    /// <summary>
    /// ゴミが消去された時に登録解除し、全てのゴミが消えたら次の動画フェーズへ遷移します。
    /// </summary>
    public void UnregisterTrash()
    {
        activeTrashCount--;
        Debug.Log($"【Trash Unregistered】現在のゴミの数: {activeTrashCount}");

        if (activeTrashCount < 0)
        {
            activeTrashCount = 0;
        }

        // ゴミ掃除フェーズ中にすべてのゴミが消えた場合、即座に次の動画遷移へ
        if (currentPhase == GamePhase.CleaningTrash && activeTrashCount == 0)
        {
            Debug.Log("【Clear】すべてのゴミが掃除されました！動画再生フェーズへ移行します。");
            ChangePhase(GamePhase.VideoTransition2);
        }
    }
}
