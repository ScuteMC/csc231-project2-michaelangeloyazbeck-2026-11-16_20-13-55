using System;
using System.IO;
using System.IO.Compression;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;
using VesperTwilightCourier;
using ZipCompression = System.IO.Compression.CompressionLevel;

public static partial class LevelBuilder
{
    [MenuItem("Vesper/Build itch.io Web ZIP")]
    public static void BuildWebPlayer()
    {
        if (!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.WebGL, BuildTarget.WebGL))
        {
            throw new InvalidOperationException("Install Web Build Support for Unity 6000.5.1f1.");
        }

        string[] scenes = EnabledBuildScenes();
        if (!scenes.SequenceEqual(Enumerable.Range(0, Campaign.LevelCount).Select(CampaignScenePath)))
        {
            throw new InvalidOperationException("Enable Noctis Reach, Floodgate Archive and Eclipse Crown in campaign order.");
        }

        string builds = Path.GetFullPath("Builds");
        string staging = Path.Combine(builds, "vesper-web-" + Guid.NewGuid().ToString("N"));
        string output = Path.Combine(staging, "VesperWeb");
        string zip = Path.Combine(builds, "VesperTwilightCourier-WebGL.zip");
        Directory.CreateDirectory(staging);

        bool previousFallback = PlayerSettings.WebGL.decompressionFallback;
        try
        {
            // The loader can decompress its assets when the host serves them without encoding headers.
            PlayerSettings.WebGL.decompressionFallback = true;
            BuildReport report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = scenes,
                locationPathName = output,
                target = BuildTarget.WebGL,
                options = BuildOptions.None
            });
            if (report.summary.result != BuildResult.Succeeded)
            {
                throw new InvalidOperationException($"Web build failed: {report.summary.result} ({report.summary.totalErrors} errors).");
            }

            PackageWebBuild(output, zip);
            Debug.Log($"Created itch.io browser ZIP: {zip}");
        }
        finally
        {
            PlayerSettings.WebGL.decompressionFallback = previousFallback;
            if (Path.GetDirectoryName(staging) == builds && Directory.Exists(staging))
            {
                Directory.Delete(staging, recursive: true);
            }
        }
    }

    internal static void PackageWebBuild(string output, string zip)
    {
        string playerFiles = Path.Combine(output, "Build");
        FileInfo entryPoint = new FileInfo(Path.Combine(output, "index.html"));
        if (!entryPoint.Exists || entryPoint.Length == 0 || !Directory.Exists(playerFiles))
        {
            throw new InvalidDataException("The Web build needs index.html and the Unity player files.");
        }

        string[] files = Directory.GetFiles(playerFiles);
        foreach (string extension in new[] { ".loader.js", ".framework.js", ".wasm", ".data" })
        {
            if (!files.Any(path => new FileInfo(path).Length > 0 &&
                (path.EndsWith(extension, StringComparison.Ordinal) ||
                 path.EndsWith(extension + ".unityweb", StringComparison.Ordinal) ||
                 path.EndsWith(extension + ".gz", StringComparison.Ordinal) ||
                 path.EndsWith(extension + ".br", StringComparison.Ordinal))))
            {
                throw new InvalidDataException($"The Unity player build is missing its {extension} file.");
            }
        }

        string temporaryZip = zip + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            ZipFile.CreateFromDirectory(output, temporaryZip, ZipCompression.Fastest, includeBaseDirectory: false);
            if (File.Exists(zip))
                File.Replace(temporaryZip, zip, null);
            else
                File.Move(temporaryZip, zip);
        }
        finally
        {
            File.Delete(temporaryZip);
        }
    }
}
