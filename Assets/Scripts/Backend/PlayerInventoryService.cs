using System;
using System.Collections.Generic;

namespace CourierEmpire.Backend
{
    /// <summary>
    /// users/{uid}/garage/vehicles/{id}, employees/{id}, buildings/{id} alt koleksiyon senkronizasyon servisi.
    /// Buyuyen listeleri ana user dokumanina gommez; alt koleksiyon kullanir.
    /// </summary>
    public class PlayerInventoryService
    {
        public void UpsertVehicle(string vehicleId, string vehicleType, int vehicleLevel, float condition, Action<bool> onDone = null)
        {
            if (string.IsNullOrEmpty(vehicleId)) { onDone?.Invoke(false); return; }
#if FIREBASE_FIRESTORE_ENABLED
            var uid = CourierEmpire.Auth.AuthManager.Instance?.CurrentUser?.UserId;
            if (string.IsNullOrEmpty(uid)) { onDone?.Invoke(false); return; }

            var db = Firebase.Firestore.FirebaseFirestore.DefaultInstance;
            var doc = db.Collection("users").Document(uid).Collection("garage").Document("vehicles")
                .Collection("items").Document(vehicleId);
            var payload = new Dictionary<string, object>
            {
                { "vehicleType", vehicleType ?? "standard" },
                { "vehicleLevel", vehicleLevel },
                { "condition", condition },
                { "updatedAt", DateTime.UtcNow.ToString("o") }
            };
            doc.SetAsync(payload, Firebase.Firestore.SetOptions.MergeAll).ContinueWith(t => onDone?.Invoke(!t.IsFaulted && !t.IsCanceled));
#else
            onDone?.Invoke(true);
#endif
        }

        public void UpsertBuilding(string buildingId, string buildingType, int buildingLevel, string upgradeStatus, Action<bool> onDone = null)
        {
            if (string.IsNullOrEmpty(buildingId)) { onDone?.Invoke(false); return; }
#if FIREBASE_FIRESTORE_ENABLED
            var uid = CourierEmpire.Auth.AuthManager.Instance?.CurrentUser?.UserId;
            if (string.IsNullOrEmpty(uid)) { onDone?.Invoke(false); return; }

            var db = Firebase.Firestore.FirebaseFirestore.DefaultInstance;
            var doc = db.Collection("users").Document(uid).Collection("buildings").Document(buildingId);
            var payload = new Dictionary<string, object>
            {
                { "buildingType", buildingType ?? "depot" },
                { "buildingLevel", buildingLevel },
                { "upgradeStatus", upgradeStatus ?? "idle" }
            };
            doc.SetAsync(payload, Firebase.Firestore.SetOptions.MergeAll).ContinueWith(t => onDone?.Invoke(!t.IsFaulted && !t.IsCanceled));
#else
            onDone?.Invoke(true);
#endif
        }
    }
}
