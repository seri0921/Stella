using UnityEngine;

// ゴミ掃除フェーズの間だけ、光線（LightBeam）を出す
[RequireComponent(typeof(LightBeam))]
public class LightBeamPhaseLink : MonoBehaviour
{
    LightBeam beam;
    IngameGameManager manager;

    void Start()
    {
        beam = GetComponent<LightBeam>();
        manager = IngameGameManager.Instance;
        if (manager == null) return;
        manager.OnPhaseChanged += OnPhaseChanged;
        OnPhaseChanged(manager.CurrentPhase);
    }

    void OnPhaseChanged(IngameGameManager.GamePhase phase)
    {
        if (phase == IngameGameManager.GamePhase.CleaningTrash) beam.Show();
        else beam.Hide();   // ふわっと消える（約2秒）
    }

    void OnDestroy()
    {
        if (manager != null) manager.OnPhaseChanged -= OnPhaseChanged;
    }
}
