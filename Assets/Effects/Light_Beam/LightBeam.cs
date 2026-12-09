using UnityEngine;
using Effekseer;

public class LightBeam : MonoBehaviour
{
    public EffekseerEffectAsset beam;   // Light_Beam
    public Camera targetCamera;         // 空なら Main Camera を使う
    public float distance = 10f;        // カメラからの距離（背景より手前にする）
    public float size = 1f;             // 1 で画面にぴったり。大きくすると光も大きくなる
    public bool playOnStart = false;    // 確認用：チェックすると、再生を始めたらすぐ光を出す

    EffekseerHandle handle;
    bool playing;

    void Start()
    {
        if (playOnStart) Show();
    }

    // 光を出す（止めるまでずっと続く）
    public void Show()
    {
        if (playing) return;
        Camera cam = targetCamera != null ? targetCamera : Camera.main;

        // 画面の上のふちの真ん中に置いて、画面の大きさに合わせる
        Vector3 top = cam.ViewportToWorldPoint(new Vector3(0.5f, 1f, distance));
        Vector3 bottom = cam.ViewportToWorldPoint(new Vector3(0.5f, 0f, distance));
        float scale = Vector3.Distance(top, bottom) / 46.19f * size;

        handle = EffekseerSystem.PlayEffect(beam, top);
        handle.SetScale(Vector3.one * scale);
        handle.SetRotation(cam.transform.rotation);
        playing = true;
    }

    // 光を出して、決めた秒数がたったら止める
    public void ShowFor(float seconds)
    {
        Show();
        CancelInvoke("Hide");
        Invoke("Hide", seconds);
    }

    // ふわっと消す（約2秒）
    public void Hide()
    {
        if (playing) handle.StopRoot();
        playing = false;
        CancelInvoke("Hide");
    }

    // すぐ消す
    public void HideNow()
    {
        if (playing) handle.Stop();
        playing = false;
        CancelInvoke("Hide");
    }

    void OnDisable()
    {
        HideNow();
    }
}
