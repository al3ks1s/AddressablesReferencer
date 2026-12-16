using Newtonsoft.Json.Linq;
using System;
using UnityEditor;
using UnityEditor.PackageManager;
using UnityEngine;
using UnityEngine.Networking;

namespace AddressableReferencer.Editor.Settings
{

    [InitializeOnLoad]
    public class AddressableReferencerEditorInit : ScriptableObject
    {

        private const string m_EditorInitializedBoolName = nameof(m_EditorInitializedBoolName);

        static AddressableReferencerEditorInit()
        {
            if (!AddressableReferencerDefaultObject.SettingsExists)
            {
                AddressableReferencerDefaultObject.InitialSetup();
            }

            UpdateReferencer();
        }

        private static void UpdateReferencer()
        {
            if (AddressableReferencerDefaultObject.SettingsExists)
            {

                if (!EditorPrefs.GetBool("AddressableReferencerAutomaticUpdateInitialized"))
                {
                    AddressableReferencerDefaultObject.Settings.AutoUpdate = EditorUtility.DisplayDialog("AddressablesReferencer - Automatic Update", "Do you want to enable automatic updates for AddressablesReferencer? \n\nThis can later be changed in the AddressableReferencerSetting at Assets/AddressableReferencerData", "Yes", "No");
                    EditorPrefs.SetBool("AddressableReferencerAutomaticUpdateInitialized", true);
                }

                if (!AddressableReferencerDefaultObject.Settings.AutoUpdate)
                    return;

                var info = UnityEditor.PackageManager.PackageInfo.FindForAssembly(typeof(AddressableReferencerEditorInit).Assembly);
                if (info.source == PackageSource.Local || info.source == PackageSource.LocalTarball)
                    return;

                TryFetchGitVersion(info.repository.url, out var gitVersion, info.git.revision);

                if (info.version == gitVersion)
                    return;

                Debug.Log($"{info.name} has a new version available. Installing version {gitVersion}");
                Client.AddAndRemove(new string[] { info.repository.url });

            }
        }

        public static bool TryFetchGitVersion(string gitUrl, out string version, string branch = "main")
        {
            try
            {
                var packageUrl = $"{gitUrl.Replace("github.com", "raw.githubusercontent.com")}/{branch}/package.json";
                var request = UnityWebRequest.Get(packageUrl);
                var r = request.SendWebRequest();
                while (!r.isDone) { }

#if UNITY_2020_3_OR_NEWER
                if (request.result == UnityWebRequest.Result.ConnectionError || request.result == UnityWebRequest.Result.ProtocolError)
                {
                    version = null;
                    return false;
                }
#else
                if (request.isHttpError || request.isNetworkError) {
                    version = null;
                    return false;
                }
#endif

                var json = request.downloadHandler.text;
                var packageContents = JObject.Parse(json);
                version = packageContents["version"].Value<string>();
                return true;
            }
            catch (Exception e)
            {
                Debug.LogWarning($"Failed to fetch version from \"{gitUrl}\". Exception: {e}");
                version = null;
                return false;
            }
        }

    }
}