using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace MetroKapisi.EditorAraclari
{
    public static class Derleme
    {
        public static void MacDerle()
        {
            var r = BuildPipeline.BuildPlayer(new BuildPlayerOptions { scenes = new[] { MenuSceneBuilder.SplashPath, MenuSceneBuilder.MenuPath, Kurulum.Sahne }, locationPathName = "Builds/PassengerPusherV3.app", target = BuildTarget.StandaloneOSX, options = BuildOptions.None });
            bool ok = r.summary.result == UnityEditor.Build.Reporting.BuildResult.Succeeded;
            File.WriteAllText("/tmp/mk_derleme.txt", "sonuc=" + r.summary.result + " hata=" + r.summary.totalErrors + " boyut_mb=" + (r.summary.totalSize / 1048576f).ToString("0.0") + " sure_sn=" + r.summary.totalTime.TotalSeconds.ToString("0"));
            if (Application.isBatchMode) EditorApplication.Exit(ok ? 0 : 1);
        }
    }
}
