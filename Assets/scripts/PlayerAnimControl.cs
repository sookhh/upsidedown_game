using UnityEngine;

public class PlayerAnimControl : MonoBehaviour
{
    [Header("점프 설정 (위 방향키 - 연속 2번 누르면 2단 점프!)")]
    public string runStateName = "Run";
    public float jumpHeight = 3.0f;          // 1단 점프 높이
    public float doubleJumpHeight = 2.4f;    // 2단 점프 추가 높이 (공중에서 한 번 더 솟구침)
    public float gravity = 20f;              // 중력 가속도 (여유로운 체공 시간)

    [Header("슬라이딩 / 뒤로 젖히기 (아래 방향키)")]
    public float tiltAngle = -45f;           // 뒤로 젖혀지는 각도
    public float duckYOffset = 0.35f;        // 젖혔을 때 바닥에 밀착되도록 내리는 오프셋

    private Animator anim;
    private float baseY;
    private bool isGrounded = true;
    private int jumpCount = 0;               // 현재 점프 횟수 (0: 바닥, 1: 1단 점프 중, 2: 2단 점프 중)
    private float verticalVelocity = 0f;

    [Header("사망 낙하 연출")]
    public float deathFallSpeed = 12f;  // 죽을 때 아래로 떨어지는 속도

    [Header("엔딩 방 입장 연출 (인스펙터에서 조절)")]
    public float endingFadeDelay = 0f;       // 문 앞 도달 후 추가 대기 시간
    public float endingFadeInTime = 1.0f;    // 어두워지는 데 걸리는 시간
    public float endingDarkHoldTime = 1.8f;  // 완전히 어두운 상태 유지 시간
    public float endingFadeOutTime = 1.0f;   // 다시 밝아지는 데 걸리는 시간
    public float endingWalkSpeed = 3.5f;     // 방 안으로 걸어가는 속도
    public float endingTargetX = -1.0f;      // 방 안에서 멈추는 X 위치

    private bool sliding = false;
    private Quaternion originalRotation;
    private BoxCollider2D boxCollider;
    private Vector2 originalColliderSize;
    private Vector2 originalColliderOffset;

    private bool isDying = false;
    private bool isEnteringEndingRoom = false;
    private bool isEndingFading = false;

    void Start()
    {
        anim = GetComponent<Animator>();
        baseY = transform.position.y;
        originalRotation = transform.localRotation;

        boxCollider = GetComponent<BoxCollider2D>();
        if (boxCollider != null)
        {
            originalColliderSize = boxCollider.size;
            originalColliderOffset = boxCollider.offset;
        }
    }

