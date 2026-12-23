using UnityEngine;
using UnityEngine.InputSystem;

public class ParryAndBlock : MonoBehaviour
{
    [Header("Input")]
    public InputAction parryBlockAction; // ตั้งปุ่มเป็น Right Button [Mouse] ใน Inspector

    [Header("References")]
    public SpriteRenderer playerSprite;
    public GameObject blockShieldVisual; // ลาก Parry จาก Hierarchy (ลูกของ WeaponPivot)
    public Transform facingReference;    // ลาก WeaponPivot

    [Header("Timing Settings")]
    public float perfectParryDuration = 0.2f; // 0.2 วิแรก = Perfect Parry (ทำงานทันทีที่กด)
    public float maxHoldDuration = 2.0f;      // กดค้าง Block ได้นานสุดรวม 2.0 วิ
    public float cooldown = 0.4f;             // คูลดาวน์หลังจบท่า

    [Header("Parry & Block Values")]
    public float stunDuration = 3.0f;
    public Color parryColor = Color.cyan;
    [Range(0f, 360f)]
    public float blockAngle = 120f;

    private bool isActive = false;
    private bool isPerfectWindow = false;
    private bool isBlocking = false;
    private float timer = 0f;
    private float nextUseTime = 0f;
    private Color originalColor;

    private void Awake()
    {
        if (playerSprite == null)
        {
            Controller ctrl = GetComponent<Controller>();
            if (ctrl != null && ctrl.bodySprite != null)
                playerSprite = ctrl.bodySprite;
            else
                playerSprite = GetComponent<SpriteRenderer>();
        }

        if (playerSprite != null)
            originalColor = playerSprite.color;
    }

    private void Start()
    {
        if (blockShieldVisual != null)
            blockShieldVisual.SetActive(false);
    }

    private void OnEnable()
    {
        parryBlockAction.Enable();
    }

    private void OnDisable()
    {
        parryBlockAction.Disable();
    }

    private void Update()
    {
        // 1. กดคลิกขวาปุ๊บ -> เปิดทั้ง Perfect Parry และโล่ทันที!
        if (parryBlockAction.WasPressedThisFrame() && !isActive && Time.time >= nextUseTime)
        {
            StartParry();
        }

        // 2. ระหว่างกำลังทำงาน
        if (isActive)
        {
            timer += Time.deltaTime;

            // ช่วงแรก: Perfect Parry (ปล่อยให้ครบ 0.2 วิแม้จะปล่อยเมาส์ไปแล้ว โล่จะโชว์อยู่ด้วย)
            if (isPerfectWindow)
            {
                if (timer >= perfectParryDuration)
                {
                    isPerfectWindow = false;
                    if (playerSprite != null)
                        playerSprite.color = originalColor;

                    // ถ้าย้งกดคลิกขวาค้างอยู่ -> เข้าสู่โหมด Block ต่อเลย (โล่เปิดค้างไว้ต่อ)
                    if (parryBlockAction.IsPressed())
                    {
                        StartBlock();
                    }
                    else
                    {
                        // ถ้าปล่อยไปแล้ว -> จบแค่ Parry และปิดโล่
                        StopAction();
                    }
                }
            }
            // ช่วงหลัง: Block (กดค้าง)
            else if (isBlocking)
            {
                // หยุดทันทีถ้าปล่อยปุ่ม หรือครบ 2.0 วินาที
                if (parryBlockAction.WasReleasedThisFrame() || !parryBlockAction.IsPressed() || timer >= maxHoldDuration)
                {
                    StopAction();
                }
            }
        }
    }

    private void StartParry()
    {
        isActive = true;
        isPerfectWindow = true;
        isBlocking = false;
        timer = 0f;

        // เปิดโล่ขึ้นมาโชว์ทันทีตั้งแต่เฟรมแรกที่กด
        if (blockShieldVisual != null)
            blockShieldVisual.SetActive(true);

        if (playerSprite != null)
            playerSprite.color = parryColor;
    }

    private void StartBlock()
    {
        isBlocking = true;
        if (blockShieldVisual != null)
            blockShieldVisual.SetActive(true);
    }

    private void StopAction()
    {
        isActive = false;
        isPerfectWindow = false;
        isBlocking = false;

        if (playerSprite != null)
            playerSprite.color = originalColor;

        if (blockShieldVisual != null)
            blockShieldVisual.SetActive(false);

        nextUseTime = Time.time + cooldown;
    }

    // เรียกจาก ProjectileL.cs
    public bool TryPerfectParry(ProjectileL projectile)
    {
        if (!isPerfectWindow) return false;

        Debug.Log("PERFECT PARRY! สะท้อนกระสุนกลับ!");
        projectile.Reflect(stunDuration);
        return true;
    }

    // เรียกจาก ProjectileL.cs
    public bool TryBlockProjectile(Vector2 projectilePos)
    {
        if (!isBlocking) return false;

        Vector2 forward = facingReference != null ? (Vector2)facingReference.right : Vector2.right;
        Vector2 dirToProjectile = (projectilePos - (Vector2)transform.position).normalized;
        float angle = Vector2.Angle(forward, dirToProjectile);

        if (angle <= blockAngle * 0.5f)
        {
            Debug.Log("BLOCK กระสุน (กันเฉยๆ)");
            return true;
        }

        return false;
    }

    private void OnDrawGizmosSelected()
    {
        Vector2 forward = facingReference != null ? (Vector2)facingReference.right : Vector2.right;
        float halfAngle = blockAngle * 0.5f;

        Vector3 leftEdge = Quaternion.Euler(0, 0, halfAngle) * forward;
        Vector3 rightEdge = Quaternion.Euler(0, 0, -halfAngle) * forward;

        Gizmos.color = Color.cyan;
        Gizmos.DrawRay(transform.position, leftEdge * 2f);
        Gizmos.DrawRay(transform.position, rightEdge * 2f);
    }
}