using UnityEngine;
using Effekseer;

public class SmogEffect : MonoBehaviour
{
    public EffekseerEffectAsset smog;   // A03_Smog
    public Camera targetCamera;         // 空なら Main Camera を使う
    public float distance = 10f;        // カメラからの距離（背景より手前にする）
    public float maxHeight = 1f;        // ゴミいっぱいのときの帯の高さ（1 で画面の約3割）

    EffekseerHandle handle;
    bool playing;

    // ゴミの量を 0〜1 で渡す（例：ゴミの数 / ゴミの最大数）。量が多いほど帯が濃く・高くなる
    public void SetAmount(float value)
    {
        float amount = Mathf.Clamp01(value);
        Camera cam = targetCamera != null ? targetCamera : Camera.main;

        if (amount > 0f && !playing)
        {
            // 画面の下のふちの真ん中に置く
            handle = EffekseerSystem.PlayEffect(smog, cam.ViewportToWorldPoint(new Vector3(0.5f, 0f, distance)));
            handle.SetRotation(cam.transform.rotation);
            playing = true;
        }
        else if (amount <= 0f && playing)
        {
            handle.StopRoot();   // ふわっと消える
            playing = false;
            return;
        }
        if (!playing) return;

        float screenHeight = Vector3.Distance(cam.ViewportToWorldPoint(new Vector3(0.5f, 1f, distance)), cam.ViewportToWorldPoint(new Vector3(0.5f, 0f, distance)));
        float s = screenHeight / 46.19f;
        handle.SetScale(new Vector3(s, s * maxHeight * (0.4f + 0.6f * amount), s));
        handle.SetAllColor(new Color(1f, 1f, 1f, Mathf.Lerp(0.35f, 1f, amount)));
    }

    // すぐに消す
    public void ClearNow()
    {
        if (playing) handle.Stop();
        playing = false;
    }

    void OnDisable()
    {
        ClearNow();
    }
}
