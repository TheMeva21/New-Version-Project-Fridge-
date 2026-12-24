using UnityEngine;

public class AttackEffect : MonoBehaviour
{
    [Header("Effect Stats (อิงดาเมจจาก Prefab นี้ได้เลย)")]
    public int damage = 1;
    public float lifeSpan = 0.25f;

    [Header("Owner Info (โค้ดคนฟันจะส่งค่ามาให้เอง)")]
    public bool isPlayerAttack = false;
    public EnemyMeleeAI enemyOwner;

    private bool hasHitTarget = false; // กันฟันโดนเป้าหมายเดิมรัวๆ ในเฟรมเดียว

    private void Start()
    {
        Destroy(gameObject, lifeSpan);
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (hasHitTarget) return;

        // กรณีเป็น Player ฟัน -> ไปตี Enemy
        if (isPlayerAttack)
        {
            EnemyHealth enemyHealth = other.GetComponentInParent<EnemyHealth>();
            if (enemyHealth != null)
            {
                enemyHealth.TakeDamage(damage, transform.position);
                hasHitTarget = true;
            }
            return;
        }

        // กรณีเป็น ศัตรู ฟัน -> ไปตี Player (รองรับ Parry & Block!)
        if (other.CompareTag("Player"))
        {
            hasHitTarget = true;

            ParryAndBlock parryBlock = other.GetComponentInParent<ParryAndBlock>();
            if (parryBlock != null)
            {
                // 1. Perfect Parry (0.2 วิแรก) -> ศัตรูติด Stun 3 วิ!
                if (parryBlock.TryParryMelee(enemyOwner))
                    return;

                // 2. Normal Block -> กันดาเมจได้
                if (parryBlock.TryBlockMelee(transform.position))
                    return;
            }

            // 3. ไม่ได้กัน -> Player โดนดาเมจตามค่าบน Prefab
            PlayerHealth playerHealth = other.GetComponentInParent<PlayerHealth>();
            if (playerHealth != null)
            {
                playerHealth.TakeDamage(damage);
            }
        }
    }
}