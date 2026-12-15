using System.Collections;
using UnityEngine;

public class BackgroundChanger : MonoBehaviour
{
    public static int Stage = 0;                    // 업사이드다운 배경에 들어간 횟수
    public static bool IsEvolveBackground = false;  // 지금 업사이드다운 배경인지
    public static bool IsEnding = false;            // 마지막 몬스터 이후 동료 방 엔딩 진행 중인지
    public static bool IsEndingArrived = false;     // 동료 방이 화면 중앙에 도착해 멈췄는지

    public SpriteRenderer[] backgrounds;
    public Sprite[] sprites;
    public float interval = 30f;

    [Header("엔딩 방 위치 미세 조정 (인스펙터에서 조절)")]
    public Vector2 endingOffset = Vector2.zero;

    private int index = 0;
    private float timer = 0f;
    private bool isTransitioning = false;

    void Start()
    {
        Stage = 0;
        IsEvolveBackground = false;
        IsEnding = false;
        IsEndingArrived = false;
        index = 0;
        timer = 0f;
        isTransitioning = false;
        Apply();
    }

    void Update()
    {
        if (GameManager.Instance != null && GameManager.Instance.isGameOver) return;
        if (IsEnding) return;

        if (isTransitioning) return; // 암전 연출 중에는 타이머 대기

        timer += Time.deltaTime;

        // 마지막 몬스터(Stage 3: 웜)까지 지나고 원본 배경으로 복귀하자마자 시간 대기 없이 바로 다음 칸에 엔딩 방을 이어 붙임!
        if (index == 0 && Stage >= 3)
        {
            StartEndingRoomScroll();
            return;
        }

        // 일반 배경(index 0)에서 업사이드다운 배경으로 넘어가기 전 3회 암전 깜빡임 연출 시작 (2.4초 전)
        float warningLeadTime = 2.4f;
        if (index == 0 && timer >= (interval - warningLeadTime))
        {
            isTransitioning = true;
            StartCoroutine(TransitionToUpsideDown());
        }
        else if (index != 0 && timer >= interval)
        {
            // 업사이드다운 배경에서 다시 일반 배경으로 복귀할 때
            timer = 0f;
            index = 0;
            IsEvolveBackground = false;
            Apply();
        }
    }

    IEnumerator TransitionToUpsideDown()
    {
        // 텍스트 없이 화면만 서서히 3회 검정으로 깜빡이며 전환
        if (UIManager.Instance != null)
        {
            yield return StartCoroutine(UIManager.Instance.PlayWarningSequence(() =>
            {
                // 3번째 암전 타이밍에 배경 및 진화 단계 교체!
                index = 1;
                IsEvolveBackground = true;
                Stage++;
                Apply();
            }));
        }
        else
        {
            yield return new WaitForSeconds(2.4f);
            index = 1;
            IsEvolveBackground = true;
            Stage++;
            Apply();
        }

        timer = 0f;
        isTransitioning = false;
    }

    void Apply()
    {
        if (sprites == null || sprites.Length == 0) return;
        if (index >= sprites.Length) index = 0;

        foreach (var sr in backgrounds)
        {
            if (sr != null)
                sr.sprite = sprites[index];
        }
    }

    void StartEndingRoomScroll()
    {
        IsEnding = true;

        // 방 들어가는 부분에서는 이미 나와있던 몬스터와 거미도 모두 제거
        foreach (var gm in Object.FindObjectsByType<GroundMonster>(FindObjectsSortMode.None))
        {
            Destroy(gm.gameObject);
        }
        foreach (var sp in Object.FindObjectsByType<SwingingSpider>(FindObjectsSortMode.None))
        {
            Destroy(sp.gameObject);
        }
        Sprite endingSprite = Resources.Load<Sprite>("EndingRoom");
        if (endingSprite == null)
        {
            Texture2D tex = Resources.Load<Texture2D>("EndingRoom");
            if (tex != null)
            {
                endingSprite = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f);
            }
        }
        if (endingSprite == null)
        {
            IsEndingArrived = true;
            return;
        }

        // 현재 오른쪽에 있는 배경을 동료 방 이미지로 교체하고, 왼쪽 배경의 오른쪽 끝에 정확히 이어 붙임
        SpriteRenderer leftBg = null;
        SpriteRenderer rightBg = null;
        float minX = float.MaxValue;
        float maxX = float.MinValue;
        foreach (var sr in backgrounds)
        {
            if (sr == null) continue;
            if (sr.transform.position.x < minX) { minX = sr.transform.position.x; leftBg = sr; }
            if (sr.transform.position.x > maxX) { maxX = sr.transform.position.x; rightBg = sr; }
        }

        if (rightBg != null)
        {
            rightBg.sprite = endingSprite;
            float newW = rightBg.sprite.bounds.size.x;
            float newH = rightBg.sprite.bounds.size.y;
            if (newW > 0 && newH > 0)
            {
                Camera cam = Camera.main;
                float targetH = (leftBg != null) ? leftBg.bounds.size.y : ((cam != null) ? cam.orthographicSize * 2f : rightBg.bounds.size.y);
                float camW = (cam != null) ? targetH * cam.aspect : rightBg.bounds.size.x;
                rightBg.transform.localScale = new Vector3(camW / newW, targetH / newH, 1f);
            }
            if (leftBg != null && leftBg != rightBg)
            {
                // 왼쪽 배경의 오른쪽 끝에 딱 이어 붙임 + 인스펙터 오프셋 적용
                float targetX = leftBg.transform.position.x + (leftBg.bounds.size.x * 0.5f) + (rightBg.bounds.size.x * 0.5f) - 0.05f + endingOffset.x;
                rightBg.transform.position = new Vector3(targetX, leftBg.transform.position.y + endingOffset.y, rightBg.transform.position.z);
            }
            rightBg.gameObject.name = "EndingRoomBg";
        }
    }
}
