#if UNITY_EDITOR
using UnityEngine;
using UnityEditor;
using UnityEditor.Build;
using System;
using System.Collections.Generic;

/// <summary>
/// Keeps UNITY_PURCHASING / GOOGLE_MOBILE_ADS in sync with the SDKs actually present in the project.
///
/// Lives in its own Editor-only assembly (Majapahit.Editor.Defines.asmdef) with no references to game code,
/// so it still compiles and repairs the defines even when Assembly-CSharp is broken by a removed SDK.
/// </summary>
[InitializeOnLoad]
public static class MajapahitSdkDefineSymbols
{
    private struct SdkDefine
    {
        public string symbol;
        public string probeTypeName; // fully-qualified type that only exists when the SDK is installed
        public SdkDefine(string symbol, string probeTypeName) { this.symbol = symbol; this.probeTypeName = probeTypeName; }
    }

    private static readonly SdkDefine[] Sdks =
    {
        new SdkDefine("UNITY_PURCHASING", "UnityEngine.Purchasing.UnityPurchasing"),
        new SdkDefine("GOOGLE_MOBILE_ADS", "GoogleMobileAds.Api.MobileAds")
    };

    private static readonly NamedBuildTarget[] Targets =
    {
        NamedBuildTarget.Android,
        NamedBuildTarget.iOS,
        NamedBuildTarget.Standalone
    };

    static MajapahitSdkDefineSymbols()
    {
        // Defer until the editor is idle so we never trigger a recompile in the middle of a domain reload.
        EditorApplication.delayCall += SyncDefines;
    }

    [MenuItem("Majapahit Tycoon/4c. Refresh SDK Define Symbols", priority = 22)]
    public static void SyncDefines()
    {
        bool changedAny = false;
        foreach (NamedBuildTarget target in Targets)
        {
            string current = PlayerSettings.GetScriptingDefineSymbols(target);
            List<string> symbols = new List<string>(current.Split(new[] { ';' }, StringSplitOptions.RemoveEmptyEntries));

            bool changed = false;
            foreach (SdkDefine sdk in Sdks)
            {
                bool installed = TypeExists(sdk.probeTypeName);
                bool defined = symbols.Contains(sdk.symbol);
                if (installed && !defined) { symbols.Add(sdk.symbol); changed = true; }
                else if (!installed && defined) { symbols.Remove(sdk.symbol); changed = true; }
            }

            if (!changed) continue;
            PlayerSettings.SetScriptingDefineSymbols(target, string.Join(";", symbols.ToArray()));
            changedAny = true;
        }

        if (changedAny)
            Debug.Log("[Majapahit Tycoon] SDK define symbols updated (UNITY_PURCHASING / GOOGLE_MOBILE_ADS). Scripts will recompile.");
    }

    private static bool TypeExists(string fullName)
    {
        foreach (System.Reflection.Assembly assembly in AppDomain.CurrentDomain.GetAssemblies())
        {
            if (assembly.GetType(fullName, false) != null) return true;
        }
        return false;
    }
}
#endif
