using UnityEngine;
 
public class NoteSpawner : MonoBehaviour
{
    [Header("音符設定")]
    public GameObject notePrefab;        // 音符 Prefab（見說明）
    public Transform  spawnPoint;        // 生成位置（畫面頂端）
    public float      baseInterval = 1.5f;  // 基本間隔(秒)
 
    private float _timer = 0f;
 
    void Update()
    {
        // 難度越高 → 間隔越短（最快 0.4 秒）
        float interval = Mathf.Lerp(baseInterval, 0.4f, SerialManager.Difficulty / 100f);
 
        _timer += Time.deltaTime;
        if (_timer >= interval)
        {
            _timer = 0f;
            SpawnNote();
        }
    }
 
    void SpawnNote()
    {
        if (notePrefab == null || spawnPoint == null) return;
        Instantiate(notePrefab, spawnPoint.position, Quaternion.identity);
    }
}
 