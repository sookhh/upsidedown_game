using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class UIManager : MonoBehaviour
{
    public static UIManager Instance { get; private set; }

    [Header("심장 UI (5개)")]
    public Image[] heartImages;         // 심장 Image 컴포넌트 5개
    public Sprite fullHeartSprite;      // 가득 찬 심장 스프라이트
    public Sprite emptyHeartSprite;     // 빈 심장 스프라이트

    [Header("점수 UI")]
    public TextMeshProUGUI scoreText;   // 점수 표시 TMP 텍스트

    [Header("게임 오버 UI (선택)")]
    public GameObject gameOverPanel;    // 게임 오버 패널
    public TextMeshProUGUI overScoreText;  // 게임 오버 패널 안의 점수 텍스트

    [Header("게임 클리어 UI (Canvas 연결)")]
    public GameObject gameClearPanel;   // 캔버스에 직접 배치한 클리어 패널
    public TextMeshProUGUI clearScoreText; // 클리어 패널 안의 점수 텍스트

    [Header("배경 전환 경고 및 암전 연출")]
    public TextMeshProUGUI warningText; // "WARNING!" 문구
    public Image blackOverlay;          // 화면 전체 검정 암전 오버레이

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
        EnsureWarningUI();
    }

    // 씬에 경고 및 암전 UI가 연결되어 있지 않아도 코드로 자동 생성 및 세팅
    public void EnsureWarningUI()
    {
        Canvas canvas = Object.FindFirstObjectByType<Canvas>();
        if (canvas == null) return;

        // 1. 검정 암전 오버레이 확인 및 자동 생성
        if (blackOverlay == null)
        {
            Transform existingOverlay = canvas.transform.Find("BlackOverlay");
            if (existingOverlay != null)
            {
                blackOverlay = existingOverlay.GetComponent<Image>();
            }
            else
            {
                GameObject overlayObj = new GameObject("BlackOverlay", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
                overlayObj.transform.SetParent(canvas.transform, false);

                RectTransform rt = overlayObj.GetComponent<RectTransform>();
                rt.anchorMin = Vector2.zero;
                rt.anchorMax = Vector2.one;
                rt.sizeDelta = Vector2.zero;

                blackOverlay = overlayObj.GetComponent<Image>();
                blackOverlay.color = new Color(0, 0, 0, 0);
                blackOverlay.raycastTarget = false;
                overlayObj.SetActive(false);
            }
        }

        // 2. WARNING! 텍스트 확인 및 자동 생성
        if (warningText == null)
        {
            Transform existingText = canvas.transform.Find("WarningText");
            if (existingText != null)
            {
                warningText = existingText.GetComponent<TextMeshProUGUI>();
            }
            else
            {
                GameObject textObj = new GameObject("WarningText", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
                textObj.transform.SetParent(canvas.transform, false);

                RectTransform rt = textObj.GetComponent<RectTransform>();
                rt.anchorMin = new Vector2(0.5f, 0.5f);
                rt.anchorMax = new Vector2(0.5f, 0.5f);
                rt.pivot = new Vector2(0.5f, 0.5f);
                rt.anchoredPosition = new Vector2(0, 50);
                rt.sizeDelta = new Vector2(800, 160);

                warningText = textObj.GetComponent<TextMeshProUGUI>();
                warningText.text = "WARNING!";
                warningText.fontSize = 84;
                warningText.fontStyle = FontStyles.Bold;
                warningText.color = new Color(1f, 0.15f, 0.15f, 1f); // 강렬한 경고 레드
                warningText.alignment = TextAlignmentOptions.Center;
                warningText.raycastTarget = false;
                textObj.SetActive(false);
            }
        }
    }

    // 업사이드다운 전환 전 WARNING! 문구와 함께 3회 서서히 암전 깜빡임 연출
    public IEnumerator PlayWarningSequence(System.Action onBackgroundSwitch)
    {
        EnsureWarningUI();

        // 깔끔하게 "WARNING!" 단독 문구만 표시
        if (warningText != null)
        {
            warningText.text = "WARNING!";
            warningText.gameObject.SetActive(true);
            warningText.color = new Color(1f, 0.15f, 0.15f, 1f);
        }

        if (blackOverlay != null)
        {
            blackOverlay.gameObject.SetActive(true);
            blackOverlay.color = new Color(0, 0, 0, 0);
        }
        AudioManager.Instance.PlaySiren();
        int blinkCount = 3;
        float blinkDuration = 0.8f; // 한 번 깜빡이는 시간 (0.4초 어두워짐 + 0.4초 밝아짐)
        float half = blinkDuration * 0.5f;

        for (int i = 0; i < blinkCount; i++)
        {
            // 1. 서서히 어두워짐 (0 -> 1)
            float elapsed = 0f;
            while (elapsed < half)
            {
                elapsed += Time.deltaTime;
                float a = Mathf.Clamp01(elapsed / half);
                if (blackOverlay != null) blackOverlay.color = new Color(0, 0, 0, a * 0.95f);

                // WARNING! 문구 펄스 효과
                if (warningText != null)
                {
                    float scale = 1f + 0.18f * Mathf.Sin(a * Mathf.PI);
                    warningText.transform.localScale = new Vector3(scale, scale, 1f);
                }
                yield return null;
            }

            // 3번째 깜빡임의 최고 암전 순간에 배경을 전격 교체!
            if (i == blinkCount - 1 && onBackgroundSwitch != null)
            {
                onBackgroundSwitch.Invoke();
            }

            // 2. 서서히 밝아짐 (1 -> 0)
            elapsed = 0f;
            while (elapsed < half)
            {
                elapsed += Time.deltaTime;
                float a = 1f - Mathf.Clamp01(elapsed / half);
                if (blackOverlay != null) blackOverlay.color = new Color(0, 0, 0, a * 0.95f);

                if (warningText != null)
                {
                    float scale = 1f + 0.18f * Mathf.Sin(a * Mathf.PI);
                    warningText.transform.localScale = new Vector3(scale, scale, 1f);
                }
                yield return null;
            }
        }

        // 연출 종료 후 정리
        AudioManager.Instance.StopSiren();
        if (warningText != null)
        {
            warningText.transform.localScale = Vector3.one;
            warningText.gameObject.SetActive(false);
        }
        if (blackOverlay != null)
        {
            blackOverlay.color = new Color(0, 0, 0, 0);
            blackOverlay.gameObject.SetActive(false);
        }
    }

    // 체력 업데이트 (현재 체력만큼 fullHeart, 나머지는 emptyHeart)
    public void UpdateHealth(int currentHp, int maxHp)
    {
        if (heartImages == null) return;

        for (int i = 0; i < heartImages.Length; i++)
        {
            if (heartImages[i] == null) continue;

            if (i < currentHp)
            {
                if (fullHeartSprite != null)
                {
                    heartImages[i].sprite = fullHeartSprite;
                }
                heartImages[i].enabled = true;
            }
            else
            {
                if (emptyHeartSprite != null)
                {
                    heartImages[i].sprite = emptyHeartSprite;
                    heartImages[i].enabled = true;
                }
                else
                {
                    heartImages[i].enabled = false;
                }
            }
        }
    }

    // 점수 텍스트 갱신
    public void UpdateScore(int score)
    {
        if (scoreText != null)
        {
            scoreText.text = $"SCORE: {score}";
        }
    }

    // 게임 오버 UI 활성화
    public void ShowGameOver()
    {
        AudioManager.Instance.StopSiren();
        if (gameOverPanel == null)
        {
            Canvas canvas = Object.FindFirstObjectByType<Canvas>();
            if (canvas != null)
            {
                Transform tf = canvas.transform.Find("GameFailPanel");
                if (tf != null) gameOverPanel = tf.gameObject;
            }
        }
        if (gameOverPanel != null)
        {
            gameOverPanel.SetActive(true);

            // 실패 화면 안의 점수 텍스트(overScoreText 우선, 없으면 자동 탐색) 갱신 + 최고 기록 저장/표시
            int finalScore = (GameManager.Instance != null) ? Mathf.FloorToInt(GameManager.Instance.score) : 0;
            int bestScore = PlayerPrefs.GetInt("BestScore", 0);
            if (finalScore > bestScore)
            {
                bestScore = finalScore;
                PlayerPrefs.SetInt("BestScore", bestScore);
                PlayerPrefs.Save();
            }
            string scoreStr = $"SCORE: {finalScore}\nBEST: {bestScore}";

            if (overScoreText != null)
            {
                overScoreText.text = scoreStr;
            }
            else
            {
                foreach (var tmp in gameOverPanel.GetComponentsInChildren<TextMeshProUGUI>(true))
                {
                    if (tmp.name == "FinalScoreText" || tmp.name == "ScoreText")
                    {
                        tmp.text = scoreStr;
                        break;
                    }
                }
            }

            // Canvas에 배치된 RestartBtn / HomeBtn 클릭 이벤트 자동 연결
            Button[] btns = gameOverPanel.GetComponentsInChildren<Button>(true);
            foreach (var b in btns)
            {
                if (b.name == "RestartBtn")
                {
                    b.onClick.RemoveAllListeners();
                    b.onClick.AddListener(() => { if (GameManager.Instance != null) GameManager.Instance.RestartGame(); });
                }
                else if (b.name == "HomeBtn")
                {
                    b.onClick.RemoveAllListeners();
                    b.onClick.AddListener(() => { Time.timeScale = 1f; UnityEngine.SceneManagement.SceneManager.LoadScene("StartScene"); });
                }
            }
        }
    }

    // 게임 클리어(성공) UI 표시 (Canvas에 연결된 패널 우선 사용)
    public void ShowGameClear()
    {
        AudioManager.Instance.StopSiren();
        int finalScore = (GameManager.Instance != null) ? Mathf.FloorToInt(GameManager.Instance.score) : 0;

        if (gameClearPanel == null)
        {
            Canvas mainCanvas = Object.FindFirstObjectByType<Canvas>();
            if (mainCanvas != null)
            {
                Transform tf = mainCanvas.transform.Find("GameClearPanel");
                if (tf != null) gameClearPanel = tf.gameObject;
            }
        }

        if (gameClearPanel != null)
        {
            gameClearPanel.SetActive(true);
            int bestScore = PlayerPrefs.GetInt("BestScore", 0);
            if (finalScore > bestScore)
            {
                bestScore = finalScore;
                PlayerPrefs.SetInt("BestScore", bestScore);
                PlayerPrefs.Save();
            }
            string scoreStr = $"SCORE: {finalScore}\nBEST: {bestScore}";

            if (clearScoreText != null)
            {
                clearScoreText.text = scoreStr;
            }
            else
            {
                foreach (var tmp in gameClearPanel.GetComponentsInChildren<TextMeshProUGUI>(true))
                {
                    if (tmp.name == "FinalScoreText" || tmp.name == "ScoreText")
                    {
                        tmp.text = scoreStr;
                        break;
                    }
                }
            }

            // Canvas에 배치된 RestartBtn / HomeBtn 클릭 이벤트 연결
            Button[] btns = gameClearPanel.GetComponentsInChildren<Button>(true);
            foreach (var b in btns)
            {
                if (b.name == "RestartBtn")
                {
                    b.onClick.RemoveAllListeners();
                    b.onClick.AddListener(() => { if (GameManager.Instance != null) GameManager.Instance.RestartGame(); });
                }
                else if (b.name == "HomeBtn")
                {
                    b.onClick.RemoveAllListeners();
                    b.onClick.AddListener(() => { Time.timeScale = 1f; UnityEngine.SceneManagement.SceneManager.LoadScene("StartScene"); });
                }
            }
            return;
        }

        Canvas canvas = Object.FindFirstObjectByType<Canvas>();
        if (canvas == null) return;

        // 1. 반투명 어두운 배경
        GameObject overlay = new GameObject("GameClearPanel", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        overlay.transform.SetParent(canvas.transform, false);
        RectTransform oRt = overlay.GetComponent<RectTransform>();
        oRt.anchorMin = Vector2.zero;
        oRt.anchorMax = Vector2.one;
        oRt.sizeDelta = Vector2.zero;
        overlay.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.65f);

        // 2. result.png 이미지 패널
        GameObject board = new GameObject("ResultBoard", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        board.transform.SetParent(overlay.transform, false);
        RectTransform bRt = board.GetComponent<RectTransform>();
        bRt.anchorMin = new Vector2(0.5f, 0.5f);
        bRt.anchorMax = new Vector2(0.5f, 0.5f);
        bRt.anchoredPosition = Vector2.zero;
        bRt.sizeDelta = new Vector2(720, 720);

        Image boardImg = board.GetComponent<Image>();
        Texture2D tex = Resources.Load<Texture2D>("ResultPanel");
        if (tex != null)
        {
            boardImg.sprite = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f));
            boardImg.preserveAspect = true;
        }
        else
        {
            boardImg.color = new Color(0.15f, 0.18f, 0.22f, 0.95f);
        }

        // 3. 위 칸: 클리어 스테이지
        CreateClearText(board.transform, "StageText", "STAGE CLEAR!", 46, new Vector2(0, 175), new Vector2(500, 90), new Color(0.3f, 1f, 0.45f, 1f));

        // 4. 가운데 칸: 점수
        CreateClearText(board.transform, "FinalScoreText", $"SCORE: {finalScore}", 44, new Vector2(0, 20), new Vector2(500, 90), Color.white);

        // 5. 아래 왼쪽: 재시작 버튼
        CreateClearButton(board.transform, "RestartBtn", "RESTART", new Vector2(-135, -155), () =>
        {
            if (GameManager.Instance != null) GameManager.Instance.RestartGame();
        });

        // 6. 아래 오른쪽: 첫 시작화면 버튼
        CreateClearButton(board.transform, "HomeBtn", "MAIN MENU", new Vector2(135, -155), () =>
        {
            Time.timeScale = 1f;
            UnityEngine.SceneManagement.SceneManager.LoadScene("StartScene");
        });
    }

    private void CreateClearText(Transform parent, string name, string text, float fontSize, Vector2 pos, Vector2 size, Color color)
    {
        GameObject obj = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
        obj.transform.SetParent(parent, false);
        RectTransform rt = obj.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.5f, 0.5f);
        rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;

        TextMeshProUGUI tmp = obj.GetComponent<TextMeshProUGUI>();
        tmp.text = text;
        tmp.fontSize = fontSize;
        tmp.fontStyle = FontStyles.Bold;
        tmp.color = color;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.raycastTarget = false;
    }

    private void CreateClearButton(Transform parent, string name, string label, Vector2 pos, UnityEngine.Events.UnityAction onClick)
    {
        GameObject btnObj = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
        btnObj.transform.SetParent(parent, false);
        RectTransform rt = btnObj.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.5f, 0.5f);
        rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = pos;
        rt.sizeDelta = new Vector2(220, 90);

        // 투명 클릭 영역 (배경 이미지의 버튼 칸 위에 겹침)
        Image img = btnObj.GetComponent<Image>();
        img.color = new Color(1f, 1f, 1f, 0.08f);

        Button btn = btnObj.GetComponent<Button>();
        btn.onClick.AddListener(onClick);

        CreateClearText(btnObj.transform, "Label", label, 30, Vector2.zero, new Vector2(210, 80), Color.white);
    }
}
