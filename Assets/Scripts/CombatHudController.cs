using UnityEngine;
using UnityEngine.UI;

namespace Sprigen
{
    /// <summary>Displays live weapon, ammo and hit information on a Unity Canvas.</summary>
    public class CombatHudController : MonoBehaviour
    {
        [SerializeField] private LaserWeaponSystem weaponSystem;
        [SerializeField] private LaserShooter laserShooter;
        [SerializeField] private Text weaponLabel;
        [SerializeField] private Text ammoLabel;
        [SerializeField] private Text hitCounterLabel;
        [SerializeField] private Text hitFeedbackLabel;
        [SerializeField] private float feedbackDuration = 0.8f;

        private int displayedHitCount = -1;
        private float feedbackTimer;
        private string lastDisplayedFeedback = "";

        private void Update()
        {
            if (weaponSystem != null)
            {
                if (weaponLabel != null)
                    weaponLabel.text = weaponSystem.Current != null ? weaponSystem.Current.weaponName : "NO WEAPON";
                if (ammoLabel != null)
                    ammoLabel.text = weaponSystem.CurrentAmmo + " / " + weaponSystem.CurrentReserve;
            }

            if (laserShooter != null && laserShooter.HitCount != displayedHitCount)
            {
                displayedHitCount = laserShooter.HitCount;
                if (hitCounterLabel != null)
                    hitCounterLabel.text = "HITS: " + displayedHitCount;

                if (displayedHitCount > 0)
                {
                    lastDisplayedFeedback = "HIT " + laserShooter.LastHitLabel + "!";
                    feedbackTimer = feedbackDuration;
                }
            }

            if (hitFeedbackLabel != null)
            {
                if (feedbackTimer > 0f)
                {
                    feedbackTimer -= Time.deltaTime;
                    hitFeedbackLabel.text = lastDisplayedFeedback;
                    hitFeedbackLabel.enabled = true;
                }
                else
                {
                    hitFeedbackLabel.enabled = false;
                }
            }
        }

        // Connect the Canvas RELOAD button to this public method.
        public void Reload()
        {
            if (weaponSystem != null)
                weaponSystem.Reload();
        }
    }
}