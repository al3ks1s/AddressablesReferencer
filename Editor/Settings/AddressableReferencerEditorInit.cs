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

        [Serializable]
        private class PackageVersionInfo
        {
            public string version;
        }

        private const string m_EditorInitializedBoolName = nameof(m_EditorInitializedBoolName);

        static AddressableReferencerEditorInit()
        {
            if (!AddressableReferencerDefaultObject.SettingsExists)
            {
                AddressableReferencerDefaultObject.InitialSetup();
            }

            EditorApplication.delayCall += () =>
            {
                UpdateReferencer();
            };
        }

        private static void UpdateReferencer()
        {


            if (Application.isBatchMode || EditorApplication.isPlayingOrWillChangePlaymode)
                return;

            if (!AddressableReferencerDefaultObject.SettingsExists)
                return;

            if (!EditorPrefs.GetBool("AddressableReferencerAutomaticUpdateInitialized"))
            {
                AddressableReferencerDefaultObject.Settings.AutoUpdate = EditorUtility.DisplayDialog("AddressablesReferencer - Automatic Update", "Do you want to enable automatic updates for AddressablesReferencer? (Only applies from Git source)\n\nThis can later be changed in the AddressableReferencerSetting at Assets/AddressableReferencerData", "Yes", "No");
                EditorPrefs.SetBool("AddressableReferencerAutomaticUpdateInitialized", true);
                EditorUtility.SetDirty(AddressableReferencerDefaultObject.Settings);
                AssetDatabase.SaveAssets();
            }

            if (!AddressableReferencerDefaultObject.Settings.AutoUpdate)
                return;

            if (SessionState.GetBool("AddressableReferencerUpdateChecked", false)) return;
            SessionState.SetBool("AddressableReferencerUpdateChecked", true);

            var info = UnityEditor.PackageManager.PackageInfo.FindForAssembly(typeof(AddressableReferencerEditorInit).Assembly);
            if (info == null || info.source != PackageSource.Git || info.git == null)
                return;

            var revision = string.IsNullOrEmpty(info.git.revision) ? "main" : info.git.revision;
            if (!TryFetchGitVersion(info.repository.url, out var gitVersion, info.git.revision))
                return;

            if (!System.Version.TryParse(info.version, out var local) || !System.Version.TryParse(gitVersion, out var remote) || remote <= local)
                return;


            var url = string.IsNullOrEmpty(info.git.revision) ? $"{info.repository.url}.git" : $"{info.repository.url}.git#{info.git.revision}";

            Debug.Log($"{info.name} has a new version available. Installing version {gitVersion} from {url}");

            Client.Add(url);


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

                var info = JsonUtility.FromJson<PackageVersionInfo>(request.downloadHandler.text);
                version = info.version;

                if (info == null || string.IsNullOrEmpty(info.version))
                    return false;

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