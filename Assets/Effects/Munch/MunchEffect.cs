using UnityEngine;
using Effekseer;

public class MunchEffect : MonoBehaviour
{
    public EffekseerEffectAsset munch;   // Munch
    public float scale = 0.25f;          // ほかのエフェクトと同じ数字

    // お菓子をタップしたときに呼ぶ（タップした場所を渡す）
    public void Play(Vector3 worldPosition)
    {
        EffekseerHandle handle = EffekseerSystem.PlayEffect(munch, worldPosition);
        handle.SetScale(Vector3.one * scale);
    }
}
