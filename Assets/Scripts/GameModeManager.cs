using UnityEngine;

namespace Sprigen
{
    public enum GameMode
    {
        None,
        Solo,
        Training,
        Multiplayer
    }

    public class GameModeManager : MonoBehaviour
    {
        public static GameModeManager Instance { get; private set; }

        [SerializeField] private GameObject trainingContent;
        [SerializeField] private GameObject soloContent;
        [SerializeField] private GameObject multiplayerContent;

        public GameMode CurrentMode { get; private set; } = GameMode.None;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
        }

        public void StartTraining() => SetMode(GameMode.Training);
        public void StartSolo() => SetMode(GameMode.Solo);
        public void StartMultiplayer() => SetMode(GameMode.Multiplayer);

        private void SetMode(GameMode mode)
        {
            CurrentMode = mode;

            if (trainingContent != null)
                trainingContent.SetActive(mode == GameMode.Training);

            if (soloContent != null)
                soloContent.SetActive(mode == GameMode.Solo);

            if (multiplayerContent != null)
                multiplayerContent.SetActive(mode == GameMode.Multiplayer);

            Debug.Log($"Sprigen mode selected: {mode}");

            if (mode == GameMode.Multiplayer)
                Debug.Log("Multiplayer selected. Online networking is not connected in this starter build yet.");
        }
    }
}
