using System;

namespace CourierEmpire.Backend
{
    /// <summary>
    /// users/{uid}/economy/wallet okuyucusudur.
    /// Guvenlik kurali: istemci dogrudan para/elmas yazamaz; degisiklikler yalnizca Cloud Functions uzerinden yapilir.
    /// </summary>
    public class PlayerEconomyService
    {
        public BackendWallet LastSyncedWallet { get; private set; } = new BackendWallet();
        public event Action<BackendWallet> OnWalletSynced;

        public void FetchServerWallet(Action<BackendOpResult<BackendWallet>> onCompleted)
        {
#if FIREBASE_FIRESTORE_ENABLED
            var uid = CourierEmpire.Auth.AuthManager.Instance?.CurrentUser?.UserId;
            if (string.IsNullOrEmpty(uid))
            {
                onCompleted?.Invoke(BackendOpResult<BackendWallet>.Fail("unauthenticated", "Oturum bulunamadı."));
                return;
            }

            var db = Firebase.Firestore.FirebaseFirestore.DefaultInstance;
            db.Collection("users").Document(uid).Collection("economy").Document("wallet")
                .GetSnapshotAsync().ContinueWith(task =>
                {
                    if (task.IsFaulted || task.IsCanceled || !task.Result.Exists)
                    {
                        onCompleted?.Invoke(BackendOpResult<BackendWallet>.Fail(
                            "wallet-fetch-failed", FirebaseErrorHandler.MapErrorMessage(task.Exception)));
                        return;
                    }
                    var snap = task.Result;
                    var wallet = new BackendWallet
                    {
                        coins = snap.ContainsField("coins") ? snap.GetValue<double>("coins") : 0,
                        gems = snap.ContainsField("gems") ? snap.GetValue<int>("gems") : 0,
                        updatedAt = DateTime.UtcNow.ToString("o")
                    };
                    LastSyncedWallet = wallet;
                    OnWalletSynced?.Invoke(wallet);
                    onCompleted?.Invoke(BackendOpResult<BackendWallet>.Ok(wallet));
                });
#else
            LastSyncedWallet = new BackendWallet
            {
                coins = Economy.EconomyManager.Instance != null ? Economy.EconomyManager.Instance.CurrentMoney : 0,
                gems = Economy.EconomyManager.Instance != null ? Economy.EconomyManager.Instance.CurrentGems : 0,
                updatedAt = DateTime.UtcNow.ToString("o")
            };
            OnWalletSynced?.Invoke(LastSyncedWallet);
            onCompleted?.Invoke(BackendOpResult<BackendWallet>.Ok(LastSyncedWallet));
#endif
        }
    }
}
