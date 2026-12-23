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
        [Header("Visual effects")]
        [SerializeField] private GameObject hitEffectPrefab;
        [SerializeField] private GameObject defeatEffectPrefab;
        [SerializeField] private AudioSource audioSource;
        [SerializeField] private AudioClip hitSound;
        [SerializeField] private AudioClip defeatSound;

        private Transform player;
        private float attackTimer;
        private bool defeated;

        private void Start()
        {
            Camera mainCamera = Camera.main;
            if (mainCamera != null)
                player = mainCamera.transform;
        }

        private void Update()
        {
            if (defeated) return;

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
            if (defeated) return;

            hitPoints -= Mathf.Max(1, damage);
            if (hitPoints > 0)
            {
                PlayEffect(hitEffectPrefab);
                PlaySound(hitSound);
                return;
            }

            defeated = true;
            PlayEffect(defeatEffectPrefab);
            PlaySound(defeatSound);

            if (SoloWaveManager.Instance != null)
                SoloWaveManager.Instance.EnemyDefeated(pointsOnDefeat);

            Destroy(gameObject);
        }

        private void PlayEffect(GameObject prefab)
        {
            if (prefab == null) return;
            GameObject effect = Instantiate(prefab, transform.position + Vector3.up, Quaternion.identity);
            Destroy(effect, 4f);
        }

        private void PlaySound(AudioClip clip)
        {
            if (clip != null && audioSource != null)
                audioSource.PlayOneShot(clip);
        }
    }
}