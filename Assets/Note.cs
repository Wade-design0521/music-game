using UnityEngine;
 
public class Note : MonoBehaviour
{
    public float fallSpeed = 4f;     // 下落速度 (Units/sec)
    public float destroyY  = -6f;   // 超過此 Y 就算 Miss
 
    // 判定區 Y 座標範圍（Hit Zone）
    public float hitZoneMinY = -3.8f;
    public float hitZoneMaxY = -3.0f;
 
    private bool _judged = false;   // 是否已被判定過
 
    void Update()
    {
        // 下落
        transform.Translate(Vector3.down * fallSpeed * Time.deltaTime);
 
        // 在判定區內 且 Arduino 有按下 → Perfect/Good
        if (!_judged
            && transform.position.y >= hitZoneMinY
            && transform.position.y <= hitZoneMaxY)
        {
            if (SerialManager.ConsumePress())
            {
                _judged = true;
                GameManager.Instance.RegisterHit();
                Destroy(gameObject);
                return;
            }
        }
 
        // 超出判定區下方 → Miss
        if (transform.position.y < destroyY)
        {
            if (!_judged)
                GameManager.Instance.RegisterMiss();
            Destroy(gameObject);
        }
    }
}
 