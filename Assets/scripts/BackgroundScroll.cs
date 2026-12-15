using UnityEngine;

public class BackgroundScroll : MonoBehaviour
{
    public float speed = 2f;       // 스크롤 속도
    private float width;           // 배경 한 장의 가로 길이

    void Start()
    {
        width = GetComponent<SpriteRenderer>().bounds.size.x;
    }

    void Update()
    {
        if (GameManager.Instance != null && GameManager.Instance.isGameOver) return;
        if (BackgroundChanger.IsEndingArrived) return;

        transform.Translate(Vector3.left * speed * Time.deltaTime);

        // 엔딩 방 이미지가 화면 정중앙(x <= 0f)에 도착하면 정중앙에 딱 맞추고 스크롤 정지
        if (BackgroundChanger.IsEnding && gameObject.name == "EndingRoomBg" && transform.position.x <= 0f)
        {
            transform.position = new Vector3(0f, transform.position.y, transform.position.z);
            BackgroundChanger.IsEndingArrived = true;
            return;
        }

        // 화면 왼쪽으로 완전히 나가면 오른쪽 끝으로 이동
        if (transform.position.x <= -width)
        {
            transform.position += new Vector3(width * 2f, 0, 0);
        }
    }
}