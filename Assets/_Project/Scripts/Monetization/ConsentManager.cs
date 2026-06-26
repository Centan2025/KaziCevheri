using System;
using UnityEngine;

#if UNITY_IOS
using UnityEngine.iOS;
#endif

namespace KaziCevheri.Monetization
{
    public class ConsentManager : MonoBehaviour
    {
        private static ConsentManager instance;
        public static ConsentManager Instance => instance;

        public event Action OnConsentProcessed;

        private bool isConsentGathered = false;
        public bool IsConsentGathered => isConsentGathered;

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
            GatherConsentFlow();
        }

        public void GatherConsentFlow()
        {
            Debug.Log("[ConsentManager] Starting user privacy and advertising consent flow...");

            #if USE_UMP
            // Google UMP SDK request consent
            // UserMessagingPlatform.ConsentInformation.Update(...)
            #else
            Debug.Log("[ConsentManager] Simulated Google UMP request (UMP SDK not present).");
            #endif

            // Trigger ATT prompt on iOS
            #if UNITY_IOS && !UNITY_EDITOR
            RequestATT();
            #else
            CompleteConsentFlow(true);
            #endif
        }

        #if UNITY_IOS
        private void RequestATT()
        {
            Debug.Log("[ConsentManager] Triggering iOS App Tracking Transparency (ATT) prompt...");
            // ATTrackingStatusBinding.RequestTrackingAuthorizationWithListener((status) => {
            //     CompleteConsentFlow(status == ATTrackingStatusBinding.AuthorizationStatus.AUTHORIZED);
            // });
        }
        #endif

        private void CompleteConsentFlow(bool granted)
        {
            isConsentGathered = true;
            Debug.Log($"[ConsentManager] Privacy consent processed. Status: {(granted ? "Granted" : "Denied/Not Required")}");
            
            OnConsentProcessed?.Invoke();
        }
    }
}
