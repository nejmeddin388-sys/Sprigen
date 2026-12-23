using UnityEngine;
using UnityEngine.UI;

namespace Sprigen
{
    public class SoloWaveManager : MonoBehaviour
    {
        public static SoloWaveManager Instance { get; private set; }

        [Header("Spawn setup")]
        [SerializeField] private SoloEnemy enemyPrefab;
        [SerializeField] private Transform player;
        [SerializeField] private float spawnRadius = 5f;
        [SerializeField] private int enemiesPerWave = 3;
        [SerializeField] private float delayBetweenWaves = 3f;

        [Header("HUD")]
        [SerializeField] private Text waveText;
        [SerializeField] private Text scoreText;
        [SerializeField] private GameObject gameOverPanel;

        public int Score { get; private set; }
        public int CurrentWave { get; private set; }
        private int aliveEnemies;
        private bool gameEnded;
        private float nextWaveTimer = -1f;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
        }

        private void Start()
        {
            if (player == null && Camera.main != null)
                player = Camera.main.transform;

            if (gameOverPanel != null) gameOverPanel.SetActive(false);
            StartNextWave();
            RefreshHud();
        }

        private void Update()
        {
            if (gameEnded || nextWaveTimer < 0f) return;

            nextWaveTimer -= Time.deltaTime;
            if (nextWaveTimer <= 0f)
            {
                nextWaveTimer = -1f;
                StartNextWave();
            }
        }

        private void StartNextWave()
        {
            if (gameEnded || enemyPrefab == null || player == null)
            {
                if (enemyPrefab == null)
                    Debug.LogError("SoloWaveManager: assign an enemy prefab.");
                return;
            }

            CurrentWave++;
            int count = enemiesPerWave + (CurrentWave - 1);
            aliveEnemies = count;

            for (int i = 0; i < count; i++)
            {
                Vector2 circle = Random.insideUnitCircle.normalized * spawnRadius;
                Vector3 position = player.position + new Vector3(circle.x, 0f, circle.y);
                Instantiate(enemyPrefab, position, Quaternion.identity);
            }

            RefreshHud();
        }

        public void EnemyDefeated(int points)
        {
            if (gameEnded) return;

            aliveEnemies = Mathf.Max(0, aliveEnemies - 1);
            Score += Mathf.Max(0, points);
            RefreshHud();

            if (aliveEnemies == 0)
                nextWaveTimer = delayBetweenWaves;
        }

        public void GameOver()
        {
            if (gameEnded) return;
            gameEnded = true;
            nextWaveTimer = -1f;
            if (gameOverPanel != null) gameOverPanel.SetActive(true);
            Debug.Log("Solo game over. Final score: " + Score);
        }

        public void RestartRun()
        {
            SoloEnemy[] enemies = FindObjectsOfType<SoloEnemy>();
            foreach (SoloEnemy enemy in enemies)
                if (enemy != null) Destroy(enemy.gameObject);

            Score = 0;
            CurrentWave = 0;
            aliveEnemies = 0;
            gameEnded = false;
            nextWaveTimer = -1f;
            if (gameOverPanel != null) gameOverPanel.SetActive(false);

            SoloPlayerHealth health = player != null
                ? player.GetComponentInParent<SoloPlayerHealth>()
                : null;
            if (health != null) health.RestoreHealth();

            StartNextWave();
            RefreshHud();
        }

        private void RefreshHud()
        {
            if (waveText != null) waveText.text = "Wave: " + CurrentWave;
            if (scoreText != null) scoreText.text = "Score: " + Score;
        }
    }
}