    void Update()
    {
        if (GameManager.Instance != null && GameManager.Instance.isGameOver) return;
        if (isDying) return;

        // 엔딩 방이 다가오기 시작하면 연출 코루틴 시작 (화면이 어두워지기 전까지는 키 조작 허용!)
        if (BackgroundChanger.IsEnding && !isEnteringEndingRoom)
        {
            isEnteringEndingRoom = true;
            StartCoroutine(EnterDoorSequence());
        }
        if (isEndingFading) return;

        // 뒤집힌 세계(업사이드다운)에서는 키 방향 반전: 아래키(↓) = 점프, 위키(↑) = 숙이기
        bool isUpsideDown = BackgroundChanger.IsEvolveBackground;
        KeyCode jumpKey = isUpsideDown ? KeyCode.DownArrow : KeyCode.UpArrow;
        KeyCode crouchKey = isUpsideDown ? KeyCode.UpArrow : KeyCode.DownArrow;

        // 1. 점프 (일반: ↑, 뒤집힌 세계: ↓) - 연속 2번 누르면 2단 점프!
        if (Input.GetKeyDown(jumpKey))
        {
            // [1단 점프]: 바닥에 있거나 슬라이딩 중일 때
            if (isGrounded || sliding)
            {
                if (sliding) StopSlide();
                anim.SetTrigger("Jump");
                verticalVelocity = Mathf.Sqrt(2f * gravity * jumpHeight);
                isGrounded = false;
                jumpCount = 1;

                // 뛸 때 헐떡이며 "읏!" 소리 재생 + 점수 +10
                AudioManager.Instance.PlayJump();
                if (GameManager.Instance != null) GameManager.Instance.AddScore(10);
            }
            // [2단 점프]: 공중에 떠있는 도중 한 번 더 누르면 공중에서 더 높이 점프!
            else if (jumpCount == 1)
            {
                anim.Play("Jump", 0, 0f); // 점프 모션 다시 재생
                verticalVelocity = Mathf.Sqrt(2f * gravity * doubleJumpHeight);
                jumpCount = 2;

                // 2단 점프 사운드 재생 + 점수 +10
                AudioManager.Instance.PlayDoubleJump();
                if (GameManager.Instance != null) GameManager.Instance.AddScore(10);
            }
        }

        // 2. 슬라이딩 / 숙이기 (일반: ↓, 뒤집힌 세계: ↑) - 누르고 있는 동안 유지
        if (isGrounded)
        {
            if (!sliding && Input.GetKeyDown(crouchKey))
            {
                if (anim.GetCurrentAnimatorStateInfo(0).IsName(runStateName))
                {
                    StartSlide();
                }
            }
            else if (sliding && (Input.GetKeyUp(crouchKey) || !Input.GetKey(crouchKey)))
            {
                StopSlide();
            }
        }
        else if (Input.GetKeyDown(crouchKey))
        {
            // 공중 급강하 (패스트폴): 공중에서 숙이기 키를 누르면 빠르게 착지
            verticalVelocity = Mathf.Min(verticalVelocity, -22f);
        }
    }

    void LateUpdate()
    {
        // 사망 낙하 연출 (화면 밖으로 쑥 내려감)
        if (isDying)
        {
            Vector3 p = transform.position;
            p.y -= deathFallSpeed * Time.deltaTime;
            transform.position = p;
            return;
        }

        // 공중 점프 중 처리 (원래의 스피디하고 민첩한 중력 물리 적용)
        if (!isGrounded)
        {
            verticalVelocity -= gravity * Time.deltaTime;
            Vector3 p = transform.position;
            p.y += verticalVelocity * Time.deltaTime;

            // 바닥 착지
            if (p.y <= baseY)
            {
                p.y = baseY;
                isGrounded = true;
                jumpCount = 0;
                verticalVelocity = 0f;

                // 착지 시 달리기 애니메이션으로 자연스럽게 복귀
                if (anim != null && !sliding)
                {
                    anim.Play(runStateName, 0, 0f);
                }
            }
            transform.position = p;
        }
        else if (sliding)
        {
            Vector3 p = transform.position;
            p.y = baseY - duckYOffset;
            transform.position = p;
        }
        else
        {
            Vector3 p = transform.position;
            p.y = baseY;
            transform.position = p;
        }
    }

    void StartSlide()
    {
        sliding = true;

        // 숙일 때 "우~" 소리 재생 + 점수 +10
        AudioManager.Instance.PlayCrouch();
        if (GameManager.Instance != null) GameManager.Instance.AddScore(10);

        if (anim != null)
        {
            anim.Play("Hit", 0, 0.25f);
            anim.speed = 0f;
        }

        transform.localRotation = originalRotation * Quaternion.Euler(0, 0, tiltAngle);

        if (boxCollider != null)
        {
            boxCollider.size = new Vector2(originalColliderSize.x * 1.3f, originalColliderSize.y * 0.45f);
            boxCollider.offset = new Vector2(originalColliderOffset.x, originalColliderOffset.y - (originalColliderSize.y * 0.275f));
        }
    }

    public void StopSlide()
    {
        if (!sliding) return;
        sliding = false;

        transform.localRotation = originalRotation;
        if (anim != null)
        {
            anim.speed = 1f;
            anim.Play(runStateName, 0, 0f);
        }

        if (boxCollider != null)
        {
            boxCollider.size = originalColliderSize;
            boxCollider.offset = originalColliderOffset;
        }

        Vector3 p = transform.position;
        p.y = baseY;
        transform.position = p;
    }

    void OnDisable()
    {
        if (sliding) StopSlide();
    }

