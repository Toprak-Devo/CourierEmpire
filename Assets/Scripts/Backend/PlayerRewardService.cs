using System;
using System.Collections.Generic;

namespace CourierEmpire.Backend
{
    /// <summary>
    /// Guvenilir sunucu tarafli (Cloud Functions) odul talep servisi.
    /// Idempotency referenceId kullanarak cifte odul alimini ve istemci manipülasyonunu engeller.
    /// </summary>
    public class PlayerRewardService
    {
        private readonly HashSet<string> _claimedReferencesLocal = new HashSet<string>();

        public void ClaimReward(string rewardId, string referenceId, Action<BackendOpResult<string>> onCompleted)
        {
            if (string.IsNullOrWhiteSpace(rewardId))
            {
                onCompleted?.Invoke(BackendOpResult<string>.Fail("invalid-reward", "Geçersiz ödül kimliği."));
                return;
            }

            string refKey = string.IsNullOrWhiteSpace(referenceId) ? rewardId : referenceId.Trim();

#if FIREBASE_FUNCTIONS_ENABLED
            var funcs = Firebase.Functions.FirebaseFunctions.DefaultInstance;
            var payload = new Dictionary<string, object>
            {
                { "rewardId", rewardId.Trim() },
                { "referenceId", refKey }
            };
            funcs.GetHttpsCallable("claimReward").CallAsync(payload).ContinueWith(task =>
            {
                if (task.IsFaulted || task.IsCanceled)
                {
                    onCompleted?.Invoke(BackendOpResult<string>.Fail(
                        "claim-failed", FirebaseErrorHandler.MapErrorMessage(task.Exception)));
                    return;
                }
                _claimedReferencesLocal.Add(refKey);
                onCompleted?.Invoke(BackendOpResult<string>.Ok(refKey));
            });
#else
            if (!_claimedReferencesLocal.Add(refKey))
            {
                onCompleted?.Invoke(BackendOpResult<string>.Fail("already-exists", "Bu ödül zaten alındı."));
                return;
            }
            onCompleted?.Invoke(BackendOpResult<string>.Ok(refKey));
#endif
        }
    }
}
