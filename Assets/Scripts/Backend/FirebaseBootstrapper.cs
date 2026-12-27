using System;
using UnityEngine;
using CourierEmpire.Auth;

namespace CourierEmpire.Backend
{
    /// <summary>
    /// Tum Firebase ve oyuncu backend servislerini tek noktadan baslatir.
    /// Mevcut AuthManager ve SaveManager ile uyumlu calisir.
    /// </summary>
    public class FirebaseBootstrapper : MonoBehaviour
    {
        public static FirebaseBootstrapper Instance { get; private set; }

        public bool IsInitialized { get; private set; }
        public bool IsFirestoreLive =>
#if FIREBASE_FIRESTORE_ENABLED
            true;
#else
            false;
#endif
        public bool IsFunctionsLive =>
#if FIREBASE_FUNCTIONS_ENABLED
            true;
#else
            false;
#endif

        public AuthenticationService AuthService { get; private set; }
        public PlayerIdentityService IdentityService { get; private set; }
        public PlayerProfileService ProfileService { get; private set; }
        public PlayerDataService DataService { get; private set; }
        public PlayerEconomyService EconomyService { get; private set; }
        public PlayerInventoryService InventoryService { get; private set; }
        public PlayerRewardService RewardService { get; private set; }
        public PlayerRegistrationService RegistrationService { get; private set; }

        public event Action<BackendUserProfile> OnBackendReady;

        public static FirebaseBootstrapper EnsureInstance()
        {
            if (Instance != null) return Instance;
            GameObject go = new GameObject("FirebaseBootstrapper");
            DontDestroyOnLoad(go);
            Instance = go.AddComponent<FirebaseBootstrapper>();
            return Instance;
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }
            Instance = this;
            DontDestroyOnLoad(gameObject);

            AuthManager.EnsureInstance();
            IdentityService = new PlayerIdentityService();
            AuthService = new AuthenticationService();
            ProfileService = new PlayerProfileService(IdentityService);
            DataService = new PlayerDataService();
            EconomyService = new PlayerEconomyService();
            InventoryService = new PlayerInventoryService();
            RewardService = new PlayerRewardService();
            RegistrationService = new PlayerRegistrationService(
                AuthService, IdentityService, ProfileService);

            IsInitialized = true;
            RegistrationService.EnsureSessionInitialized(res =>
            {
                if (res.Success)
                    OnBackendReady?.Invoke(res.Data);
            });
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }
    }
}
