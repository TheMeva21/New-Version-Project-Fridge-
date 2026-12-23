using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// ShootingController ฉบับป้องกัน MemLeak และล็อกคูลดาวน์ไม่ให้ยิงรัวเกินไป
/// </summary>
public class ShootingController : MonoBehaviour
{
    [Header("GameObject/Component References")]
    public GameObject projectilePrefab = null;
    public Transform projectileHolder = null;

    [Header("Input Settings, Actions, & Controls")]
    public bool isPlayerControlled = false;
    public InputAction fireAction;

    [Header("Firing Settings")]
    [Tooltip("เวลาหน่วงระหว่างนัด (วินาที) - ล็อกขั้นต่ำไว้ที่ 0.5 วินาทีกันยิงรัว")]
    public float fireRate = 1.5f;
    public float projectileSpread = 1.0f;

    [Header("Anti-MemLeak Settings")]
    [Tooltip("เวลาลบกระสุนทิ้งอัตโนมัติ (วินาที)")]
    public float projectileLifeTime = 3.0f;
    [Tooltip("จำกัดจำนวนกระสุนสูงสุดใน ProjectileHolder กันค้าง/MemLeak")]
    public int maxActiveProjectiles = 10;

    [Header("Effects")]
    public GameObject fireEffect;
    public float fireEffectDestroyTime = 0.5f;

    private float nextFireTime = 0f;

    private void OnEnable()
    {
        fireAction.Enable();
    }

    private void OnDisable()
    {
        fireAction.Disable();
    }

    private void Start()
    {
        // บังคับรีเซ็ตคูลดาวน์ตอนเริ่มเกม (กันยิงทันทีเฟรมแรก)
        nextFireTime = Time.time + Mathf.Max(fireRate, 0.5f);

        if (projectileHolder == null)
        {
            GameObject holder = GameObject.Find("ProjectileHolder");
            if (holder != null)
            {
                projectileHolder = holder.transform;
            }
            else
            {
                // สร้างให้อัตโนมัติถ้ายังไม่มี จะได้นับจำนวนกระสุนกัน MemLeak ได้
                GameObject newHolder = new GameObject("ProjectileHolder");
                projectileHolder = newHolder.transform;
            }
        }
    }

    private void Update()
    {
        if (isPlayerControlled)
        {
            if (fireAction.ReadValue<float>() >= 1f)
            {
                Fire();
            }
        }
    }

    public void Fire()
    {
        // 1. เช็คคูลดาวน์ด้วย Time.time (ล็อกขั้นต่ำ 0.5 วิ กันเผลอตั้ง 0 ใน Inspector)
        float safeCooldown = Mathf.Max(fireRate, 0.5f);
        if (Time.time < nextFireTime) return;

        // 2. เช็คจำนวนกระสุนในฉาก ถ้าเกิน maxActiveProjectiles จะไม่เสกเพิ่ม
        if (projectileHolder != null && projectileHolder.childCount >= maxActiveProjectiles)
        {
            return;
        }

        // 3. เสกกระสุนและเอฟเฟกต์
        SpawnProjectile();

        if (fireEffect != null)
        {
            GameObject fx = Instantiate(fireEffect, transform.position, transform.rotation, null);
            Destroy(fx, fireEffectDestroyTime);
        }

        // 4. ตั้งเวลานัดถัดไป
        nextFireTime = Time.time + safeCooldown;
    }

    public void SpawnProjectile()
    {
        if (projectilePrefab == null) return;

        // ป้องกันกรณีเผลอลากตัว Enemy เองมาใส่ในช่อง Projectile Prefab (จะทำให้เสกตัวเองซ้อนกันไม่รู้จบ!)
        if (projectilePrefab == gameObject)
        {
            Debug.LogError("ห้ามใส่ตัว Enemy เองในช่อง Projectile Prefab! จะเกิด MemLeak ทันที");
            return;
        }

        GameObject projectileGameObject = Instantiate(projectilePrefab, transform.position, transform.rotation, null);

        // สุ่มการกระจาย
        Vector3 rotationEulerAngles = projectileGameObject.transform.rotation.eulerAngles;
        rotationEulerAngles.z += Random.Range(-projectileSpread, projectileSpread);
        projectileGameObject.transform.rotation = Quaternion.Euler(rotationEulerAngles);

        // ยัดใส่ ProjectileHolder เพื่อนับจำนวน
        if (projectileHolder != null)
        {
            projectileGameObject.transform.SetParent(projectileHolder);
        }

        // ลบทิ้งอัตโนมัติเมื่อครบเวลา
        Destroy(projectileGameObject, projectileLifeTime);
    }
}