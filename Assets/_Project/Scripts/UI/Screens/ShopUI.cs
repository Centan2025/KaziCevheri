using UnityEngine;
using UnityEngine.UI;
using KaziCevheri.Core;

namespace KaziCevheri.UI.Screens
{
    public class ShopUI : MonoBehaviour
    {
        [Header("Shop Tabs")]
        [SerializeField] private Button packsTabButton;
        [SerializeField] private Button gemsTabButton;
        [SerializeField] private Button goldTabButton;
        [SerializeField] private Button itemsTabButton;

        [Header("Product Grid")]
        [SerializeField] private GameObject productGrid;
        [SerializeField] private GameObject specialBanner;

        private void Start()
        {
            if (packsTabButton != null) packsTabButton.onClick.AddListener(() => SwitchTab("packs"));
            if (gemsTabButton != null) gemsTabButton.onClick.AddListener(() => SwitchTab("gems"));
            if (goldTabButton != null) goldTabButton.onClick.AddListener(() => SwitchTab("gold"));
            if (itemsTabButton != null) itemsTabButton.onClick.AddListener(() => SwitchTab("items"));
        }

        private void SwitchTab(string tabName)
        {
            Debug.Log($"Switching Shop tab to: {tabName}");
            // Handle loading items for this specific tab
        }

        public void CloseScreen()
        {
            UIManager.Instance.CloseCurrentScreen();
        }
    }
}
