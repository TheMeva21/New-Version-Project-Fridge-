using UnityEngine;

public class ProjectileL : MonoBehaviour
{
    [Header("Movement & Lifetime")]
    public float projectileSpeed = 3.0f;
    public float lifeSpan = 4.0f;

    [Header("Damage & Owner")]
    public int damage = 1;
    public int reflectedDamage = 20; // ดาเมจตอนสะท้อนกลับไปโดนศัตรู
    public EnemyShooterAI owner;

    [Header("Reflect Settings")]
    public bool isReflected = false;
    public float reflectedSpeedMultiplier = 2.0f;
    public Color reflectedColor = Color.cyan;

    private SpriteRenderer spriteRenderer;

    private void Awake()
    {
        spriteRenderer = GetComponent<SpriteRenderer>();
    }

    private void Start()
    {
        Destroy(gameObject, lifeSpan);
    }

    private void Update()
    {
        transform.position += transform.up * projectileSpeed * Time.deltaTime;
    }

    public void Reflect(float stunDuration)
    {
        if (isReflected) return;
        isReflected = true;

        // 1. หันหัวกลับไปหาคนยิง (ถ้ามี owner) ไม่งั้นก็กลับหลังหัน 180 องศา
        if (owner != null)
        {
            Vector2 dir = (owner.transform.position - transform.position).normalized;
            float angle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg - 90f; // -90 เพราะกระสุนพุ่งตาม transform.up
            transform.rotation = Quaternion.Euler(0, 0, angle);
        }
        else
        {
            transform.Rotate(0, 0, 180f);
        }

        // 2. เร่งความเร็วและเปลี่ยนสีกระสุน
        projectileSpeed *= reflectedSpeedMultiplier;
        if (spriteRenderer != null)
            spriteRenderer.color = reflectedColor;

        // 3. รีเซ็ตเวลาลบตัวเอง
        CancelInvoke();
        Destroy(gameObject, 3f);
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        // ชนกำแพง/สิ่งก่อสร้าง (Tag: Stucture) -> ลบกระสุนทิ้งทันที
        if (other.CompareTag("Stucture"))
        {
            Destroy(gameObject);
            return;
        }

        // กรณีกระสุนถูกสะท้อนแล้ว -> ชนศัตรูเพื่อทำดาเมจ + Stun!
        if (isReflected)
        {
            EnemyHealth enemyHealth = other.GetComponentInParent<EnemyHealth>();
            if (enemyHealth != null)
            {
                enemyHealth.TakeDamage(reflectedDamage, transform.position);

                EnemyShooterAI enemyAI = other.GetComponentInParent<EnemyShooterAI>();
                if (enemyAI != null)
                    enemyAI.Stun(3.0f);

                Destroy(gameObject);
            }
            return;
        }

        // กรณีกระสุนศัตรูตามปกติ -> ชน Player
        if (other.CompareTag("Player"))
        {
            ParryAndBlock parryBlock = other.GetComponentInParent<ParryAndBlock>();
            if (parryBlock != null)
            {
                // 1. เช็ก Perfect Parry (0.2 วิแรก) -> สะท้อนกระสุนกลับ!
                if (parryBlock.TryPerfectParry(this))
                {
                    return;
                }

                // 2. เช็ก Normal Block (0.8 วิหลัง) -> กันทิ้งเฉยๆ
                if (parryBlock.TryBlockProjectile(transform.position))
                {
                    Destroy(gameObject);
                    return;
                }
            }

            // 3. ไม่ได้กัน -> รับดาเมจตามปกติ
            PlayerHealth playerHealth = other.GetComponentInParent<PlayerHealth>();
            if (playerHealth != null)
            {
                playerHealth.TakeDamage(damage);
            }

            Destroy(gameObject);
        }
    }
}