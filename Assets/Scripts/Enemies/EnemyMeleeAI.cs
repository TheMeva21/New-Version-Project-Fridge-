using System.Collections;
using UnityEngine;

public class EnemyMeleeAI : MonoBehaviour
{
    [Header("Movement & Detection")]
    public float moveSpeed = 2.5f;
    public float detectRange = 10f;
    public float attackRange = 2.0f;

    [Header("Attack & Visual Effect")]
    public int damage = 1;
    public GameObject attackEffectPrefab;
    public float effectSpawnDistance = 1.0f;
    public float effectLifeSpan = 0.25f;
    public float windupTime = 0.5f;
    public float attackCooldown = 1.5f;
    public Color telegraphColor = Color.yellow;

    [Header("Stun Status & Feedback")]
    public bool isStunned = false;
    public Color stunColor = Color.cyan;
    public float knockbackForce = 3f;
    public float stunShakeAmount = 0.05f;
    public GameObject stunIcon;
    private float stunEndTime = 0f;

    [Header("References")]
    public SpriteRenderer spriteRenderer;
    public float spriteAngleOffset = 90f; // หัว Sprite หันขึ้นบนใช้ -90 | หันขวาใช้ 0 | หันลงใช้ 90 | หันซ้ายใช้ 180

    private Transform player;
    private Rigidbody2D rb;
    private Color originalColor;
    private Vector3 visualStartLocalPos;
    private bool isAttacking = false;
    private float nextAttackTime = 0f;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        if (spriteRenderer == null)
            spriteRenderer = GetComponentInChildren<SpriteRenderer>();

        if (spriteRenderer != null)
        {
            originalColor = spriteRenderer.color;
            visualStartLocalPos = spriteRenderer.transform.localPosition;
        }

        if (stunIcon != null)
            stunIcon.SetActive(false);
    }

    private void Start()
    {
        GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
        if (playerObj != null)
            player = playerObj.transform;
    }

    private void Update()
    {
        // 1. เช็กสถานะ Stun
        if (isStunned)
        {
            if (rb != null)
            {
                rb.linearVelocity = Vector2.Lerp(rb.linearVelocity, Vector2.zero, 10f * Time.deltaTime);
            }

            // สั่นเฉพาะกรณีที่ SpriteRenderer เป็น "ลูก" ของตัวมอน (ถ้าอยู่ตัวเดียวกันจะไม่ดึงตัวมอนวาร์ป)
            if (spriteRenderer != null && spriteRenderer.transform != transform)
            {
                float shakeX = Random.Range(-stunShakeAmount, stunShakeAmount);
                float shakeY = Random.Range(-stunShakeAmount, stunShakeAmount);
                spriteRenderer.transform.localPosition = visualStartLocalPos + new Vector3(shakeX, shakeY, 0f);
            }

            if (Time.time >= stunEndTime)
            {
                isStunned = false;
                if (rb != null) rb.linearVelocity = Vector2.zero;
                if (spriteRenderer != null)
                {
                    spriteRenderer.color = originalColor;
                    if (spriteRenderer.transform != transform)
                        spriteRenderer.transform.localPosition = visualStartLocalPos;
                }
                if (stunIcon != null)
                    stunIcon.SetActive(false);
            }
            return;
        }

        if (player == null || isAttacking) return;

        float dist = Vector2.Distance(transform.position, player.position);
        Vector2 dir = (player.position - transform.position).normalized;

        // 2. เข้าถึงระยะฟัน -> หยุดเดิน หันหน้าตรงทิศ 90 องศา แล้วง้างฟัน!
        if (dist <= attackRange && Time.time >= nextAttackTime)
        {
            if (rb != null) rb.linearVelocity = Vector2.zero;
            FacePlayer90Degrees(dir);
            StartCoroutine(AttackRoutine());
        }
        // 3. เดินไล่ Player
        else if (dist <= detectRange && dist > attackRange)
        {
            if (rb != null)
                rb.linearVelocity = dir * moveSpeed;
            else
                transform.position += (Vector3)(dir * moveSpeed * Time.deltaTime);

            FacePlayer90Degrees(dir);
        }
        else
        {
            if (rb != null) rb.linearVelocity = Vector2.zero;
        }
    }

    private void LateUpdate()
    {
        if (isStunned && spriteRenderer != null)
        {
            // บังคับกระพริบสีสลับ Stun กับสีขาวทับทุกอย่าง (กัน Animator หรือสคริปต์อื่นทับ)
            float flash = Mathf.PingPong(Time.time * 10f, 1f);
            spriteRenderer.color = Color.Lerp(stunColor, Color.white, flash * 0.5f);
        }
    }

    // ฟังก์ชันหมุน Sprite ทีละ 90 องศา (4 ทิศ: บน, ล่าง, ซ้าย, ขวา)
    private void FacePlayer90Degrees(Vector2 dir)
    {
        float angle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
        float snappedAngle = Mathf.Round(angle / 90f) * 90f; // ล็อกมุมเป็น 0, 90, -90, 180
        float finalAngle = snappedAngle + spriteAngleOffset;

        if (rb != null)
        {
            rb.MoveRotation(finalAngle);
        }
        else
        {
            transform.rotation = Quaternion.Euler(0f, 0f, finalAngle);
        }
    }

    private IEnumerator AttackRoutine()
    {
        isAttacking = true;

        if (spriteRenderer != null)
            spriteRenderer.color = telegraphColor;

        yield return new WaitForSeconds(windupTime);

        if (isStunned)
        {
            isAttacking = false;
            yield break;
        }

        if (spriteRenderer != null)
            spriteRenderer.color = originalColor;

        // เสก Prefab เอฟเฟกต์ฟัน
        if (attackEffectPrefab != null && player != null)
        {
            Vector2 dir = (player.position - transform.position).normalized;
            Vector3 spawnPos = transform.position + (Vector3)(dir * effectSpawnDistance);
            float angle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;

            GameObject effectObj = Instantiate(attackEffectPrefab, spawnPos, Quaternion.Euler(0, 0, angle));
            Destroy(effectObj, effectLifeSpan);
        }

        // เช็กดาเมจ -> Parry ได้อย่างเดียว (ติด Stun 3 วิ)
        if (player != null && Vector2.Distance(transform.position, player.position) <= attackRange + 0.4f)
        {
            ParryAndBlock parryBlock = player.GetComponentInParent<ParryAndBlock>();
            bool isParried = false;

            if (parryBlock != null && parryBlock.TryParryMelee(this))
            {
                isParried = true;
            }

            if (!isParried)
            {
                PlayerHealth playerHealth = player.GetComponentInParent<PlayerHealth>();
                if (playerHealth != null)
                    playerHealth.TakeDamage(damage);
            }
        }

        nextAttackTime = Time.time + attackCooldown;
        isAttacking = false;
    }

    public void Stun(float duration)
    {
        isStunned = true;
        isAttacking = false;
        stunEndTime = Time.time + duration;
        StopAllCoroutines();

        if (spriteRenderer != null)
        {
            visualStartLocalPos = spriteRenderer.transform.localPosition;
            spriteRenderer.color = stunColor;
        }

        if (stunIcon != null)
            stunIcon.SetActive(true);

        if (rb != null && player != null)
        {
            Vector2 knockDir = (transform.position - player.position).normalized;
            rb.linearVelocity = Vector2.zero;
            rb.AddForce(knockDir * knockbackForce, ForceMode2D.Impulse);
        }

        Debug.Log($"{gameObject.name} โดน Parry! ติด Stun {duration} วินาที");
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, detectRange);

        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, attackRange);
    }
}