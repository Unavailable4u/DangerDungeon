using System.IO;
using System.IO.Compression;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

// Menu: DangerDungeon > Build for Web. Builds the game and zips it, ready to upload.
public static class WebBuild
{
    const string Folder = "Builds/Web";
    const string Zip = "Builds/DangerDungeon-web.zip";

    [MenuItem("DangerDungeon/Build for Web")]
    public static void Build()
    {
        PlayerSettings.companyName = "Unavailable4u";
        PlayerSettings.productName = "DangerDungeon";

        // Gzip with a fallback loads on any web host, with no server settings
        PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Gzip;
        PlayerSettings.WebGL.decompressionFallback = true;

        if (Directory.Exists(Folder)) Directory.Delete(Folder, true);

        var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
        {
            scenes = new[] { "Assets/Scenes/SampleScene.unity" },
            locationPathName = Folder,
            targetGroup = BuildTargetGroup.WebGL,
            target = BuildTarget.WebGL,
            options = BuildOptions.None
        });

        if (report.summary.result != BuildResult.Succeeded)
        {
            Debug.LogError("Web build failed. Look at the errors above this line.");
            return;
        }

        // index.html must sit at the top level of the zip
        if (File.Exists(Zip)) File.Delete(Zip);
        ZipFile.CreateFromDirectory(Folder, Zip, System.IO.Compression.CompressionLevel.Optimal, false);

        Debug.Log("Web build ready: " + Path.GetFullPath(Zip));
        EditorUtility.RevealInFinder(Zip);
    }
}
