#if UNITY_EDITOR && HAS_GOOGLE_MOBILE_ADS
using System;
using System.Reflection;
using UnityEditor;
using UnityEngine;

namespace GameAdsBridge.Editor
{
    /// <summary>
    /// Ensures GoogleMobileAdsSettings has Google's official Test App IDs populated
    /// so Android/iOS builds never fail on an empty AdMob App ID.
    /// </summary>
    [InitializeOnLoad]
    public static class AdMobEditorBridgeConfigurator
    {
        private const string ANDROID_TEST_APP_ID = "ca-app-pub-3940256099942544~3347511713";
        private const string IOS_TEST_APP_ID = "ca-app-pub-3940256099942544~1458002511";

        static AdMobEditorBridgeConfigurator()
        {
            EditorApplication.delayCall += EnsureTestAppIdsConfigured;
        }

        public static void EnsureTestAppIdsConfigured()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            if (SessionState.GetBool("AdMobBridge_TestIdsChecked_v1", false)) return;
            SessionState.SetBool("AdMobBridge_TestIdsChecked_v1", true);

            try
            {
                Type settingsType = Type.GetType("GoogleMobileAds.Editor.GoogleMobileAdsSettings, GoogleMobileAds.Editor");
                if (settingsType == null) return;

                MethodInfo loadMethod = settingsType.GetMethod("LoadInstance", BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public);
                UnityEngine.Object settingsObj = loadMethod?.Invoke(null, null) as UnityEngine.Object;
                if (settingsObj == null) return;

                SerializedObject so = new SerializedObject(settingsObj);
                SerializedProperty androidProp = so.FindProperty("adMobAndroidAppId");
                SerializedProperty iosProp = so.FindProperty("adMobIOSAppId");

                bool changed = false;
                if (androidProp != null && string.IsNullOrWhiteSpace(androidProp.stringValue))
                {
                    androidProp.stringValue = ANDROID_TEST_APP_ID;
                    changed = true;
                }
                if (iosProp != null && string.IsNullOrWhiteSpace(iosProp.stringValue))
                {
                    iosProp.stringValue = IOS_TEST_APP_ID;
                    changed = true;
                }

                if (changed)
                {
                    so.ApplyModifiedPropertiesWithoutUndo();
                    EditorUtility.SetDirty(settingsObj);
                    AssetDatabase.SaveAssets();
                    Debug.Log("[AdMobEditorBridge] Configured Google AdMob official Test App IDs in GoogleMobileAdsSettings.");
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[AdMobEditorBridge] Could not auto-configure GoogleMobileAdsSettings: {ex.Message}");
            }
        }
    }
}
#endif
