using UnityEngine;

public class HeartItem : MonoBehaviour
{
    [Header("이동 및 둥실둥실(Bobbing) 연출")]
    public float moveSpeed = 4f;            // 왼쪽으로 이동하는 속도
    public float bobbingSpeed = 5f;         // 위아래로 흔들리는 속도
    public float bobbingAmount = 0.2f;      // 위아래로 흔들리는 폭

    [Header("회복 설정")]
    public int healAmount = 1;              // 회복할 하트 개수
    public int bonusScore = 50;             // 추가 획득 점수

    private float startY;
    private float timer = 0f;

    void Start()
    {
        startY = transform.position.y;
    }

    void Update()
    {
        if (GameManager.Instance != null && GameManager.Instance.isGameOver) return;

        // 왼쪽으로 이동
        transform.position += Vector3.left * moveSpeed * Time.deltaTime;

        // 공중에서 둥실둥실 떠있는 매력적인 연출
        timer += Time.deltaTime * bobbingSpeed;
        float newY = startY + Mathf.Sin(timer) * bobbingAmount;
        transform.position = new Vector3(transform.position.x, newY, transform.position.z);

        // 화면 밖으로 나가면 삭제
        if (transform.position.x < -15f)
        {
            Destroy(gameObject);
        }
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (other.CompareTag("Player"))
        {
            // 하트 회복 및 보너스 점수 지급
            if (GameManager.Instance != null)
            {
                GameManager.Instance.Heal(healAmount);
                GameManager.Instance.AddScore(bonusScore);
            }

            // 획득 시 팝 사라짐
            Destroy(gameObject);
        }
    }
}
