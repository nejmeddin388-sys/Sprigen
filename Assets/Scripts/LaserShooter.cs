using UnityEngine;

namespace Sprigen
{
    public class LaserShooter : MonoBehaviour
    {
        [SerializeField] private Camera aimCamera;
        [SerializeField] private float range = 40f;
        [SerializeField] private LaserWeaponSystem weaponSystem;
        [SerializeField] private int damage = 1;
        [SerializeField] private LineRenderer laserLine;
        [SerializeField] private float beamDuration = 0.08f;
        [Header("Shot effects")]
        [SerializeField] private GameObject muzzleEffectPrefab;
        [SerializeField] private GameObject impactEffectPrefab;
        [SerializeField] private AudioSource audioSource;
        [SerializeField] private AudioClip shotSound;
        [SerializeField] private AudioClip impactSound;

        private float beamTimer;

        public int HitCount { get; private set; }
        public string LastHitLabel { get; private set; } = "";

        private void Awake()
        {
            if (aimCamera == null)
                aimCamera = Camera.main;

            if (laserLine != null)
                laserLine.enabled = false;
        }

        private void Update()
        {
            if (laserLine == null || !laserLine.enabled) return;

            beamTimer -= Time.deltaTime;
            if (beamTimer <= 0f)
                laserLine.enabled = false;
        }

        // Connect this method to the on-screen FIRE button.
        public void Fire()
        {
            if (aimCamera == null)
            {
                Debug.LogWarning("LaserShooter needs an AR camera reference.");
                return;
            }

            if (weaponSystem != null && !weaponSystem.TryConsumeShot()) return;
            int shotDamage = weaponSystem != null && weaponSystem.Current != null ? weaponSystem.Current.damage : damage;
            float shotRange = weaponSystem != null && weaponSystem.Current != null ? weaponSystem.Current.range : range;
            Vector3 origin = aimCamera.transform.position;
            Vector3 direction = aimCamera.transform.forward;
            Vector3 endPoint = origin + direction * shotRange;

            PlayEffect(muzzleEffectPrefab, origin + direction * 0.25f, aimCamera.transform.rotation);
            if (shotSound != null && audioSource != null)
                audioSource.PlayOneShot(shotSound);

            if (Physics.Raycast(origin, direction, out RaycastHit hit, shotRange))
            {
                endPoint = hit.point;

                bool validTargetHit = false;
                MultiplayerPlayerAvatar multiplayerPlayer =
                    hit.collider.GetComponentInParent<MultiplayerPlayerAvatar>();
                if (multiplayerPlayer != null && !multiplayerPlayer.IsOwner)
                {
                    multiplayerPlayer.RequestDamage(shotDamage);
                    validTargetHit = true;
                    LastHitLabel = "PLAYER";
                }

                TrainingTarget trainingTarget = hit.collider.GetComponentInParent<TrainingTarget>();
                if (trainingTarget != null)
                {
                    trainingTarget.TakeHit(shotDamage);
                    validTargetHit = true;
                    LastHitLabel = "TARGET";
                }

                SoloEnemy soloEnemy = hit.collider.GetComponentInParent<SoloEnemy>();
                if (soloEnemy != null)
                {
                    soloEnemy.TakeHit(shotDamage);
                    validTargetHit = true;
                    LastHitLabel = "ENEMY";
                }

                if (validTargetHit)
                    HitCount++;

                PlayEffect(impactEffectPrefab, hit.point, Quaternion.LookRotation(hit.normal));
                if (impactSound != null && audioSource != null)
                    audioSource.PlayOneShot(impactSound);
            }

            if (laserLine != null)
            {
                laserLine.positionCount = 2;
                laserLine.SetPosition(0, origin);
                laserLine.SetPosition(1, endPoint);
                if (weaponSystem != null && weaponSystem.Current != null)
                {
                    laserLine.startColor = weaponSystem.Current.laserColor;
                    laserLine.endColor = weaponSystem.Current.laserColor;
                }
                laserLine.enabled = true;
                beamTimer = beamDuration;
            }
        }

        private static void PlayEffect(GameObject prefab, Vector3 position, Quaternion rotation)
        {
            if (prefab == null) return;
            GameObject effect = Instantiate(prefab, position, rotation);
            Destroy(effect, 4f);
        }
    }
}