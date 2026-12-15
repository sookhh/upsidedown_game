using UnityEngine;

public class SpiderSpawner : MonoBehaviour
{
    public GameObject spiderPrefab;
    public float minInterval = 5f;
    public float maxInterval = 8f;
    public float spawnX = 12f;
    public float ceilingY = 4.5f;

    private float timer = 0f;
    private float nextTime;

    void Start()
    {
        nextTime = Random.Range(minInterval, maxInterval);
    }

    void Update()
    {
        if (GameManager.Instance != null && GameManager.Instance.isGameOver) return;
        if (spiderPrefab == null) return;

        timer += Time.deltaTime;
        if (timer >= nextTime)
        {
            timer = 0f;
            nextTime = Random.Range(minInterval, maxInterval);
            Spawn();
        }
    }

    void Spawn()
    {
        Instantiate(spiderPrefab, new Vector3(spawnX, ceilingY, 0f), Quaternion.identity);
    }
}
