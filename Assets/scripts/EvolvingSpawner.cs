using UnityEngine;

public class EvolvingSpawner : MonoBehaviour
{
    [Header("지상 몬스터 설정")]
    public GameObject monsterPrefab;
    public Sprite[] stageSprites;          // 진화 순서대로: 9(슬라임), 10(ooze), 3(쥐), 1번(worm)
    public int[] stageDamages = { 1, 2, 3, 4 };
    
    [Header("진화 단계별 크기 (적정 크기: 쥐 < 웜)")]
    [Tooltip("0:슬라임(1.85), 1:우즈(1.85), 2:쥐(2.05), 3:웜(2.45)")]
    public float[] stageScales = { 1.85f, 2.2f, 2.9f, 3.5f };

    [Header("진화 단계별 이동 속도 (쥐와 웜 속도 가속!)")]
    [Tooltip("0:슬라임(4), 1:우즈(4), 2:쥐(5.5), 3:웜(6.8)")]
    public float[] stageSpeeds = { 6.5f, 7.5f, 9.0f, 10.5f };

    public float spawnX = 11f;             // 동일한 스폰 X 좌표로 통일 (속도 동기화)
    public float spawnY = -2.5f;           // 바닥 Y

    [Header("공중 그네 거미 설정")]
    public bool enableSpider = true;
    [Tooltip("원하는 거미 이미지를 여기에 드래그 앤 드롭하시면 즉시 교체됩니다!")]
    public Sprite spiderSprite;            // 거미 스프라이트 (인스펙터에서 바로 교체 가능)
    [Tooltip("거미의 크기 배율 (기본 3배로 지상 몬스터와 동일한 크기로 설정)")]
    public float spiderScale = 3.0f;       // 거미 크기 배율!
    [Range(0f, 1f)]
    public float spiderChance = 0.35f;     // 거미 등장 확률 (35%)
    public float spiderCeilingY = 4.5f;

    [Header("공중 하트 회복 아이템 설정")]
    public bool enableHeartItem = true;
    [Tooltip("하트 아이템 크기 배율 (기존 1.6에서 0.8로 절반 축소)")]
    public float heartScale = 0.8f;        // 하트 크기 (절반으로 콤팩트하게 축소!)
    public float heartMinInterval = 9f;    // 하트 아이템 스폰 최소 간격(초)
    public float heartMaxInterval = 14f;   // 하트 아이템 스폰 최대 간격(초)

    [Header("스폰 간격 (여유로운 안전 거리 확보)")]
    public float sameTypeMinInterval = 3.0f;       // 같은 종류 연속 스폰 시 최소 간격
    public float sameTypeMaxInterval = 4.5f;
    public float differentTypeMinInterval = 4.2f;  // 지상↔공중 전환 시 최소 간격
    public float differentTypeMaxInterval = 5.5f;

    private float timer = 0f;
    private float nextTime;
    private bool lastWasSpider = false;
    private int consecutiveSpiders = 0;
    private int consecutiveGround = 0;
    private Transform playerTransform;

    private float heartTimer = 0f;
    private float nextHeartTime;

    // 스프라이트 캐싱 (매 스폰마다 Resources.Load를 호출하는 디스크/메모리 부하 제거)
    private Sprite cachedSpiderSprite;
    private Sprite cachedHeartSprite;

    void Start()
    {
        GameObject player = GameObject.FindWithTag("Player");
        if (player != null) playerTransform = player.transform;

        nextTime = 1.0f; // 게임 시작 후 1초 뒤 첫 몬스터 바로 등장
        nextHeartTime = Random.Range(heartMinInterval, heartMaxInterval);

        // 스프라이트 1회 사전 캐싱
        cachedSpiderSprite = (spiderSprite != null) ? spiderSprite : Resources.Load<Sprite>("spider");
        cachedHeartSprite = Resources.Load<Sprite>("heart_item");
    }

    void Update()
    {
        if (GameManager.Instance != null && GameManager.Instance.isGameOver) return;
        if (BackgroundChanger.IsEnding) return;

        // 1. 몬스터 스폰 (지상 또는 거미)
        timer += Time.deltaTime;
        if (timer >= nextTime)
        {
            if (!IsSafeToSpawn())
            {
                // 위험 구간일 경우 매 프레임 탐색하는 부하를 막고 0.35초 뒤 재확인
                timer = nextTime - 0.35f;
                return;
            }

            timer = 0f;
            SpawnNextMonster();
        }

        // 2. 공중 하트 아이템 스폰 (점프해서 먹으면 체력 회복)
        if (enableHeartItem)
        {
            heartTimer += Time.deltaTime;
            if (heartTimer >= nextHeartTime)
            {
                heartTimer = 0f;
                nextHeartTime = Random.Range(heartMinInterval, heartMaxInterval);
                SpawnHeartItem();
            }
        }
    }

    bool IsSafeToSpawn()
    {
        float playerX = (playerTransform != null) ? playerTransform.position.x : -6.17f;

        GroundMonster[] groundMonsters = FindObjectsByType<GroundMonster>(FindObjectsSortMode.None);
        foreach (var gm in groundMonsters)
        {
            // 플레이어 근처이거나 스폰 지점(spawnX) 근처에 이미 있으면 스폰 보류 (거미와 겹침 방지)
            if ((gm.transform.position.x > playerX - 1f && gm.transform.position.x < playerX + 7.5f) ||
                gm.transform.position.x > spawnX - 6.5f)
            {
                return false;
            }
        }

        SwingingSpider[] spiders = FindObjectsByType<SwingingSpider>(FindObjectsSortMode.None);
        foreach (var s in spiders)
        {
            if ((s.transform.position.x > playerX - 1f && s.transform.position.x < playerX + 7.5f) ||
                s.transform.position.x > spawnX - 6.5f)
            {
                return false;
            }
        }

        return true;
    }

