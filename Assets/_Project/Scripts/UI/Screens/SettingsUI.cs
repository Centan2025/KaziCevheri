using UnityEngine;
using UnityEngine.UI;
using KaziCevheri.Core;

namespace KaziCevheri.UI.Screens
{
    public class SettingsUI : MonoBehaviour
    {
        [Header("Settings Toggles")]
        [SerializeField] private Toggle notificationsToggle;
        [SerializeField] private Toggle hapticsToggle;

        [Header("Controls")]
        [SerializeField] private Dropdown languageDropdown;
        [SerializeField] private Button closeButton;

        private void Start()
        {
            if (notificationsToggle != null) notificationsToggle.onValueChanged.AddListener(OnNotificationsChanged);
            if (hapticsToggle != null) hapticsToggle.onValueChanged.AddListener(OnHapticsChanged);
            if (languageDropdown != null) languageDropdown.onValueChanged.AddListener(OnLanguageChanged);
            if (closeButton != null) closeButton.onClick.AddListener(CloseSettings);

            RefreshUI();
        }

        private void OnEnable()
        {
            RefreshUI();
        }

        private void RefreshUI()
        {
            var progress = SaveManager.Instance.Progress;
            if (progress != null)
            {
                if (notificationsToggle != null) notificationsToggle.isOn = progress.isNotificationsEnabled;
            }

            if (hapticsToggle != null)
            {
                hapticsToggle.isOn = PlayerPrefs.GetInt("HapticsEnabled", 1) == 1;
            }

            if (languageDropdown != null)
            {
                string savedLang = PlayerPrefs.GetString("Language", "TR");
                languageDropdown.value = (savedLang == "EN") ? 1 : 0;
            }
        }

        private void OnNotificationsChanged(bool isOn)
        {
            var progress = SaveManager.Instance.Progress;
            if (progress != null)
            {
                progress.isNotificationsEnabled = isOn;
                SaveManager.Instance.SaveProgress();
            }
        }

        private void OnHapticsChanged(bool isOn)
        {
            PlayerPrefs.SetInt("HapticsEnabled", isOn ? 1 : 0);
            PlayerPrefs.Save();
        }

        private void OnLanguageChanged(int index)
        {
            string langCode = (index == 1) ? "EN" : "TR";
            PlayerPrefs.SetString("Language", langCode);
            PlayerPrefs.Save();
        }

        private void CloseSettings()
        {
            UIManager.Instance.CloseCurrentScreen();
        }
    }
}
