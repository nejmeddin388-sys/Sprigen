using UnityEngine;
using UnityEngine.UI;

namespace Sprigen
{
    public class SoloPlayerHealth : MonoBehaviour
    {
        [SerializeField] private int maxHealth = 100;
        [SerializeField] private Text healthText;

        public int CurrentHealth { get; private set; }

        private void Start()
        {
            CurrentHealth = maxHealth;
            RefreshUI();
        }

        public void TakeDamage(int amount)
        {
            if (CurrentHealth <= 0) return;

            CurrentHealth = Mathf.Max(0, CurrentHealth - Mathf.Max(0, amount));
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

        private void RefreshUI()
        {
            if (healthText != null)
                healthText.text = "Health: " + CurrentHealth;
        }
    }
}