    public void TriggerDeath()
    {
        if (isDying) return;
        isDying = true;

        // 슬라이드/점프 중이면 정리
        if (sliding) StopSlide();
        isGrounded = true;
        verticalVelocity = 0f;
        jumpCount = 0;

        // 콜라이더 비활성화 (추가 충돌 방지)
        if (boxCollider != null) boxCollider.enabled = false;

        // 사망 애니메이션 재생
        if (anim != null)
        {
            anim.SetTrigger("Die");
        }
    }

    System.Collections.IEnumerator EnterDoorSequence()
    {
        // 엔딩 방이 화면 오른쪽에서 어느 정도 다가올 때(x <= 4.0f)까지 대기 → 약 2초 더 일찍 어두워지기 시작
        GameObject endingBg = GameObject.Find("EndingRoomBg");
        while (!BackgroundChanger.IsEndingArrived && endingBg != null && endingBg.transform.position.x > 4.0f)
        {
            yield return null;
        }

        if (endingFadeDelay > 0f)
        {
            float d = 0f;
            while (d < endingFadeDelay)
            {
                d += Time.deltaTime;
                Vector3 p = transform.position;
                p.x += endingWalkSpeed * Time.deltaTime;
                transform.position = p;
                yield return null;
            }
        }

        // 이제 화면이 어두워지기 시작하므로 키 입력 잠금
        isEndingFading = true;
        if (sliding) StopSlide();
        if (anim != null) anim.Play(runStateName, 0, 0f);

        // 1. 엔딩 방이 다가오는 동안 화면이 천천히 어두워졌다 밝아짐 (캐릭터는 방 도착 후 걸어감)
        if (UIManager.Instance != null)
        {
            UIManager.Instance.EnsureWarningUI();
            if (UIManager.Instance.blackOverlay != null)
            {
                UIManager.Instance.blackOverlay.gameObject.SetActive(true);

                // 어두워짐
                float inDur = Mathf.Max(0.05f, endingFadeInTime);
                float t = 0f;
                while (t < inDur)
                {
                    t += Time.deltaTime;
                    if (BackgroundChanger.IsEndingArrived)
                    {
                        Vector3 p = transform.position;
                        p.x += endingWalkSpeed * Time.deltaTime;
                        transform.position = p;
                    }
                    UIManager.Instance.blackOverlay.color = new Color(0, 0, 0, Mathf.Clamp01(t / inDur));
                    yield return null;
                }

                // 어두운 상태 유지
                t = 0f;
                while (t < endingDarkHoldTime)
                {
                    t += Time.deltaTime;
                    if (BackgroundChanger.IsEndingArrived)
                    {
                        Vector3 p = transform.position;
                        p.x += endingWalkSpeed * Time.deltaTime;
                        transform.position = p;
                    }
                    UIManager.Instance.blackOverlay.color = new Color(0, 0, 0, 1f);
                    yield return null;
                }

                // 밝아짐
                float outDur = Mathf.Max(0.05f, endingFadeOutTime);
                t = 0f;
                while (t < outDur)
                {
                    t += Time.deltaTime;
                    if (BackgroundChanger.IsEndingArrived)
                    {
                        Vector3 p = transform.position;
                        p.x += endingWalkSpeed * Time.deltaTime;
                        transform.position = p;
                    }
                    UIManager.Instance.blackOverlay.color = new Color(0, 0, 0, 1f - Mathf.Clamp01(t / outDur));
                    yield return null;
                }
                UIManager.Instance.blackOverlay.gameObject.SetActive(false);
            }
        }

        // 2. 화면이 밝아진 뒤 2초 동안만 마저 걸어가고 바로 클리어 UI 표시
        float postTimer = 0f;
        while (postTimer < 2.0f)
        {
            postTimer += Time.deltaTime;
            if (BackgroundChanger.IsEndingArrived && transform.position.x < endingTargetX)
            {
                Vector3 p = transform.position;
                p.x += endingWalkSpeed * Time.deltaTime;
                transform.position = p;
            }
            yield return null;
        }

        // 3. 클리어 UI 표시
        if (GameManager.Instance != null) GameManager.Instance.GameClear();
    }
}
