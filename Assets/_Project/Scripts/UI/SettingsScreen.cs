using UnityEngine;
using UnityEngine.UI;
using KaziCevheri.Core;
using KaziCevheri.Monetization;

namespace KaziCevheri.UI
{
    public class SettingsScreen : MonoBehaviour
    {
        [Header("Settings Toggles")]
        [SerializeField] private Toggle notificationsToggle;
        [SerializeField] private Toggle hapticsToggle;

        [Header("Controls")]
        [SerializeField] private Dropdown languageDropdown;
        [SerializeField] private Button privacyConsentButton;
        [SerializeField] private Button kvkkPolicyButton;
        [SerializeField] private Button closeButton;

        [Header("Referenced Screen")]
        [SerializeField] private GameObject privacyPolicyScreen;

        private void Start()
        {
            if (notificationsToggle != null)
            {
                notificationsToggle.onValueChanged.AddListener(OnNotificationsChanged);
            }

            if (hapticsToggle != null)
            {
                hapticsToggle.onValueChanged.AddListener(OnHapticsChanged);
            }

            if (languageDropdown != null)
            {
                languageDropdown.onValueChanged.AddListener(OnLanguageChanged);
            }

            if (privacyConsentButton != null)
            {
                privacyConsentButton.onClick.AddListener(OnPrivacyConsentPressed);
            }

            if (kvkkPolicyButton != null)
            {
                kvkkPolicyButton.onClick.AddListener(OnKVKKPolicyPressed);
            }

            if (closeButton != null)
            {
                closeButton.onClick.AddListener(CloseSettings);
            }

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
                if (notificationsToggle != null)
                {
                    notificationsToggle.isOn = progress.isNotificationsEnabled;
                }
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
                Debug.Log($"[Settings] Notifications changed: {isOn}");
            }
        }

        private void OnHapticsChanged(bool isOn)
        {
            PlayerPrefs.SetInt("HapticsEnabled", isOn ? 1 : 0);
            PlayerPrefs.Save();
            Debug.Log($"[Settings] Haptics changed: {isOn}");
        }

        private void OnLanguageChanged(int index)
        {
            string langCode = (index == 1) ? "EN" : "TR";
            PlayerPrefs.SetString("Language", langCode);
            PlayerPrefs.Save();
            Debug.Log($"[Settings] Language changed to: {langCode}");
        }

        private void OnPrivacyConsentPressed()
        {
            Debug.Log("[Settings] Requesting UMP privacy settings reset/update...");
            if (ConsentManager.Instance != null)
            {
                ConsentManager.Instance.GatherConsentFlow();
            }
        }

        private void OnKVKKPolicyPressed()
        {
            if (privacyPolicyScreen != null)
            {
                privacyPolicyScreen.SetActive(true);
            }
            else
            {
                Debug.LogWarning("[Settings] PrivacyPolicyScreen reference is missing!");
            }
        }

        private void CloseSettings()
        {
            gameObject.SetActive(false);
            GameManager.Instance.ChangeState(GameState.Gameplay);
        }
    }
}
