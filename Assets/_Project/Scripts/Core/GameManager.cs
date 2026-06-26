using System;
using UnityEngine;

namespace KaziCevheri.Core
{
    public enum GameState
    {
        Boot,
        MainMenu,
        Gameplay,
        EndOfLevel
    }

    public class GameManager : MonoBehaviour
    {
        private static GameManager instance;
        public static GameManager Instance => instance;

        public static event Action<GameState> OnStateChanged;

        private GameState currentState = GameState.Boot;
        public GameState CurrentState => currentState;

        private void Awake()
        {
            if (instance != null && instance != this)
            {
                Destroy(gameObject);
                return;
            }
            instance = this;
            DontDestroyOnLoad(gameObject);
        }

        private void Start()
        {
            ChangeState(GameState.Boot);
        }

        public void ChangeState(GameState newState)
        {
            currentState = newState;
            Debug.Log($"<color=green>Game State Changed: {newState}</color>");
            OnStateChanged?.Invoke(newState);

            switch (newState)
            {
                case GameState.Boot:
                    // Load progression data, then transition to MainMenu
                    SaveManager.Instance.LoadProgress();
                    ChangeState(GameState.MainMenu);
                    break;

                case GameState.MainMenu:
                    Time.timeScale = 1.0f;
                    break;

                case GameState.Gameplay:
                    Time.timeScale = 1.0f;
                    break;

                case GameState.EndOfLevel:
                    // Save on completion
                    SaveManager.Instance.SaveProgress();
                    break;
            }
        }
    }
}
