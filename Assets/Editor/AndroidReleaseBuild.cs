using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

/// <summary>
/// Build file AAB để tải lên Google Play. Gọi qua <c>scripts/build-android.ps1</c>, không gọi tay.
/// Thông tin ký lấy từ biến môi trường của đúng lần chạy đó. Repo công khai, nên script trả lại
/// các file cấu hình Unity tự ghi sau khi build.
/// </summary>
public static class AndroidReleaseBuild
{
    public static void Build()
    {
        string output = Env("CAROM_AAB_PATH");
        if (string.IsNullOrEmpty(output)) throw new BuildFailedException("Thiếu CAROM_AAB_PATH.");
        bool testSigning = Env("CAROM_TEST_SIGNING") == "1";

        try
        {
            PlayerSettings.Android.useCustomKeystore = !testSigning;
            if (!testSigning)
            {
                PlayerSettings.Android.keystoreName = Required("CAROM_KEYSTORE_PATH");
                PlayerSettings.Android.keystorePass = Required("CAROM_KEYSTORE_PASS");
                PlayerSettings.Android.keyaliasName = Required("CAROM_KEY_ALIAS");
                PlayerSettings.Android.keyaliasPass = Required("CAROM_KEY_PASS");
            }
            EditorUserBuildSettings.buildAppBundle = true;

            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(output)));
            BuildReport report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray(),
                locationPathName = output,
                target = BuildTarget.Android,
                targetGroup = BuildTargetGroup.Android,
                options = BuildOptions.None,
            });
            if (report.summary.result != BuildResult.Succeeded)
                throw new BuildFailedException("Build AAB hỏng: " + report.summary.result);
            Debug.Log("Build AAB xong: " + output);
        }
        finally
        {
            PlayerSettings.Android.keystorePass = "";
            PlayerSettings.Android.keyaliasPass = "";
        }
    }

    static string Env(string name) => Environment.GetEnvironmentVariable(name);

    static string Required(string name)
    {
        string value = Env(name);
        if (string.IsNullOrEmpty(value)) throw new BuildFailedException("Thiếu " + name + ".");
        return value;
    }
}
