using System.Collections;
using Effekseer;
using UnityEngine;

[RequireComponent(typeof(Collider))]
public class SnuckObject : MonoBehaviour
{
    [Header("ゴミの設定")]
    [SerializeField] private GameObject[] trashPrefabs; // 生成されるゴミプレハブ（複数からランダム）
    [SerializeField] private float eatAnimDuration = 0.3f; // 食べられた時の縮小アニメーション時間

    [Header("食べた時のエフェクト設定")]
    [SerializeField] private EffekseerEffectAsset eatEffect;
    [Tooltip("お菓子を食べた場所に表示するエフェクトPrefab")]
    [SerializeField] private GameObject[] eatEffectPrefabs;

    private bool isEaten = false;
    private SnuckFallMotion _fall;
    private Vector3 _fallOrigin;
    private float _fallElapsed;
    public bool IsEaten => isEaten;
    public event System.Action Eaten;

    public void ConfigureFall(float floorHeight, float duration, float amplitude, float period)
    {
        _fallOrigin = transform.position;
        float distance = GetComponent<Collider>().bounds.min.y - floorHeight;
        _fall = new SnuckFallMotion(distance, duration, amplitude, period, Random.Range(0f, 2f * Mathf.PI));
        _fallElapsed = 0f;
    }

    private void Update()
    {
        if (_fall == null || isEaten) return;

        _fallElapsed += Time.deltaTime;
        if (_fall.HasLanded(_fallElapsed))
        {
            // Destroyの完了を待つ間も捕食やガイドの対象にしない。
            gameObject.SetActive(false);
            Destroy(gameObject);
            return;
        }

        transform.position = _fallOrigin + new Vector3(_fall.Sway(_fallElapsed), -_fall.Drop(_fallElapsed), 0f);
    }

    public void SetAppearing(bool appearing)
    {
        enabled = !appearing;
        GetComponent<Collider>().enabled = !appearing;
    }

    /// <summary>
    /// お菓子を食べる（タップ）処理。
    /// </summary>
    public void Eat()
    {
        if (!isActiveAndEnabled || isEaten) return;
        isEaten = true;
        Eaten?.Invoke();

        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.PlaySE_eating();
        }

        SpawnEatEffect();

        StartCoroutine(EatRoutine());
    }

    private void SpawnEatEffect()
    {
        if (eatEffect != null)
        {
            EffekseerSystem.PlayEffect(eatEffect, transform.position);
            return;
        }

        if (eatEffectPrefabs == null || eatEffectPrefabs.Length == 0) return;

        int index = Random.Range(0, eatEffectPrefabs.Length);
        GameObject selectedEffect = eatEffectPrefabs[index];

        if (selectedEffect != null)
        {
            Instantiate(selectedEffect, transform.position, Quaternion.identity);
        }
    }

    private IEnumerator EatRoutine()
    {
        Vector3 initialScale = transform.localScale;
        float elapsedTime = 0f;

        // だんだん小さくなるアニメーション
        while (elapsedTime < eatAnimDuration)
        {
            elapsedTime += Time.deltaTime;
            float t = elapsedTime / eatAnimDuration;
            transform.localScale = Vector3.Lerp(initialScale, Vector3.zero, t);
            yield return null;
        }

        // ゴミを生成
        SpawnTrash();

        // 自身を破棄
        Destroy(gameObject);
    }

    private void SpawnTrash()
    {
        if (trashPrefabs == null || trashPrefabs.Length == 0) return;

        // ランダムにゴミプレハブを選択
        int index = Random.Range(0, trashPrefabs.Length);
        GameObject selectedTrash = trashPrefabs[index];

        if (selectedTrash != null)
        {
            // お菓子の位置からゴミを生成
            Instantiate(selectedTrash, transform.position, Quaternion.identity);
        }
    }

    // デバッグ用：マウスクリックでお菓子を食べる
    private void OnMouseDown()
    {
        // 開発時の確認用に、クリックでも食べられるようにします
        // ただし、Eatingフェーズ中のみ有効
        if (IngameGameManager.Instance != null && IngameGameManager.Instance.CurrentPhase == IngameGameManager.GamePhase.EatingSnucks)
        {
            Eat();
        }
    }
}
