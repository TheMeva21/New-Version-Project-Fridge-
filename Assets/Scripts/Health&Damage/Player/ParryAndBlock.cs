using UnityEngine;
using UnityEngine.InputSystem;

public class ParryAndBlock : MonoBehaviour
{
    [Header("Input")]
    public InputAction parryBlockAction; // ตั้งปุ่มเป็น Right Button [Mouse] ใน Inspector

    [Header("References")]
    public SpriteRenderer playerSprite;
    public GameObject blockShieldVisual; // ลาก Parry จาก Hierarchy (ลูกของ WeaponPivot)

    [Header("Timing Settings")]
    public float parryDuration = 0.2f; // ระยะเวลาเปิดหน้าต่าง Parry
    public float cooldown = 0.4f;      // คูลดาวน์หลังจบ Parry

    [Header("Parry Values")]
    public float stunDuration = 3.0f;
    public Color parryColor = Color.cyan;

    private bool isParrying = false;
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
        // กดคลิกขวา -> เปิด Parry ทันที
        if (parryBlockAction.WasPressedThisFrame() && !isParrying && Time.time >= nextUseTime)
        {
            StartParry();
        }

        // นับเวลาถอยหลังปิด Parry
        if (isParrying)
        {
            timer += Time.deltaTime;
            if (timer >= parryDuration)
            {
                StopParry();
            }
        }
    }

    private void StartParry()
    {
        isParrying = true;
        timer = 0f;

        if (blockShieldVisual != null)
            blockShieldVisual.SetActive(true);

        if (playerSprite != null)
            playerSprite.color = parryColor;
    }

    private void StopParry()
    {
        isParrying = false;

        if (playerSprite != null)
            playerSprite.color = originalColor;

        if (blockShieldVisual != null)
            blockShieldVisual.SetActive(false);

        nextUseTime = Time.time + cooldown;
    }

    // เรียกจาก ProjectileL.cs -> ลบกระสุนทิ้งเฉยๆ
    public bool TryPerfectParry(ProjectileL projectile)
    {
        if (!isParrying) return false;

        Debug.Log("PARRY กระสุน! ลบกระสุนทิ้ง");
        if (projectile != null)
        {
            Destroy(projectile.gameObject);
        }
        return true;
    }

    // คงฟังก์ชันนี้ไว้คืนค่า false กัน Error ในกรณีที่ไฟล์อื่นยังเรียกใช้อยู่
    public bool TryBlockProjectile(Vector2 projectilePos) => false;

    // เรียกจาก EnemyMeleeAI.cs -> ทำให้ศัตรูติด Stun
    public bool TryParryMelee(EnemyMeleeAI attacker)
    {
        if (!isParrying) return false;

        Debug.Log("PARRY การตีใกล้! ศัตรูติด Stun!");
        if (attacker != null)
        {
            attacker.Stun(stunDuration);
        }
        return true;
    }

    public bool TryBlockMelee(Vector2 attackerPos) => false;
}