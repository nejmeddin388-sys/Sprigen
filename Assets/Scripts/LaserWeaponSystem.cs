using UnityEngine;
using UnityEngine.UI;

namespace Sprigen
{
    /// <summary>Local weapon selection, cooldown, damage, range and laser color.</summary>
    public class LaserWeaponSystem : MonoBehaviour
    {
        [System.Serializable]
        public class Weapon
        {
            public string weaponName = "Pulse";
            [Min(1)] public int damage = 10;
            [Min(1f)] public float range = 20f;
            [Min(0.05f)] public float cooldown = 0.5f;
            public Color laserColor = Color.cyan;
        }

        [SerializeField] private Weapon[] weapons =
        {
            new Weapon { weaponName = "Pulse", damage = 10, range = 20f, cooldown = 0.5f, laserColor = Color.cyan },
            new Weapon { weaponName = "Rapid", damage = 5, range = 15f, cooldown = 0.18f, laserColor = Color.green },
            new Weapon { weaponName = "Power", damage = 20, range = 30f, cooldown = 1.1f, laserColor = Color.magenta }
        };
        [SerializeField] private Text weaponNameLabel;
        private const string PreferenceKey = "Sprigen.SelectedWeapon";
        private float nextFireTime;

        public int SelectedIndex { get; private set; }
        public Weapon Current
        {
            get { return weapons != null && weapons.Length > 0 ? weapons[Mathf.Clamp(SelectedIndex, 0, weapons.Length - 1)] : null; }
        }

        private void Awake()
        {
            if (weapons == null || weapons.Length == 0) return;
            SelectedIndex = Mathf.Clamp(PlayerPrefs.GetInt(PreferenceKey, 0), 0, weapons.Length - 1);
            RefreshLabel();
        }

        public void SelectNext() { Select(SelectedIndex + 1); }
        public void SelectPrevious() { Select(SelectedIndex - 1); }

        public void Select(int index)
        {
            if (weapons == null || weapons.Length == 0) return;
            SelectedIndex = (index % weapons.Length + weapons.Length) % weapons.Length;
            PlayerPrefs.SetInt(PreferenceKey, SelectedIndex);
            PlayerPrefs.Save();
            RefreshLabel();
        }

        public bool TryConsumeShot()
        {
            if (Current == null || Time.time < nextFireTime) return false;
            nextFireTime = Time.time + Mathf.Max(0.05f, Current.cooldown);
            return true;
        }

        private void RefreshLabel()
        {
            if (weaponNameLabel != null && Current != null)
                weaponNameLabel.text = Current.weaponName;
        }
    }
}