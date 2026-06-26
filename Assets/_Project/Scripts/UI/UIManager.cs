using System.Collections.Generic;
using UnityEngine;
using KaziCevheri.Core;

namespace KaziCevheri.UI
{
    public class UIManager : MonoBehaviour
    {
        public static UIManager Instance { get; private set; }

        [Header("Screens")]
        [SerializeField] private List<GameObject> screens;
        [SerializeField] private GameObject darkOverlay;

        private Stack<GameObject> screenStack = new Stack<GameObject>();

        private void Awake()
        {
            if (Instance == null) Instance = this;
            else Destroy(gameObject);
        }

        private void OnEnable()
        {
            GameManager.OnStateChanged += HandleStateChanged;
        }

        private void OnDisable()
        {
            GameManager.OnStateChanged -= HandleStateChanged;
        }

        private void Start()
        {
            foreach (var s in screens)
            {
                if (s != null) s.SetActive(false);
            }
            ShowScreen<Screens.MainMenuUI>();
        }

        private void HandleStateChanged(GameState state)
        {
            if (state == GameState.Gameplay)
            {
                // Deactivate everything in the stack before showing Gameplay HUD
                while (screenStack.Count > 0)
                {
                    var s = screenStack.Pop();
                    if (s != null) s.SetActive(false);
                }
                ShowScreen<Screens.GameplayUI>();
            }
            else if (state == GameState.MainMenu)
            {
                while (screenStack.Count > 0)
                {
                    var s = screenStack.Pop();
                    if (s != null) s.SetActive(false);
                }
                ShowScreen<Screens.MainMenuUI>();
            }
        }

        public void ShowScreen<T>() where T : MonoBehaviour
        {
            foreach (var s in screens)
            {
                if (s != null && s.GetComponent<T>() != null)
                {
                    if (screenStack.Count > 0)
                    {
                        screenStack.Peek().SetActive(false);
                    }

                    s.SetActive(true);
                    screenStack.Push(s);
                    break;
                }
            }
            UpdateOverlayState();
        }

        public void CloseCurrentScreen()
        {
            if (screenStack.Count > 0)
            {
                var current = screenStack.Pop();
                current.SetActive(false);

                if (screenStack.Count > 0)
                {
                    screenStack.Peek().SetActive(true);
                }
            }
            UpdateOverlayState();
        }

        private void UpdateOverlayState()
        {
            if (darkOverlay != null)
            {
                darkOverlay.SetActive(screenStack.Count > 1);
            }
        }
    }
}
