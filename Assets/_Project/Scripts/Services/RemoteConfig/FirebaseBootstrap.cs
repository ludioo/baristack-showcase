#if UNITY_ANDROID && !UNITY_EDITOR && BARISTACK_FIREBASE
using System;
using Firebase;
using Firebase.Extensions;
using UnityEngine;

namespace Baristack.Services.RemoteConfig
{
    internal static class FirebaseBootstrap
    {
        internal static void Check(Action<bool> completed)
        {
            try
            {
                FirebaseApp.CheckAndFixDependenciesAsync().ContinueWithOnMainThread(result =>
                {
                    var available = !result.IsCanceled && !result.IsFaulted && result.Result == DependencyStatus.Available;
                    if (!available)
                    {
                        Debug.Log("[Baristack] Firebase dependencies unavailable. Using defaults and debug analytics.");
                    }

                    completed(available);
                });
            }
            catch (Exception)
            {
                Debug.Log("[Baristack] Firebase startup is unavailable.");
                completed(false);
            }
        }
    }
}
#endif
