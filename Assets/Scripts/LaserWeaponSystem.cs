using UnityEngine;
using UnityEngine.UI;

namespace Sprigen
{
    /// <summary>Local weapon selection, ammo, reload, cooldown, damage, range and laser color.</summary>
    public class LaserWeaponSystem : MonoBehaviour
    {
        [System.Serializable]
        public class Weapon
        {
            public string weaponName = "Pulse";
            [Min(1)] public int damage = 10;
            [Min(1f)] public float range = 20f;
            [Min(0.05f)] public float cooldown = 0.5f;
            [Min(1)] public int magazineSize = 30;
            [Min(0)] public int reserveAmmo = 90;
            public Color laserColor = Color.cyan;
        }

        [SerializeField] private Weapon[] weapons =
        {
            new Weapon { weaponName = "Pulse", damage = 10, range = 20f, cooldown = 0.5f, magazineSize = 30, reserveAmmo = 90, laserColor = Color.cyan },
            new Weapon { weaponName = "Rapid", damage = 5, range = 15f, cooldown = 0.18f, magazineSize = 45, reserveAmmo = 135, laserColor = Color.green },
            new Weapon { weaponName = "Power", damage = 20, range = 30f, cooldown = 1.1f, magazineSize = 10, reserveAmmo = 30, laserColor = Color.magenta }
        };
        [SerializeField] private Text weaponNameLabel;
        private const string PreferenceKey = "Sprigen.SelectedWeapon";
        private float nextFireTime;
        private int[] magazineAmmo;
        private int[] reserveAmmo;

        public int SelectedIndex { get; private set; }
        public Weapon Current
        {
            get { return weapons != null && weapons.Length > 0 ? weapons[Mathf.Clamp(SelectedIndex, 0, weapons.Length - 1)] : null; }
        }
        public int CurrentAmmo { get { return Current == null || magazineAmmo == null ? 0 : magazineAmmo[SelectedIndex]; } }
        public int CurrentReserve { get { return Current == null || reserveAmmo == null ? 0 : reserveAmmo[SelectedIndex]; } }

        private void Awake()
        {
            if (weapons == null || weapons.Length == 0) return;
            magazineAmmo = new int[weapons.Length];
            reserveAmmo = new int[weapons.Length];
            for (int i = 0; i < weapons.Length; i++)
            {
                magazineAmmo[i] = Mathf.Max(1, weapons[i].magazineSize);
                reserveAmmo[i] = Mathf.Max(0, weapons[i].reserveAmmo);
            }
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
            nextFireTime = 0f;
            RefreshLabel();
        }

        public bool TryConsumeShot()
        {
            if (Current == null || Time.time < nextFireTime || CurrentAmmo <= 0) return false;
            magazineAmmo[SelectedIndex]--;
            nextFireTime = Time.time + Mathf.Max(0.05f, Current.cooldown);
            return true;
        }

        public bool Reload()
        {
            if (Current == null || magazineAmmo == null || CurrentAmmo >= Mathf.Max(1, Current.magazineSize) || CurrentReserve <= 0)
                return false;
            int needed = Mathf.Max(1, Current.magazineSize) - CurrentAmmo;
            int amount = Mathf.Min(needed, CurrentReserve);
            magazineAmmo[SelectedIndex] += amount;
            reserveAmmo[SelectedIndex] -= amount;
            return true;
        }

        private void RefreshLabel()
        {
            if (weaponNameLabel != null && Current != null)
                weaponNameLabel.text = Current.weaponName;
        }
    }
}