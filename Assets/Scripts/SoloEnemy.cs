using UnityEngine;

namespace Sprigen
{
    /// <summary>
    /// Simple solo opponent. Moves toward the player and damages the player
    /// through SoloPlayerHealth when close enough.
    /// </summary>
    public class SoloEnemy : MonoBehaviour
    {
        [SerializeField] private int hitPoints = 3;
        [SerializeField] private int pointsOnDefeat = 25;
        [SerializeField] private float moveSpeed = 1.5f;
        [SerializeField] private float attackDistance = 1.6f;
        [SerializeField] private float attackCooldown = 1.2f;
        [SerializeField] private int attackDamage = 10;
        [SerializeField] private float turnSpeed = 6f;

        private Transform player;
        private float attackTimer;

        private void Start()
        {
            Camera mainCamera = Camera.main;
            if (mainCamera != null)
                player = mainCamera.transform;
        }

        private void Update()
        {
            if (player == null)
            {
                Camera mainCamera = Camera.main;
                if (mainCamera != null) player = mainCamera.transform;
                if (player == null) return;
            }

            Vector3 offset = player.position - transform.position;
            offset.y = 0f;
            float distance = offset.magnitude;

            if (distance > 0.05f)
            {
                Quaternion targetRotation = Quaternion.LookRotation(offset.normalized);
                transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, turnSpeed * Time.deltaTime);
            }

            if (distance > attackDistance)
            {
                transform.position += offset.normalized * moveSpeed * Time.deltaTime;
                return;
            }

            attackTimer -= Time.deltaTime;
            if (attackTimer <= 0f)
            {
                SoloPlayerHealth health = player.GetComponentInParent<SoloPlayerHealth>();
                if (health != null) health.TakeDamage(attackDamage);
                attackTimer = attackCooldown;
            }
        }

        public void TakeHit(int damage)
        {
            hitPoints -= Mathf.Max(1, damage);
            if (hitPoints > 0) return;

            if (SoloWaveManager.Instance != null)
                SoloWaveManager.Instance.EnemyDefeated(pointsOnDefeat);

            Destroy(gameObject);
        }
    }
}