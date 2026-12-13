using System.Collections;
using System.Collections.Generic;
using Effekseer;
using UnityEngine;

[System.Serializable]
public sealed class SnuckSpawnView
{
    [SerializeField] private Transform _fairy;
    [SerializeField] private EffekseerEffectAsset _sparkle;
    [SerializeField, Min(0f)] private float _fairyLead = 0.3f;
    [SerializeField, Min(0f)] private float _sparkleLead = 0.2f;
    [SerializeField, Min(0.01f)] private float _popDuration = 0.3f;
    [SerializeField, Min(1f)] private float _peakScale = 1.15f;

    private readonly List<EffekseerHandle> _effects = new List<EffekseerHandle>();

    public IEnumerator Play(List<SnuckObject> snacks, Vector3 finalScale)
    {
        if (!_fairy || !_sparkle)
        {
            Debug.LogError("お菓子の出現演出に妖精とエフェクトを設定してください。");
            yield break;
        }

        foreach (var snack in snacks)
        {
            snack.SetAppearing(true);
            snack.gameObject.SetActive(false);
        }

        // フェーズ切り替え直後は妖精のUpdateで画面上の位置が決まる。
        yield return null;
        _effects.RemoveAll(effect => !effect.exists);
        _effects.Add(EffekseerSystem.PlayEffect(_sparkle, _fairy.position));
        yield return new WaitForSeconds(_fairyLead);

        foreach (var snack in snacks)
            _effects.Add(EffekseerSystem.PlayEffect(_sparkle, snack.transform.position));

        yield return new WaitForSeconds(_sparkleLead);
        foreach (var snack in snacks)
        {
            snack.transform.localScale = finalScale * 0.05f;
            snack.gameObject.SetActive(true);
        }

        const float peakTime = 0.65f;
        for (float elapsed = 0f; elapsed < _popDuration; elapsed += Time.deltaTime)
        {
            float progress = elapsed / _popDuration;
            float scale = progress < peakTime
                ? Mathf.SmoothStep(0.05f, _peakScale, progress / peakTime)
                : Mathf.SmoothStep(_peakScale, 1f, (progress - peakTime) / (1f - peakTime));
            foreach (var snack in snacks)
                snack.transform.localScale = finalScale * scale;
            yield return null;
        }

        foreach (var snack in snacks)
        {
            snack.transform.localScale = finalScale;
            snack.SetAppearing(false);
        }
    }

    public void StopEffects()
    {
        foreach (var effect in _effects)
            if (effect.exists) effect.Stop();
        _effects.Clear();
    }
}
