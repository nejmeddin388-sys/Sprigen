using UnityEngine;
using UnityEngine.UI;

namespace Sprigen
{
    /// <summary>
    /// Local pre-match skin picker. Assign one preview object per skin and
    /// optional Previous/Next buttons and label. Selection is saved on-device.
    /// </summary>
    public class MultiplayerSkinSelector : MonoBehaviour
    {
        [SerializeField] private GameObject[] previewSkins;
        [SerializeField] private Button previousButton;
        [SerializeField] private Button nextButton;
        [SerializeField] private Text skinNameLabel;
        [SerializeField] private string[] skinNames;

        private const string PreferenceKey = "Sprigen.SelectedPlayerSkin";
        public static int SelectedSkinIndex { get; private set; }

        private void Awake()
        {
            if (previewSkins == null || previewSkins.Length == 0)
            {
                Debug.LogWarning("MultiplayerSkinSelector: assign at least one preview skin.");
                enabled = false;
                return;
            }

            SelectedSkinIndex = Mathf.Clamp(PlayerPrefs.GetInt(PreferenceKey, 0), 0, previewSkins.Length - 1);
            if (previousButton != null) previousButton.onClick.AddListener(PreviousSkin);
            if (nextButton != null) nextButton.onClick.AddListener(NextSkin);
            RefreshPreview();
        }

        private void OnDestroy()
        {
            if (previousButton != null) previousButton.onClick.RemoveListener(PreviousSkin);
            if (nextButton != null) nextButton.onClick.RemoveListener(NextSkin);
        }

        public void PreviousSkin() => SelectSkin(SelectedSkinIndex - 1);
        public void NextSkin() => SelectSkin(SelectedSkinIndex + 1);

        public void SelectSkin(int index)
        {
            if (previewSkins == null || previewSkins.Length == 0) return;
            SelectedSkinIndex = (index % previewSkins.Length + previewSkins.Length) % previewSkins.Length;
            PlayerPrefs.SetInt(PreferenceKey, SelectedSkinIndex);
            PlayerPrefs.Save();
            RefreshPreview();
        }

        private void RefreshPreview()
        {
            for (int i = 0; i < previewSkins.Length; i++)
                if (previewSkins[i] != null)
                    previewSkins[i].SetActive(i == SelectedSkinIndex);

            if (skinNameLabel != null)
            {
                string fallback = "Skin " + (SelectedSkinIndex + 1);
                skinNameLabel.text = skinNames != null && SelectedSkinIndex < skinNames.Length &&
                    !string.IsNullOrWhiteSpace(skinNames[SelectedSkinIndex])
                    ? skinNames[SelectedSkinIndex] : fallback;
            }
        }
    }
}