using UnityEngine;

public class EnemyShooterAI : MonoBehaviour
{
    public ShootingController shootingController;
    public float detectRange = 12f;
    public float aimOffsetAngle = 0f;

    [Header("Stun Status")]
    public bool isStunned = false;
    private float stunEndTime = 0f;

    private Transform player;

    private void Start()
    {
        if (shootingController == null)
            shootingController = GetComponent<ShootingController>();

        GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
        if (playerObj != null)
            player = playerObj.transform;
    }

    private void Update()
    {
        // เช็กระยะเวลา Stun
        if (isStunned)
        {
            if (Time.time >= stunEndTime)
            {
                isStunned = false;
                Debug.Log($"{gameObject.name} หายจาก Stun แล้ว");
            }
            else
            {
                return; // ถ้ายังติด Stun อยู่ ให้หยุดหมุนและหยุดยิง
            }
        }

        if (player == null || shootingController == null) return;

        float dist = Vector2.Distance(transform.position, player.position);
        if (dist <= detectRange)
        {
            Vector2 dir = (player.position - transform.position).normalized;
            float angle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;

            shootingController.transform.rotation = Quaternion.Euler(0, 0, angle + aimOffsetAngle);
            shootingController.Fire();
        }
    }

    public void Stun(float duration)
    {
        isStunned = true;
        stunEndTime = Time.time + duration;
        Debug.Log($"{gameObject.name} โดน Parry! ติด Stun {duration} วินาที");
    }
}