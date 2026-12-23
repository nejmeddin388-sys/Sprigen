using UnityEngine;
using UnityEngine.UI;

namespace Sprigen
{
    public class SoloWaveManager : MonoBehaviour
    {
        public static SoloWaveManager Instance { get; private set; }

        [Header("AR arena")]
        [SerializeField] private ARPlacementController placementController;
        [SerializeField] private bool requireArenaPlacement = true;
        [SerializeField] private float spawnRadius = 3f;
        [SerializeField] private float enemySpawnHeight = 0.1f;

        [Header("Spawn setup")]
        [SerializeField] private SoloEnemy enemyPrefab;
        [SerializeField] private Transform player;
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
        private bool runStarted;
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
            if (placementController == null)
                placementController = FindObjectOfType<ARPlacementController>();
            if (gameOverPanel != null) gameOverPanel.SetActive(false);
            if (enemyPrefab == null)
                Debug.LogError("SoloWaveManager: assign an enemy prefab.");
            if (requireArenaPlacement && placementController == null)
                Debug.LogError("SoloWaveManager: assign an ARPlacementController.");
            RefreshHud();
        }

        private void Update()
        {
            if (gameEnded) return;

            // Wait for the player to place the arena before starting wave one.
            if (!runStarted)
            {
                if (!requireArenaPlacement || (placementController != null && placementController.IsArenaPlaced))
                {
                    runStarted = true;
                    StartNextWave();
                }
                return;
            }

            if (nextWaveTimer < 0f) return;
            nextWaveTimer -= Time.deltaTime;
            if (nextWaveTimer <= 0f)
            {
                nextWaveTimer = -1f;
                StartNextWave();
            }
        }

        private void StartNextWave()
        {
            if (gameEnded || enemyPrefab == null || player == null) return;

            if (requireArenaPlacement &&
                (placementController == null || !placementController.IsArenaPlaced))
            {
                runStarted = false;
                return;
            }

            Transform arena = placementController != null ? placementController.ArenaTransform : null;
            Vector3 center = arena != null ? arena.position : player.position;

            CurrentWave++;
            int count = enemiesPerWave + (CurrentWave - 1);
            aliveEnemies = count;

            for (int i = 0; i < count; i++)
            {
                float angle = Random.Range(0f, Mathf.PI * 2f);
                float distance = Random.Range(spawnRadius * 0.65f, spawnRadius);
                Vector3 offset = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * distance;
                Vector3 position = center + offset + Vector3.up * enemySpawnHeight;

                Vector3 lookDirection = player.position - position;
                lookDirection.y = 0f;
                Quaternion rotation = lookDirection.sqrMagnitude > 0.001f
                    ? Quaternion.LookRotation(lookDirection)
                    : Quaternion.identity;

                Instantiate(enemyPrefab, position, rotation);
            }

            RefreshHud();
            Debug.Log("Sprigen Solo wave " + CurrentWave + " started.");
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
            runStarted = false;
            if (gameOverPanel != null) gameOverPanel.SetActive(false);

            SoloPlayerHealth health = player != null ? player.GetComponentInParent<SoloPlayerHealth>() : null;
            if (health != null) health.RestoreHealth();

            if (!requireArenaPlacement || (placementController != null && placementController.IsArenaPlaced))
            {
                runStarted = true;
                StartNextWave();
            }
            RefreshHud();
        }

        private void RefreshHud()
        {
            if (waveText != null) waveText.text = "Wave: " + CurrentWave;
            if (scoreText != null) scoreText.text = "Score: " + Score;
        }
    }
}