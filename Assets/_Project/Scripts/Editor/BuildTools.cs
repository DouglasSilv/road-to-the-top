using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace RumoAoTopo.EditorTools
{
    /// <summary>
    /// Geração de APK de teste.
    /// Menu: "Rumo ao Topo/Android/...". Linha de comando: -executeMethod RumoAoTopo.EditorTools.BuildTools.BuildApkCli
    /// O APK sai assinado com a chave de debug do Unity (serve para instalar e testar; não serve para a Play Store).
    /// </summary>
    public static class BuildTools
    {
        public const string ApkPath = "Builds/Android/RumoAoTopo.apk";

        [MenuItem("Rumo ao Topo/Android/Gerar APK", priority = 40)]
        public static void BuildApkMenu()
        {
            if (Build(false)) EditorUtility.RevealInFinder(ApkPath);
        }

        [MenuItem("Rumo ao Topo/Android/Gerar APK e instalar no celular (USB)", priority = 41)]
        public static void BuildAndRunMenu() => Build(true);

        public const string AabPath = "Builds/Android/RumoAoTopo.aab";

        /// <summary>
        /// Pacote para a Play Store (.aab). Precisa da chave de upload configurada em
        /// Project Settings > Player > Publishing Settings (sem ela o Unity assina com a chave de debug, que a Play recusa).
        /// </summary>
        [MenuItem("Rumo ao Topo/Android/Gerar AAB para a Play Store", priority = 42)]
        public static void BuildAabMenu()
        {
            if (Build(false, true)) EditorUtility.RevealInFinder(AabPath);
        }

        /// <summary>Para uso em modo batch. Sai com código 0 em caso de sucesso e 1 em caso de falha.</summary>
        public static void BuildApkCli()
        {
            bool ok = false;
            try { ok = Build(false); }
            catch (Exception e) { Debug.LogError("[Build] " + e); }
            EditorApplication.Exit(ok ? 0 : 1);
        }

        static bool Build(bool runOnDevice, bool appBundle = false)
        {
            if (!File.Exists(PrototypeSetup.ScenePath)) PrototypeSetup.SetupSilently();
            PrototypeSetup.ConfigurePlayer(); // garante retrato e IL2CPP mesmo em projetos já configurados

            string output = appBundle ? AabPath : ApkPath;
            Directory.CreateDirectory(Path.GetDirectoryName(output));
            EditorUserBuildSettings.buildAppBundle = appBundle;
            if (appBundle)
            {
                // cada envio à Play precisa de um número de versão maior
                PlayerSettings.Android.bundleVersionCode = Math.Max(1, PlayerSettings.Android.bundleVersionCode + 1);
                if (!PlayerSettings.Android.useCustomKeystore)
                    Debug.LogWarning("[Build] Sem chave de upload: configure em Player > Publishing Settings antes de enviar à Play Store.");
            }

            var options = new BuildPlayerOptions
            {
                scenes = new[] { PrototypeSetup.ScenePath },
                locationPathName = output,
                target = BuildTarget.Android,
                targetGroup = BuildTargetGroup.Android,
                options = runOnDevice ? BuildOptions.AutoRunPlayer : BuildOptions.None
            };

            var report = BuildPipeline.BuildPlayer(options);
            var s = report.summary;
            if (s.result == BuildResult.Succeeded)
            {
                Debug.Log($"[Build] Gerado: {Path.GetFullPath(output)} ({s.totalSize / (1024f * 1024f):0.0} MB, {s.totalTime.TotalMinutes:0.0} min)");
                return true;
            }
            Debug.LogError($"[Build] Falhou ({s.result}). Erros: {s.totalErrors}. Veja as mensagens vermelhas acima.");
            return false;
        }
    }
}
