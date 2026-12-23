using UnityEngine;
using UnityEngine.UI;

namespace Sprigen
{
    /// <summary>
    /// Connect these fields to the buttons and panels in the Unity Canvas.
    /// This script handles menu navigation; it does not create the UI objects.
    /// </summary>
    public class MainMenuController : MonoBehaviour
    {
        [Header("Panels")]
        [SerializeField] private GameObject mainMenuPanel;
        [SerializeField] private GameObject modePanel;
        [SerializeField] private GameObject settingsPanel;
        [SerializeField] private GameObject multiplayerInfoPanel;

        [Header("Optional UI")]
        [SerializeField] private Text statusText;
        [SerializeField] private GameModeManager gameModeManager;

        private void Start()
        {
            ShowMainMenu();

            if (gameModeManager == null)
                gameModeManager = GameModeManager.Instance;
        }

        public void OpenModeSelection()
        {
            SetOnlyPanel(modePanel);
            SetStatus("Choose a game mode.");
        }

        public void OpenSettings()
        {
            SetOnlyPanel(settingsPanel);
        }

        public void ShowMainMenu()
        {
            SetOnlyPanel(mainMenuPanel);
        }

        public void BackToModeSelection()
        {
            SetOnlyPanel(modePanel);
        }

        public void StartTraining()
        {
            if (!RequireManager()) return;
            gameModeManager.StartTraining();
            SetStatus("Training mode selected.");
            SetOnlyPanel(null);
        }

        public void StartSolo()
        {
            if (!RequireManager()) return;
            gameModeManager.StartSolo();
            SetStatus("Solo mode selected.");
            SetOnlyPanel(null);
        }

        public void StartMultiplayer()
        {
            if (!RequireManager()) return;

            gameModeManager.StartMultiplayer();
            SetStatus("Multiplayer is selected. Online matchmaking is not connected yet.");
            SetOnlyPanel(multiplayerInfoPanel);
        }

        public void CloseCurrentPanel()
        {
            SetOnlyPanel(null);
        }

        public void QuitGame()
        {
            Application.Quit();
            Debug.Log("Quit requested. In the Unity Editor, use Play Mode controls to stop.");
        }

        private bool RequireManager()
        {
            if (gameModeManager != null) return true;

            gameModeManager = GameModeManager.Instance;
            if (gameModeManager != null) return true;

            Debug.LogError("MainMenuController: GameModeManager is missing from the scene.");
            SetStatus("Setup error: GameModeManager is missing.");
            return false;
        }

        private void SetOnlyPanel(GameObject panelToShow)
        {
            if (mainMenuPanel != null) mainMenuPanel.SetActive(panelToShow == mainMenuPanel);
            if (modePanel != null) modePanel.SetActive(panelToShow == modePanel);
            if (settingsPanel != null) settingsPanel.SetActive(panelToShow == settingsPanel);
            if (multiplayerInfoPanel != null)
                multiplayerInfoPanel.SetActive(panelToShow == multiplayerInfoPanel);
        }

        private void SetStatus(string message)
        {
            if (statusText != null) statusText.text = message;
        }
    }
}