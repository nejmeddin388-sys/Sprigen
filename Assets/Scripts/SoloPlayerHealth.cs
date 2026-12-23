using UnityEngine;
using UnityEngine.UI;

namespace Sprigen
{
    /// <summary>
    /// Tracks Solo player health and updates optional text, slider, and damage feedback UI.
    /// </summary>
    public class SoloPlayerHealth : MonoBehaviour
    {
        [Header("Health")]
        [SerializeField] private int maxHealth = 100;
        [SerializeField] private int startingHealth = 100;

        [Header("HUD")]
        [SerializeField] private Text healthText;
        [SerializeField] private Slider healthSlider;
        [SerializeField] private Image healthFill;
        [SerializeField] private Color healthyColor = new Color(0.15f, 0.85f, 0.25f);
        [SerializeField] private Color criticalColor = new Color(0.95f, 0.15f, 0.1f);
        [SerializeField, Range(0.05f, 0.5f)] private float criticalHealthPercent = 0.25f;

        [Header("Damage feedback")]
        [SerializeField] private CanvasGroup damageOverlay;
        [SerializeField] private float flashDuration = 0.18f;

        public int CurrentHealth { get; private set; }
        public int MaxHealth => maxHealth;
        private float flashTimer;

        private void Awake()
        {
            maxHealth = Mathf.Max(1, maxHealth);
            CurrentHealth = Mathf.Clamp(startingHealth, 0, maxHealth);
            if (damageOverlay != null)
                damageOverlay.alpha = 0f;
            RefreshUI();
        }

        private void Update()
        {
            if (damageOverlay == null || damageOverlay.alpha <= 0f)
                return;

            flashTimer -= Time.deltaTime;
            damageOverlay.alpha = flashDuration <= 0f
                ? 0f
                : Mathf.Clamp01(flashTimer / flashDuration);
        }

        public void TakeDamage(int amount)
        {
            if (CurrentHealth <= 0 || amount <= 0)
                return;

            int previousHealth = CurrentHealth;
            CurrentHealth = Mathf.Max(0, CurrentHealth - amount);
            if (CurrentHealth < previousHealth)
                FlashDamage();

            RefreshUI();

            if (CurrentHealth == 0)
            {
                Debug.Log("Solo game over. Player health reached zero.");
                if (SoloWaveManager.Instance != null)
                    SoloWaveManager.Instance.GameOver();
            }
        }

        public void RestoreHealth()
        {
            CurrentHealth = maxHealth;
            RefreshUI();
        }

        public void Heal(int amount)
        {
            if (CurrentHealth <= 0 || amount <= 0)
                return;

            CurrentHealth = Mathf.Min(maxHealth, CurrentHealth + amount);
            RefreshUI();
        }

        private void RefreshUI()
        {
            float healthRatio = maxHealth > 0 ? (float)CurrentHealth / maxHealth : 0f;

            if (healthText != null)
                healthText.text = "Health: " + CurrentHealth + " / " + maxHealth;

            if (healthSlider != null)
            {
                healthSlider.minValue = 0f;
                healthSlider.maxValue = maxHealth;
                healthSlider.value = CurrentHealth;
            }

            if (healthFill != null)
                healthFill.color = Color.Lerp(criticalColor, healthyColor,
                    Mathf.InverseLerp(0f, Mathf.Max(criticalHealthPercent, 0.01f), healthRatio));
        }

        private void FlashDamage()
        {
            if (damageOverlay == null)
                return;

            flashTimer = Mathf.Max(0.01f, flashDuration);
            damageOverlay.alpha = 1f;
        }
    }
}