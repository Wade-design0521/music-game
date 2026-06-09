using UnityEngine;
using UnityEngine.UI;
using TMPro;               // 若使用 TextMeshPro
 
public class GameManager : MonoBehaviour
{
    // ---- Singleton ----
    public static GameManager Instance;
 
    // ---- UI 參考 ----
    [Header("UI")]
    public TMP_Text scoreText;
    public TMP_Text comboText;
    public TMP_Text difficultyText;
    public TMP_Text resultText;     // Hit / Miss 快閃文字
 
    // ---- 遊戲狀態 ----
    private int   _score = 0;
    private int   _combo = 0;
    private float _resultTimer = 0f;
    private const float RESULT_DISPLAY_TIME = 0.5f;
 
    void Awake()
    {
        if (Instance == null) Instance = this;
        else Destroy(gameObject);
    }
 
    void Update()
    {
        // 也支援鍵盤 Space 測試（不需 Arduino）
        if (Input.GetKeyDown(KeyCode.Space))
            SerialManager.ButtonPressed = true;
 
        // 更新難度 UI
        if (difficultyText != null)
            difficultyText.text = $"level{SerialManager.Difficulty}";
 
        // 淡出結果文字
        if (_resultTimer > 0f)
        {
            _resultTimer -= Time.deltaTime;
            if (_resultTimer <= 0f && resultText != null)
                resultText.text = "";
        }
    }
 
    public void RegisterHit()
    {
        _combo++;
        int bonus = 100 + (_combo - 1) * 10;   // Combo 加成
        _score += bonus;
 
        UpdateScoreUI();
        ShowResult($"PERFECT! +{bonus}", Color.yellow);
        Debug.Log($"[Hit] score={_score} combo={_combo}");
    }
 
    public void RegisterMiss()
    {
        _combo = 0;
        UpdateScoreUI();
        ShowResult("MISS...", Color.red);
        Debug.Log("[Miss]");
    }
 
    void UpdateScoreUI()
    {
        if (scoreText  != null) scoreText.text  = $"score{_score}";
        if (comboText  != null) comboText.text  = _combo > 1 ? $"{_combo} Combo!" : "";
    }
 
    void ShowResult(string msg, Color color)
    {
        if (resultText == null) return;
        resultText.text  = msg;
        resultText.color = color;
        _resultTimer = RESULT_DISPLAY_TIME;
    }
}
 