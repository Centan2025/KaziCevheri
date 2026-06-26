using UnityEngine;
using KaziCevheri.Core;

#if USE_UNITY_NOTIFICATIONS
using Unity.Notifications.Android;
using Unity.Notifications.iOS;
#endif

namespace KaziCevheri.Notifications
{
    public class NotificationScheduler : MonoBehaviour
    {
        private static NotificationScheduler instance;
        public static NotificationScheduler Instance => instance;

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
            // Subscribe to game state changes to schedule notifications on exit/pause
            GameManager.OnStateChanged += HandleStateChanged;
        }

        private void OnDestroy()
        {
            GameManager.OnStateChanged -= HandleStateChanged;
        }

        private void HandleStateChanged(GameState state)
        {
            if (state == GameState.MainMenu || state == GameState.EndOfLevel)
            {
                ScheduleNotifications();
            }
        }

        public void ScheduleNotifications()
        {
            var progress = SaveManager.Instance.Progress;
            if (progress == null || !progress.isNotificationsEnabled)
            {
                CancelAllNotifications();
                return;
            }

            CancelAllNotifications();

            // Enforce Acceptance Criteria 7 (Max 2 notifications scheduled/sent per day)
            int scheduledCount = 0;

            // Notification 1: daily_reward_ready (20 hours after last collect)
            if (scheduledCount < 2)
            {
                double secondsToDaily = 20 * 3600; // 20 hours in seconds
                if (!string.IsNullOrEmpty(progress.lastDailyRewardCollectTimeIso))
                {
                    System.DateTime lastCollect = System.DateTime.Parse(progress.lastDailyRewardCollectTimeIso).ToUniversalTime();
                    double elapsedSeconds = (System.DateTime.UtcNow - lastCollect).TotalSeconds;
                    secondsToDaily = System.Math.Max(0, (20 * 3600) - elapsedSeconds);
                }
                
                TriggerNotification("daily_reward_ready", "Bugünün ödülü hazır!", (float)secondsToDaily);
                scheduledCount++;
            }

            // Notification 2: idle_ready (when offline cap 4h/8h is reached)
            if (scheduledCount < 2)
            {
                bool isPro = false;
                var idleManager = FindObjectOfType<Idle.IdleManager>();
                if (idleManager != null) isPro = idleManager.isProSimulated;

                float capHours = isPro ? 8f : 4f;
                float secondsToIdleFull = capHours * 3600f;

                TriggerNotification("idle_ready", "Ekip seni bekliyor, cevherleri topla!", secondsToIdleFull);
                scheduledCount++;
            }

            // Notification 3: vault_available (keys >= 3 and vault index % 5 == 0)
            // Skip if daily cap of 2 is already reached
            if (scheduledCount < 2 && progress.totalKeys >= 3 && (progress.currentShaftIndex % 5 == 0 || progress.currentShaftIndex == 1))
            {
                TriggerNotification("vault_available", "Gizemli kasa seni bekliyor!", 10f); // Notify soon after exit
                scheduledCount++;
            }

            // Notification 4: streak_at_risk (22 hours after last collect, meaning 2 hours to claim before cooldown is active? 
            // Wait, streak breaks at 48 hours. So streak_at_risk should be scheduled at 46 hours after last collect!)
            if (scheduledCount < 2 && !string.IsNullOrEmpty(progress.lastDailyRewardCollectTimeIso))
            {
                System.DateTime lastCollect = System.DateTime.Parse(progress.lastDailyRewardCollectTimeIso).ToUniversalTime();
                double elapsedSeconds = (System.DateTime.UtcNow - lastCollect).TotalSeconds;
                double secondsToRisk = (46 * 3600) - elapsedSeconds;

                if (secondsToRisk > 0)
                {
                    TriggerNotification("streak_at_risk", "Serini kaybetme, az kaldı!", (float)secondsToRisk);
                    scheduledCount++;
                }
            }

            Debug.Log($"Scheduled {scheduledCount} notifications successfully (Daily Limit: 2).");
        }

        private void TriggerNotification(string id, string text, float delaySeconds)
        {
#if USE_UNITY_NOTIFICATIONS
            // Real scheduling implementation using Mobile Notifications package
            #if UNITY_ANDROID
            var channel = new AndroidNotificationChannel()
            {
                Id = "kazi_cevheri_channel",
                Name = "Default Channel",
                Importance = Importance.Default,
                Description = "Game Notifications",
            };
            AndroidNotificationCenter.RegisterNotificationChannel(channel);

            var notification = new AndroidNotification();
            notification.Title = "Kazı Cevheri";
            notification.Text = text;
            notification.FireTime = System.DateTime.Now.AddSeconds(delaySeconds);

            AndroidNotificationCenter.SendNotification(notification, "kazi_cevheri_channel");
            #elif UNITY_IOS
            var iosNotification = new iOSNotification()
            {
                Identifier = id,
                Title = "Kazı Cevheri",
                Body = text,
                Trigger = new iOSNotificationTimeIntervalTrigger() { TimeInterval = new System.TimeSpan(0, 0, (int)delaySeconds), Repeats = false }
            };
            iOSNotificationCenter.ScheduleNotification(iosNotification);
            #endif
#else
            // Fallback console log simulator
            Debug.Log($"<color=orange>[Notification Simulator]</color> Scheduled '{id}' - Message: \"{text}\" in {delaySeconds:F1} seconds.");
#endif
        }

        private void CancelAllNotifications()
        {
#if USE_UNITY_NOTIFICATIONS
            #if UNITY_ANDROID
            AndroidNotificationCenter.CancelAllNotifications();
            #elif UNITY_IOS
            iOSNotificationCenter.CancelAllScheduledNotifications();
            #endif
#else
            Debug.Log("<color=orange>[Notification Simulator]</color> Cancelled all scheduled notifications.");
#endif
        }
    }
}
