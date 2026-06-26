using System;
using UnityEngine;
using KaziCevheri.Core;
using KaziCevheri.UI;

namespace KaziCevheri.Idle
{
    public class IdleManager : MonoBehaviour
    {
        private static IdleManager instance;
        public static IdleManager Instance => instance;

        [Header("Config")]
        [SerializeField] private IdleConfig config;
        [SerializeField] private IdleReturnScreen idleReturnScreen;

        [Header("Simulation Flags")]
        public bool isProSimulated = false; // Fake Pro flag for testing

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
            if (config == null)
            {
                config = ScriptableObject.CreateInstance<IdleConfig>();
            }

            if (idleReturnScreen == null)
            {
                idleReturnScreen = FindObjectOfType<IdleReturnScreen>();
            }

            // Listen to state changes to run check on Gameplay start or boot completion
            GameManager.OnStateChanged += HandleStateChanged;
        }

        private void OnDestroy()
        {
            GameManager.OnStateChanged -= HandleStateChanged;
        }

        private void HandleStateChanged(GameState state)
        {
            // Run offline production check when player enters MainMenu state
            if (state == GameState.MainMenu)
            {
                CheckOfflineProduction();
            }
        }

        public void CheckOfflineProduction()
        {
            var progress = SaveManager.Instance.Progress;
            if (progress == null) return;

            if (string.IsNullOrEmpty(progress.lastIdleCollectTimeIso))
            {
                progress.lastIdleCollectTimeIso = DateTime.UtcNow.ToString("yyyy-MM-ddTHH:mm:ssZ");
                SaveManager.Instance.SaveProgress();
                return;
            }

            try
            {
                DateTime lastCollect = DateTime.Parse(progress.lastIdleCollectTimeIso).ToUniversalTime();
                DateTime now = DateTime.UtcNow;
                double elapsedMinutes = (now - lastCollect).TotalMinutes;

                if (elapsedMinutes >= 1.0)
                {
                    float capMinutes = config.standardCapMinutes;
                    float multiplier = 1f;

                    if (KaziCevheri.Monetization.SubscriptionManager.Instance != null)
                    {
                        capMinutes = KaziCevheri.Monetization.SubscriptionManager.Instance.OfflineCapMinutes;
                        multiplier = KaziCevheri.Monetization.SubscriptionManager.Instance.IdleMultiplier;
                    }
                    else if (isProSimulated)
                    {
                        capMinutes = config.proCapMinutes;
                        multiplier = 2f;
                    }
                    
                    float rate = (config.baseProductionRate + (progress.idleTeamLevel - 1) * config.levelIncrementRate) * multiplier;
                    int collected = Mathf.FloorToInt(Mathf.Min((float)elapsedMinutes, capMinutes) * rate);

                    if (collected > 0)
                    {
                        if (idleReturnScreen != null)
                        {
                            idleReturnScreen.SetupScreen((float)elapsedMinutes, collected);
                        }
                        else
                        {
                            // If screen isn't referenced, award standard amount directly
                            progress.totalGems += collected;
                            Debug.Log($"Offline production earned: {collected} gems (Standard collection).");
                        }
                    }

                    // Reset collect time immediately to prevent multiple collect exploits
                    progress.lastIdleCollectTimeIso = now.ToString("yyyy-MM-ddTHH:mm:ssZ");
                    SaveManager.Instance.SaveProgress();
                }
            }
            catch (Exception ex)
            {
                Debug.LogError($"Error in checking offline production: {ex}");
                progress.lastIdleCollectTimeIso = DateTime.UtcNow.ToString("yyyy-MM-ddTHH:mm:ssZ");
                SaveManager.Instance.SaveProgress();
            }
        }
    }
}
