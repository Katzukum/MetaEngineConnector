using System.IO;
using UnityEditor;
using UnityEngine;

public static class ExportMateRemotePackage
{
    // Menu: Tools -> Mate Remote -> Export .unitypackage
    [MenuItem("Tools/Mate Remote/Export .unitypackage")]
    public static void ExportPackage()
    {
        // Files to include from the plugin. Ensure these paths exist in the project.
        string[] assets = new string[]
        {
            "Assets/Plugins/MainThreadDispatcher.cs",
            "Assets/Plugins/ExternalControlServer.cs",
            "Assets/Plugins/RemoteAvatarAdapter.cs"
        };

        // Optional DLLs - include them if present
        string websocketDll = "Assets/Plugins/websocket-sharp.dll";
        string newtonsoftDll = "Assets/Plugins/Newtonsoft.Json.dll";

        var assetList = new System.Collections.Generic.List<string>(assets);

        bool missingWarning = false;

        if (File.Exists(websocketDll))
        {
            assetList.Add(websocketDll);
        }
        else
        {
            Debug.LogWarning($"Optional DLL not found: {websocketDll}. The package will be exported without it. Add the DLL before export to include it.");
            missingWarning = true;
        }

        if (File.Exists(newtonsoftDll))
        {
            assetList.Add(newtonsoftDll);
        }
        else
        {
            Debug.LogWarning($"Optional DLL not found: {newtonsoftDll}. The package will be exported without it. Add the DLL before export to include it.");
            missingWarning = true;
        }

        // Add documentation files if they exist
        string docsPath = "Assets/Plugins/Docs";
        if (Directory.Exists(docsPath))
        {
            assetList.Add(docsPath);
        }
        else
        {
            // also try top-level docs in project
            if (Directory.Exists("unity-plugin/docs"))
                assetList.Add("unity-plugin/docs");
        }

        string outFile = Path.Combine(Directory.GetCurrentDirectory(), "mate-engine-remote-api.unitypackage");

        try
        {
            AssetDatabase.ExportPackage(assetList.ToArray(), outFile, ExportPackageOptions.Recurse | ExportPackageOptions.IncludeDependencies);
            Debug.Log($"Exported package to: {outFile}");
            if (missingWarning)
                Debug.LogWarning("Some optional DLLs were missing and therefore not included. See console for details.");
        }
        catch (System.Exception ex)
        {
            Debug.LogError("Failed to export package: " + ex);
        }
    }
}