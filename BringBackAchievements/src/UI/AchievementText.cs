using System;
using BringBackAchievements.Systems;
using UnityEngine;

namespace BringBackAchievements.UI;

public class AchievementText : MonoBehaviour
{
    public AchievementText(IntPtr ptr) : base(ptr) { }

    public static AchievementText? Instance { get; private set; }

    private TMP_Text? _t1;
    private TMP_Text? _t2;
    private float _timer;

    private void Awake()
    {
        Instance = this;
        var t1Obj = transform.Find("text");
        var t2Obj = transform.Find("text_1");
        if (t1Obj != null) _t1 = t1Obj.GetComponent<TMP_Text>();
        if (t2Obj != null) _t2 = t2Obj.GetComponent<TMP_Text>();
        gameObject.SetActive(false);
    }

    public static void ShowToast(string message, float duration = 3.5f)
    {
        try
        {
            if (Instance == null)
            {
                var prefab = AchievementAssetLoader.LoadPrefab("Achievement_text");
                if (prefab == null) return;

                var parent = GameAPP.canvasUp != null
                    ? GameAPP.canvasUp.transform
                    : (GameAPP.canvas != null ? GameAPP.canvas.transform : null);

                var go = Instantiate(prefab, parent);
                go.name = "Achievement_text_S1";
                AchievementUIRegistry.ApplyGameFont(go);
                Instance = go.AddComponent<AchievementText>();
            }

            Instance?.ShowText(message, duration);
        }
        catch (Exception ex)
        {
            Core.LogWarning($"ShowToast failed: {ex.Message}");
        }
    }

    public void ShowText(string text, float time)
    {
        if (_t1 != null) _t1.text = text;
        if (_t2 != null) _t2.text = text;
        _timer = time;
        gameObject.SetActive(true);
    }

    private void Update()
    {
        if (_timer <= 0f) return;
        _timer -= Time.unscaledDeltaTime;
        if (_timer <= 0f)
        {
            gameObject.SetActive(false);
        }
    }
}
