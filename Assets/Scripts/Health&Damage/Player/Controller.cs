using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

public class Controller : MonoBehaviour
{
    [Header("Movement")]
    public Rigidbody2D rb;
    public float moveSpeed = 7f;
    public InputAction moveAction;

    [Header("Dash Settings")]
    public InputAction dashAction;       // ตั้งปุ่มเป็น Left Shift ใน Inspector
    public float dashSpeed = 18f;        // ความเร็วตอนพุ่ง
    public float dashDuration = 0.18f;   // ระยะเวลาที่พุ่ง (วินาที)
    public float dashCooldown = 0.8f;    // คูลดาวน์ก่อนพุ่งได้อีกครั้ง
    public bool isInvincible = false;    // เอาไว้ให้สคริปต์ศัตรู/กระสุนเช็คตอนชน
    public TrailRenderer dashTrail;      // ลาก TrailRenderer ของตัวละครมาใส่ตรงนี้

    [Header("Soul Knight Aiming")]
    public SpriteRenderer bodySprite;     // ลากรูปตัวละครมาใส่
    public Transform weaponPivot;         // ลากจุดหมุนอาวุธมาใส่
    public SpriteRenderer weaponSprite;   // ลากรูปอาวุธมาใส่
    public float autoAimRange = 3.5f;     // ปรับระยะให้เหมาะกับสายตีใกล้
    public LayerMask enemyLayer;          // เลือก Layer ของศัตรู

    [Header("Melee Attack")]
    public Transform attackPoint;         // จุดโจมตีด้านหน้าอาวุธ (ลูกของ WeaponPivot)
    public float attackRange = 1.2f;      // รัศมีวงฟัน
    public int attackDamage = 10;         // ดาเมจ
    public float attackCooldown = 0.35f;  // คูลดาวน์การฟัน
    public InputAction attackAction;      // ปุ่มโจมตี (เช่น Mouse Left Button หรือ J)
    public GameObject slashEffectPrefab;  // ลาก Prefab เอฟเฟกต์ฟันมาใส่ตรงนี้
    public float slashOffset = 0.8f;      // ปรับระยะดันเอฟเฟกต์ออกไปข้างหน้า
    public float effectDestroyTime = 0.3f; // เวลาที่จะลบเอฟเฟกต์ทิ้ง

    private Vector2 moveInput;
    private Vector2 facingDirection = Vector2.right;
    private float nextAttackTime = 0f;

    // ตัวแปรคุม Dash
    private bool isDashing = false;
    private float nextDashTime = 0f;
    private Vector2 dashDirection;

    private void Awake()
    {
        if (rb == null)
            rb = GetComponent<Rigidbody2D>();

        // ปิดเส้น Trail ไว้ก่อนตอนเริ่มเกม (เผื่อลืมปิดใน Inspector)
        if (dashTrail != null)
            dashTrail.emitting = false;
    }

    private void OnEnable()
    {
        moveAction.Enable();
        attackAction.Enable();
        dashAction.Enable();
    }

    private void OnDisable()
    {
        moveAction.Disable();
        attackAction.Disable();
        dashAction.Disable();
    }

    private void Update()
    {
        // 1. อ่านค่าการเดิน
        moveInput = moveAction.ReadValue<Vector2>();

        // 2. เช็คการกด Dash
        if (dashAction.WasPressedThisFrame() && !isDashing && Time.time >= nextDashTime)
        {
            StartCoroutine(Dash());
        }

        // 3. หาเป้าหมายและหมุนอาวุธ
        Transform nearestEnemy = FindNearestEnemy();
        Vector2 aimDir;

        if (nearestEnemy != null)
        {
            Vector3 pivotPos = weaponPivot != null ? weaponPivot.position : transform.position;
            aimDir = (nearestEnemy.position - pivotPos).normalized;
        }
        else
        {
            if (moveInput.sqrMagnitude > 0.01f)
            {
                facingDirection = moveInput.normalized;
            }
            aimDir = facingDirection;
        }

        HandleAimAndFlip(aimDir);

        // 4. เช็คการกดโจมตี
        CheckMeleeInput();
    }

