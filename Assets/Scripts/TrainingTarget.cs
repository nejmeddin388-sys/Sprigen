using UnityEngine;

namespace Sprigen
{
    public class TrainingTarget : MonoBehaviour
    {
        [SerializeField] private int hitPoints = 1;
        [SerializeField] private int points = 10;

        public void TakeHit(int damage)
        {
            hitPoints -= Mathf.Max(1, damage);

            if (hitPoints <= 0)
            {
                if (TrainingScore.Instance != null)
                    TrainingScore.Instance.AddPoints(points);

                Destroy(gameObject);
            }
        }
    }

    public class TrainingScore : MonoBehaviour
    {
        public static TrainingScore Instance { get; private set; }

        public int Score { get; private set; }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
        }

        public void AddPoints(int amount)
        {
            Score += Mathf.Max(0, amount);
            Debug.Log($"Training score: {Score}");
        }

        public void ResetScore()
        {
            Score = 0;
            Debug.Log("Training score reset.");
        }
    }
}