    void SpawnNextMonster()
    {
        bool spawnSpider = false;

        if (enableSpider)
        {
            if (consecutiveSpiders >= 2)
            {
                spawnSpider = false;
            }
            else if (consecutiveGround >= 3)
            {
                spawnSpider = true;
            }
            else
            {
                spawnSpider = (Random.value < spiderChance);
            }
        }

        bool isDifferentType = (spawnSpider != lastWasSpider);

        if (isDifferentType)
        {
            nextTime = Random.Range(differentTypeMinInterval, differentTypeMaxInterval);
        }
        else
        {
            nextTime = Random.Range(sameTypeMinInterval, sameTypeMaxInterval);
        }

        lastWasSpider = spawnSpider;

        if (spawnSpider)
        {
            consecutiveSpiders++;
            consecutiveGround = 0;
            SpawnSwingingSpider();
        }
        else
        {
            consecutiveGround++;
            consecutiveSpiders = 0;
            SpawnGroundMonster();
        }
    }

    void SpawnGroundMonster()
    {
        if (monsterPrefab == null) return;

        int stage = BackgroundChanger.IsEvolveBackground
            ? Mathf.Min(BackgroundChanger.Stage, stageSprites.Length - 1)
            : 0;

        // 진화 단계별 크기 배율 가져오기
        float targetScale = (stageScales != null && stage < stageScales.Length) 
            ? stageScales[stage] 
            : 1.85f;

        // 발이 땅속으로 파묻히지 않도록 바닥 Y 좌표 자동 보정
        float baseScale = 1.85f;
        float adjustedY = spawnY + (targetScale - baseScale) * 0.32f;

        GameObject m = Instantiate(monsterPrefab, new Vector3(spawnX, adjustedY, 0f), Quaternion.identity);
        m.transform.localScale = new Vector3(targetScale, targetScale, 1f);

        if (stageSprites != null && stage < stageSprites.Length)
        {
            m.GetComponent<SpriteRenderer>().sprite = stageSprites[stage];
        }

        GroundMonster gm = m.GetComponent<GroundMonster>();
        if (gm != null)
        {
            int dmg = (stageDamages != null && stage < stageDamages.Length) ? stageDamages[stage] : 1;
            gm.damage = dmg;

            // 진화 단계별 속도 차등 적용 (쥐와 웜은 훨씬 빠르게 달려옴!)
            float spd = (stageSpeeds != null && stage < stageSpeeds.Length) ? stageSpeeds[stage] : 4f;
            gm.speed = spd;
        }
    }

    void SpawnSwingingSpider()
    {
        GameObject spider = new GameObject("SwingingSpider");
        spider.transform.position = new Vector3(spawnX, spiderCeilingY, 0f);
        spider.transform.localScale = new Vector3(spiderScale, spiderScale, 1f);

        SpriteRenderer sr = spider.AddComponent<SpriteRenderer>();
        sr.sprite = cachedSpiderSprite;
        sr.sortingOrder = 2;

        BoxCollider2D col = spider.AddComponent<BoxCollider2D>();
        col.isTrigger = true;
        col.size = new Vector2(0.55f, 0.55f);

        Rigidbody2D rb = spider.AddComponent<Rigidbody2D>();
        rb.bodyType = RigidbodyType2D.Kinematic;

        spider.AddComponent<LineRenderer>();

        SwingingSpider ss = spider.AddComponent<SwingingSpider>();
        ss.moveSpeed = 4f;
        ss.swingSpeed = 3.5f;
        ss.swingAngle = 45f;
        ss.ropeLength = 4.0f;
        ss.ceilingY = spiderCeilingY;
        ss.damage = 2;
    }

    // 공중에서 둥실둥실 떠서 날아오는 회복 하트 아이템 스폰
    void SpawnHeartItem()
    {
        // 점프로 먹을 수 있는 적절한 공중 높이 (0.6 ~ 1.25 사이)
        float randomY = Random.Range(0.6f, 1.25f);
        GameObject heart = new GameObject("HeartItem");
        heart.transform.position = new Vector3(spawnX, randomY, 0f);
        // 하트 크기: 기존 1.6에서 정확히 절반인 0.8로 축소!
        heart.transform.localScale = new Vector3(heartScale, heartScale, 1f);

        SpriteRenderer sr = heart.AddComponent<SpriteRenderer>();
        if (cachedHeartSprite != null)
        {
            sr.sprite = cachedHeartSprite;
        }
        sr.sortingOrder = 3;

        CircleCollider2D col = heart.AddComponent<CircleCollider2D>();
        col.isTrigger = true;
        col.radius = 0.5f; // 아담한 하트에 넉넉하고 기분 좋은 획득 판정 부여

        Rigidbody2D rb = heart.AddComponent<Rigidbody2D>();
        rb.bodyType = RigidbodyType2D.Kinematic;

        heart.AddComponent<HeartItem>();
    }
}
