using UnityEngine;
using UnityEngine.UI;
using KaziCevheri.Core;

namespace KaziCevheri.UI.Screens
{
    public class PauseUI : MonoBehaviour
    {
        [Header("Pause Controls")]
        [SerializeField] private Button resumeButton;
        [SerializeField] private Button retryButton;
        [SerializeField] private Button menuButton;
        [SerializeField] private Button exitButton;

        private void Start()
        {
            if (resumeButton != null) resumeButton.onClick.AddListener(OnResumePressed);
            if (retryButton != null) retryButton.onClick.AddListener(OnRetryPressed);
            if (menuButton != null) menuButton.onClick.AddListener(OnMenuPressed);
            if (exitButton != null) exitButton.onClick.AddListener(OnExitPressed);
        }

        private void OnResumePressed()
        {
            Time.timeScale = 1f;
            gameObject.SetActive(false);
        }

        private void OnRetryPressed()
        {
            Time.timeScale = 1f;
            var proto = FindFirstObjectByType<PrototypeController>();
            if (proto != null)
            {
                proto.GenerateNewShaft(SaveManager.Instance.Progress.currentShaftIndex);
            }
            gameObject.SetActive(false);
        }

        private void OnMenuPressed()
        {
            Time.timeScale = 1f;
            GameManager.Instance.ChangeState(GameState.MainMenu);
            gameObject.SetActive(false);
        }

        private void OnExitPressed()
        {
            Application.Quit();
        }
    }
}