    private void FixedUpdate()
    {
        if (rb == null) return;

        if (isDashing)
        {
            rb.linearVelocity = dashDirection * dashSpeed;
        }
        else
        {
            rb.linearVelocity = moveInput.normalized * moveSpeed;
        }
    }

    private IEnumerator Dash()
    {
        isDashing = true;
        isInvincible = true;

        dashDirection = moveInput.sqrMagnitude > 0.01f ? moveInput.normalized : facingDirection;

        // เปิดเส้น Trail ตอนเริ่มพุ่ง
        if (dashTrail != null)
        {
            dashTrail.Clear();        // ล้างเส้นเก่าทิ้งกันเส้นกระโดด
            dashTrail.emitting = true;
        }

        if (bodySprite != null)
        {
            Color c = bodySprite.color;
            c.a = 0.5f;
            bodySprite.color = c;
        }

        yield return new WaitForSeconds(dashDuration);

        // ปิดเส้น Trail ตอนพุ่งจบ
        if (dashTrail != null)
        {
            dashTrail.emitting = false;
        }

        if (bodySprite != null)
        {
            Color c = bodySprite.color;
            c.a = 1f;
            bodySprite.color = c;
        }

        isDashing = false;
        isInvincible = false;
        nextDashTime = Time.time + dashCooldown;
    }

    private Transform FindNearestEnemy()
    {
        Collider2D[] hits = Physics2D.OverlapCircleAll(transform.position, autoAimRange, enemyLayer);
        Transform closest = null;
        float minDistance = Mathf.Infinity;

        foreach (Collider2D hit in hits)
        {
            float dist = Vector2.Distance(transform.position, hit.transform.position);
            if (dist < minDistance)
            {
                minDistance = dist;
                closest = hit.transform;
            }
        }
        return closest;
    }

    private void HandleAimAndFlip(Vector2 dir)
    {
        bool isLookingLeft = dir.x < 0;

        if (weaponPivot != null)
        {
            float angle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
            weaponPivot.rotation = Quaternion.Euler(0, 0, angle);

            Vector3 pivotLocalPos = weaponPivot.localPosition;
            pivotLocalPos.x = isLookingLeft ? -Mathf.Abs(pivotLocalPos.x) : Mathf.Abs(pivotLocalPos.x);
            weaponPivot.localPosition = pivotLocalPos;
        }

        if (bodySprite != null)
            bodySprite.flipX = isLookingLeft;

        if (weaponSprite != null)
            weaponSprite.flipY = isLookingLeft;
    }

    private void CheckMeleeInput()
    {
        if (Time.time >= nextAttackTime && attackAction.WasPressedThisFrame())
        {
            MeleeAttack();
            nextAttackTime = Time.time + attackCooldown;
        }
    }

    private void MeleeAttack()
    {
        if (attackPoint == null) return;

        if (slashEffectPrefab != null)
        {
            Quaternion spawnRot = weaponPivot != null ? weaponPivot.rotation : Quaternion.identity;
            Vector3 forwardDir = weaponPivot != null ? weaponPivot.right : Vector3.right;
            Vector3 spawnPos = attackPoint.position + (forwardDir * slashOffset);

            GameObject slash = Instantiate(slashEffectPrefab, spawnPos, spawnRot, transform);

            if (weaponSprite != null && weaponSprite.flipY)
            {
                Vector3 scale = slash.transform.localScale;
                scale.y *= -1;
                slash.transform.localScale = scale;
            }

            Destroy(slash, effectDestroyTime);
        }

        Collider2D[] hitEnemies = Physics2D.OverlapCircleAll(attackPoint.position, attackRange);

        foreach (Collider2D enemy in hitEnemies)
        {
            if (attackPoint == null)
            {
                Debug.LogWarning("ลืมใส่ AttackPoint!");
                return;
            }
            Debug.Log("ฟันโดน: " + enemy.name);
            EnemyHealth enemyHealth = enemy.GetComponent<EnemyHealth>();
            if (enemyHealth != null)
            {
                enemyHealth.TakeDamage(attackDamage, transform.position);
            }
        }
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, autoAimRange);

        if (attackPoint != null)
        {
            Gizmos.color = Color.red;
            Gizmos.DrawWireSphere(attackPoint.position, attackRange);
        }
    }
}