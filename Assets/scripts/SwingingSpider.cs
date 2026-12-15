using UnityEngine;

public class SwingingSpider : MonoBehaviour
{
    [Header("이동 및 그네(진자) 설정")]
    public float moveSpeed = 4f;            // 왼쪽으로 이동하는 속도
    public float swingSpeed = 3.5f;         // 그네 흔들리는 속도
    public float swingAngle = 45f;          // 좌우 최대 흔들림 각도
    public float ropeLength = 4.0f;         // 거미줄 길이
    public float ceilingY = 4.5f;           // 천장 높이
    public int damage = 2;                  // 플레이어 피격 데미지

    [Header("가끔씩 바닥으로 툭 떨어지는 기믹 (점프 회피 유도)")]
    [Range(0f, 1f)]
    public float dropChance = 0.35f;        // 35% 확률로 오다가 바닥으로 떨어짐
    public float floorY = -2.3f;            // 바닥에 떨어졌을 때의 Y 높이
    public float fallSpeed = 14f;           // 아래로 떨어지는 낙하 속도

    [Header("스프라이트 (선택 시 랜덤 적용)")]
    public Sprite[] spiderSprites;

    private Vector3 anchorPoint;
    private LineRenderer lineRenderer;
    private Transform playerTransform;

    // 낙하 관련 상태 변수
    private bool willDrop = false;          // 이번 거미가 바닥으로 떨어질지 여부
    private bool isFalling = false;         // 현재 아래로 떨어지는 중인지
    private bool isGrounded = false;        // 바닥에 착지했는지
    private float dropTriggerX = 0f;        // 떨어지기 시작할 X 위치

    private static Material sharedWebMaterial;

    void Start()
    {
        anchorPoint = new Vector3(transform.position.x, ceilingY, 0f);

        GameObject player = GameObject.FindWithTag("Player");
        if (player != null)
        {
            playerTransform = player.transform;
        }

        // 확률에 따라 오다가 바닥으로 떨어질지 결정
        float playerX = (playerTransform != null) ? playerTransform.position.x : -6.17f;
        if (Random.value < dropChance)
        {
            willDrop = true;
            // 플레이어 바로 앞에서 떨어지지 않도록 최소 5.5 유닛 앞에서만 툭 떨어짐
            dropTriggerX = Random.Range(playerX + 5.5f, Mathf.Max(playerX + 6.0f, transform.position.x - 2f));
        }

        // 거미 스프라이트 랜덤 적용
        if (spiderSprites != null && spiderSprites.Length > 0)
        {
            SpriteRenderer sr = GetComponent<SpriteRenderer>();
            if (sr != null)
            {
                sr.sprite = spiderSprites[Random.Range(0, spiderSprites.Length)];
            }
        }

        // 거미줄 라인렌더러 설정 (머티리얼 공유 캐싱으로 메모리 누수 방지 및 드로우콜 배칭 최적화)
        lineRenderer = GetComponent<LineRenderer>();
        if (lineRenderer != null)
        {
            lineRenderer.positionCount = 2;
            lineRenderer.startWidth = 0.04f;
            lineRenderer.endWidth = 0.04f;
            lineRenderer.sortingOrder = 1;

            if (sharedWebMaterial == null)
            {
                Shader shader = Shader.Find("Sprites/Default");
                if (shader != null)
                {
                    sharedWebMaterial = new Material(shader) { name = "SharedSpiderWebMaterial" };
                }
            }
            if (sharedWebMaterial != null)
            {
                lineRenderer.sharedMaterial = sharedWebMaterial;
            }
            Color webColor = new Color(1f, 1f, 1f, 0.8f);
            lineRenderer.startColor = webColor;
            lineRenderer.endColor = webColor;
        }
    }

    void Update()
    {
        if (GameManager.Instance != null && GameManager.Instance.isGameOver) return;

        // 1. 이미 바닥에 착지한 상태: 지상 몬스터처럼 바닥을 기어옴 (점프로 뛰어넘어야 함!)
        if (isGrounded)
        {
            transform.position += Vector3.left * moveSpeed * Time.deltaTime;
        }
        // 2. 거미줄이 끊어지고 바닥으로 떨어지는 중 (낙하 중)
        else if (isFalling)
        {
            Vector3 p = transform.position;
            p.x -= moveSpeed * Time.deltaTime;
            p.y -= fallSpeed * Time.deltaTime;

            if (p.y <= floorY)
            {
                p.y = floorY;
                isFalling = false;
                isGrounded = true; // 바닥 착지 완료
            }
            transform.position = p;
        }
        // 3. 공중에서 그네 타며 오는 중
        else
        {
            anchorPoint += Vector3.left * moveSpeed * Time.deltaTime;

            // 떨어질 거미이고 트리거 X 지점에 도달했다면: 거미줄 끊어지고 낙하 시작!
            if (willDrop && transform.position.x <= dropTriggerX)
            {
                isFalling = true;
                if (lineRenderer != null)
                {
                    lineRenderer.enabled = false; // 거미줄 툭 끊어짐!
                }
                return;
            }

            // 일반 그네 진자 운동 (플레이어 머리 위로 '숭~' 지나감 -> 숙여서 피함)
            float currentAngle;
            if (playerTransform != null)
            {
                float dist = anchorPoint.x - playerTransform.position.x;
                currentAngle = Mathf.Sin(dist * 0.45f) * swingAngle;
            }
            else
            {
                currentAngle = Mathf.Sin(Time.time * swingSpeed) * swingAngle;
            }

            float rad = currentAngle * Mathf.Deg2Rad;
            Vector3 offset = new Vector3(Mathf.Sin(rad) * ropeLength, -Mathf.Cos(rad) * ropeLength, 0f);
            transform.position = anchorPoint + offset;

            if (lineRenderer != null)
            {
                lineRenderer.SetPosition(0, anchorPoint);
                lineRenderer.SetPosition(1, transform.position);
            }
        }

        // 화면 왼쪽 밖으로 나가면 삭제
        if (transform.position.x < -15f)
        {
            Destroy(gameObject);
        }
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (other.CompareTag("Player"))
        {
            PlayerAnimControl pac = other.GetComponent<PlayerAnimControl>();
            if (pac != null) pac.StopSlide();

            Animator anim = other.GetComponent<Animator>();
            if (anim != null)
            {
                anim.speed = 1f;
                anim.SetTrigger("Hit");
            }

            if (GameManager.Instance != null)
            {
                GameManager.Instance.TakeDamage(damage);
            }

            Destroy(gameObject);
        }
    }
}
