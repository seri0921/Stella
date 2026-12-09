using UnityEngine;

[RequireComponent(typeof(SpriteRenderer))]
public class CampBackgroundView : MonoBehaviour
{
    [SerializeField] private Sprite[] backgrounds;

    private IngameGameManager _gameManager;
    private SpriteRenderer _spriteRenderer;

    private void Start()
    {
        _spriteRenderer = GetComponent<SpriteRenderer>();
        _gameManager = IngameGameManager.Instance;
        if (_gameManager == null || backgrounds == null || backgrounds.Length == 0 ||
            System.Array.Exists(backgrounds, background => background == null))
        {
            Debug.LogError("背景の切り替えには進行管理と全段階のスプライトが必要です。", this);
            return;
        }

        _gameManager.OnPhaseChanged += OnPhaseChanged;
        _gameManager.OnTimerUpdated += OnTimerUpdated;
        OnPhaseChanged(_gameManager.CurrentPhase);
    }

    private void OnDestroy()
    {
        if (_gameManager == null) return;

        _gameManager.OnPhaseChanged -= OnPhaseChanged;
        _gameManager.OnTimerUpdated -= OnTimerUpdated;
    }

    private void OnPhaseChanged(IngameGameManager.GamePhase phase)
    {
        switch (phase)
        {
            case IngameGameManager.GamePhase.EatingSnucks:
            case IngameGameManager.GamePhase.CleaningTrash:
                OnTimerUpdated(_gameManager.CurrentTimer);
                break;
            case IngameGameManager.GamePhase.VideoTransition1:
                ShowBackground(backgrounds.Length - 1);
                break;
            default:
                ShowBackground(0);
                break;
        }
    }

    private void OnTimerUpdated(float remainingTime)
    {
        IngameGameManager.GamePhase phase = _gameManager.CurrentPhase;
        if (phase != IngameGameManager.GamePhase.EatingSnucks &&
            phase != IngameGameManager.GamePhase.CleaningTrash) return;

        float duration = _gameManager.CurrentPhaseDuration;
        float progress = duration > 0f ? 1f - remainingTime / duration : 1f;
        int step = Mathf.Clamp(Mathf.FloorToInt(progress * backgrounds.Length), 0, backgrounds.Length - 1);
        int index = phase == IngameGameManager.GamePhase.CleaningTrash
            ? backgrounds.Length - 1 - step
            : step;

        ShowBackground(index);
    }

    private void ShowBackground(int index)
    {
        Sprite background = backgrounds[index];
        if (_spriteRenderer.sprite != background) _spriteRenderer.sprite = background;
    }
}
