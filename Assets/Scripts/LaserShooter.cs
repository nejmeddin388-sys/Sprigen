using UnityEngine;

namespace Sprigen
{
    public class LaserShooter : MonoBehaviour
    {
        [SerializeField] private Camera aimCamera;
        [SerializeField] private float range = 40f;
        [SerializeField] private int damage = 1;
        [SerializeField] private LineRenderer laserLine;
        [SerializeField] private float beamDuration = 0.08f;

        private float beamTimer;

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

            Vector3 origin = aimCamera.transform.position;
            Vector3 direction = aimCamera.transform.forward;
            Vector3 endPoint = origin + direction * range;

            if (Physics.Raycast(origin, direction, out RaycastHit hit, range))
            {
                endPoint = hit.point;

                TrainingTarget trainingTarget = hit.collider.GetComponentInParent<TrainingTarget>();
                if (trainingTarget != null)
                    trainingTarget.TakeHit(damage);

                SoloEnemy soloEnemy = hit.collider.GetComponentInParent<SoloEnemy>();
                if (soloEnemy != null)
                    soloEnemy.TakeHit(damage);
            }

            if (laserLine != null)
            {
                laserLine.positionCount = 2;
                laserLine.SetPosition(0, origin);
                laserLine.SetPosition(1, endPoint);
                laserLine.enabled = true;
                beamTimer = beamDuration;
            }
        }
    }
}