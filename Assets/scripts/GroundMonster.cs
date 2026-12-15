using UnityEngine;

public class GroundMonster : MonoBehaviour
{
    public float speed = 4f;   // 왼쪽으로 달려오는 속도
    public int damage = 1;     // 슬라임: 1, ooze: 2, 쥐: 3, worm: 4

    void Update()
    {
        if (GameManager.Instance != null && GameManager.Instance.isGameOver) return;

        transform.Translate(Vector3.left * speed * Time.deltaTime, Space.World);

        if (transform.position.x < -15f)
            Destroy(gameObject);
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (other.CompareTag("Player"))
        {
            Animator anim = other.GetComponent<Animator>();
            if (anim != null) anim.SetTrigger("Hit");   // 피격 애니메이션

            if (GameManager.Instance != null)
            {
                GameManager.Instance.TakeDamage(damage);
            }

            Destroy(gameObject);
        }
    }
}
