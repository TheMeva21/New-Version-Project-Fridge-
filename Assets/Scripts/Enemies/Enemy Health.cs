using System.Collections;
using UnityEngine;

public class EnemyHealth : MonoBehaviour
{
    [Header("Health Settings")]
    public int maxHealth = 30;
    public int currentHealth;

    [Header("Hit Feedback")]
    public SpriteRenderer spriteRenderer;
    public Color flashColor = Color.white; // หรือเปลี่ยนเป็น Color.red ก็ได้
    public float flashDuration = 0.08f;

    [Header("Knockback (Optional)")]
    public float knockbackForce = 4f;
    public float knockbackDuration = 0.1f;

    [Header("Death Effect (Optional)")]
    public GameObject deathEffectPrefab;
    public float deathEffectDestroyTime = 0.5f;

    private Color originalColor;
    private Rigidbody2D rb;
    private bool isDead = false;

    private void Awake()
    {
        currentHealth = maxHealth;
        rb = GetComponent<Rigidbody2D>();

        if (spriteRenderer == null)
            spriteRenderer = GetComponent<SpriteRenderer>();

        if (spriteRenderer != null)
            originalColor = spriteRenderer.color;
    }

    // ฟังก์ชันรับดาเมจ (ส่งจุดที่โจมตีมาด้วยได้ เผื่อใช้คำนวณแรงกระเด็น)
    public void TakeDamage(int damage, Vector2? hitSourcePosition = null)
    {
        if (isDead) return;

        currentHealth -= damage;
        Debug.Log($"{gameObject.name} โดนตี! เลือดเหลือ: {currentHealth}/{maxHealth}");

        // กระพริบสีตอนโดนตี
        if (spriteRenderer != null)
        {
            StopAllCoroutines();
            StartCoroutine(HitFlash());
        }

        // กระเด็นถอยหลัง (ถ้ามี Rigidbody2D และส่งตำแหน่งคนตีมา)
        if (rb != null && hitSourcePosition.HasValue && knockbackForce > 0f)
        {
            Vector2 knockDir = ((Vector2)transform.position - hitSourcePosition.Value).normalized;
            StartCoroutine(ApplyKnockback(knockDir));
        }

        if (currentHealth <= 0)
        {
            Die();
        }
    }

    private IEnumerator HitFlash()
    {
        spriteRenderer.color = flashColor;
        yield return new WaitForSeconds(flashDuration);
        spriteRenderer.color = originalColor;
    }

    private IEnumerator ApplyKnockback(Vector2 dir)
    {
        rb.AddForce(dir * knockbackForce, ForceMode2D.Impulse);
        yield return new WaitForSeconds(knockbackDuration);
        rb.linearVelocity = Vector2.zero;
    }

    private void Die()
    {
        isDead = true;

        if (deathEffectPrefab != null)
        {
            GameObject fx = Instantiate(deathEffectPrefab, transform.position, Quaternion.identity);
            Destroy(fx, deathEffectDestroyTime);
        }

        Debug.Log($"{gameObject.name} ตายแล้ว!");
        Destroy(gameObject);
    }
}