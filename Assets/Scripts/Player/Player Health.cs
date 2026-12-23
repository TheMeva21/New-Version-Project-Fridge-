using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

public class PlayerHealth : MonoBehaviour
{
    [Header("Health Settings")]
    public int maxHealth = 5; // สไตล์ Soul Knight เลือดเป็นหน่วย/หัวใจ
    public int currentHealth;

    [Header("Invincibility (i-frame หลังโดนตี)")]
    public float invincibleDuration = 0.8f;
    private bool isHitInvincible = false;

    [Header("Hit Feedback")]
    public SpriteRenderer spriteRenderer;
    public Color flashColor = Color.red;
    public float flashDuration = 0.1f;

    [Header("References")]
    public Controller playerController; // เอาไว้เช็ก isInvincible ตอน Dash

    private Color originalColor;
    private bool isDead = false;

    private void Awake()
    {
        currentHealth = maxHealth;

        if (playerController == null)
            playerController = GetComponent<Controller>();

        if (spriteRenderer == null)
        {
            // ถ้ามี bodySprite ใน Controller ก็ดึงมาใช้ได้เลย
            if (playerController != null && playerController.bodySprite != null)
                spriteRenderer = playerController.bodySprite;
            else
                spriteRenderer = GetComponent<SpriteRenderer>();
        }

        if (spriteRenderer != null)
            originalColor = spriteRenderer.color;
    }

    public void TakeDamage(int damage)
    {
        // ถ้าตายแล้ว หรือกำลังอมตะ (จาก Dash หรือเพิ่งโดนตีไป) จะไม่รับดาเมจ
        if (isDead || isHitInvincible) return;
        if (playerController != null && playerController.isInvincible) return;

        currentHealth = Mathf.Max(currentHealth - damage, 0);
        Debug.Log($"Player โดนตี! เลือดเหลือ: {currentHealth}/{maxHealth}");

        if (currentHealth <= 0)
        {
            Die();
            return;
        }

        StartCoroutine(InvincibilityRoutine());
    }

    public void Heal(int amount)
    {
        if (isDead) return;
        currentHealth = Mathf.Min(currentHealth + amount, maxHealth);
        Debug.Log($"Player ฮีล! เลือดเหลือ: {currentHealth}/{maxHealth}");
    }

    private IEnumerator InvincibilityRoutine()
    {
        isHitInvincible = true;

        float elapsed = 0f;
        while (elapsed < invincibleDuration)
        {
            if (spriteRenderer != null)
                spriteRenderer.color = flashColor;

            yield return new WaitForSeconds(flashDuration);

            if (spriteRenderer != null)
                spriteRenderer.color = originalColor;

            yield return new WaitForSeconds(flashDuration);

            elapsed += flashDuration * 2f;
        }

        if (spriteRenderer != null)
            spriteRenderer.color = originalColor;

        isHitInvincible = false;
    }

    private void Die()
    {
        isDead = true;
        Debug.Log("Player ตายแล้ว!");

        // ปิดการควบคุมชั่วคราวแล้วรีโหลดฉาก (เอาออกได้ถ้าอยากทำหน้า Game Over เอง)
        if (playerController != null)
            playerController.enabled = false;

        Invoke(nameof(RestartScene), 1.5f);
    }

    private void RestartScene()
    {
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }
}