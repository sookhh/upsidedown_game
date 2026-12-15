using UnityEngine;
using UnityEngine.SceneManagement;

public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    [Header("체력 설정")]
    public int maxHealth = 5;
    public int currentHealth;

    [Header("점수 설정")]
    public float score = 0f;
    public float scorePerSecond = 10f; // 초당 획득 점수

    [Header("게임 상태")]
    public bool isGameOver = false;

    private int lastDisplayedScore = -1;

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
        }
        else
        {
            Destroy(gameObject);
        }
    }

    private void Start()
    {
        currentHealth = maxHealth;
        score = 0f;
        isGameOver = false;
        Time.timeScale = 1f;

        if (UIManager.Instance != null)
        {
            UIManager.Instance.UpdateHealth(currentHealth, maxHealth);
            UIManager.Instance.UpdateScore((int)score);
        }
    }

    private void Update()
    {
        if (!isGameOver)
        {
            // 시간 경과에 따른 점수 증가
            score += scorePerSecond * Time.deltaTime;
            int currentIntScore = (int)score;

            // 정수 점수가 실제로 변경되었을 때만 UI 갱신 (매 프레임 불필요한 GC 할당 및 텍스트 리빌드 방지)
            if (currentIntScore != lastDisplayedScore)
            {
                lastDisplayedScore = currentIntScore;
                if (UIManager.Instance != null)
                {
                    UIManager.Instance.UpdateScore(currentIntScore);
                }
            }
        }
        else
        {
            // 게임 오버 상태에서 R 키를 누르면 재시작
            if (Input.GetKeyDown(KeyCode.R))
            {
                RestartGame();
            }
        }
    }

    public void TakeDamage(int damage)
    {
        if (isGameOver) return;

        currentHealth -= damage;
        if (currentHealth < 0) currentHealth = 0;

        // 몬스터 피격 시 점수 -50 (0점 미만 방지)
        score = Mathf.Max(0f, score - 50f);

        Debug.Log($"[피격] 데미지: {damage}, 남은 체력: {currentHealth}/{maxHealth}");

        if (UIManager.Instance != null)
        {
            UIManager.Instance.UpdateHealth(currentHealth, maxHealth);
        }

        if (currentHealth <= 0)
        {
            GameOver();
        }
        else
        {
            // 피격 시 둔탁하게 "윽!" 보이스 재생
            AudioManager.Instance.PlayHit();
        }
    }

    public void Heal(int amount = 1)
    {
        if (isGameOver) return;
        if (currentHealth >= maxHealth) return;

        currentHealth += amount;
        if (currentHealth > maxHealth) currentHealth = maxHealth;

        Debug.Log($"[하트 획득] +{amount} 회복! 현재 체력: {currentHealth}/{maxHealth}");

        // 하트 획득 보이스 재생
        AudioManager.Instance.PlayHeart();

        if (UIManager.Instance != null)
        {
            UIManager.Instance.UpdateHealth(currentHealth, maxHealth);
        }
    }

    public void AddScore(int amount)
    {
        if (isGameOver) return;
        score += amount;
        if (UIManager.Instance != null)
        {
            UIManager.Instance.UpdateScore((int)score);
        }
    }

    public void GameOver()
    {
        isGameOver = true;
        Debug.Log("Game Over!");

        // 사망 시 처절한 "으아아악!" 보이스 재생
        AudioManager.Instance.PlayDie();

        // 플레이어 사망 낙하 연출 트리거 (Die 애니메이션 + 아래로 쑥 내려감)
        PlayerAnimControl pac = Object.FindFirstObjectByType<PlayerAnimControl>();
        if (pac != null) pac.TriggerDeath();

        StartCoroutine(ShowGameOverDelayed());
    }

    System.Collections.IEnumerator ShowGameOverDelayed()
    {
        yield return new WaitForSeconds(0.8f);
        if (UIManager.Instance != null)
        {
            UIManager.Instance.ShowGameOver();
        }
    }

    public void GameClear()
    {
        if (isGameOver) return;
        isGameOver = true;
        Debug.Log("Mission Clear!");

        if (UIManager.Instance != null)
        {
            UIManager.Instance.ShowGameClear();
        }
    }

    public void RestartGame()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }
}
