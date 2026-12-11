using System;
using System.Diagnostics;
using System.IO;
using UnityEditor;
using UnityEditor.Android;
using UnityEngine;

/// <summary>
/// Builds the signed AAB and APK. The key lives outside the repository and the password
/// is only typed in here: it is never written to a file, so it cannot get into Git.
/// </summary>
public class ReleaseWindow : EditorWindow
{
    public const string Alias = "lastsignal";
    private const int MinPassword = 6; // keytool does not accept less

    public static string KeyPath => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "LastSignal-keys", "lastsignal.keystore");

    private string password = "";
    private string repeated = "";

    [MenuItem("Tools/Last Signal/Build signed AAB + APK")]
    private static void Open() => GetWindow<ReleaseWindow>(true, "Signed build").minSize = new Vector2(460f, 240f);

    private void OnGUI()
    {
        bool newKey = !File.Exists(KeyPath);
        EditorGUILayout.HelpBox(newKey
            ? $"There is no key yet. It will be created here:\n{KeyPath}\n\nThink of a password and write it down. Without the key and the password the game cannot be updated in the store."
            : $"Key: {KeyPath}\nEnter its password.", newKey ? MessageType.Warning : MessageType.Info);

        password = EditorGUILayout.PasswordField("Password", password);
        if (newKey) repeated = EditorGUILayout.PasswordField("Repeat the password", repeated);

        PlayerSettings.bundleVersion = EditorGUILayout.DelayedTextField("Version", PlayerSettings.bundleVersion);
        PlayerSettings.Android.bundleVersionCode = EditorGUILayout.DelayedIntField("Version code", PlayerSettings.Android.bundleVersionCode);

        string problem = password.Length < MinPassword ? $"The password needs at least {MinPassword} characters."
            : newKey && password != repeated ? "The passwords are different." : "";
        if (problem.Length > 0) EditorGUILayout.LabelField(problem);

        EditorGUI.BeginDisabledGroup(problem.Length > 0);
        bool build = GUILayout.Button("Build", GUILayout.Height(32f));
        EditorGUI.EndDisabledGroup();
        if (!build) return;

        // A build is not allowed to start while the window is being drawn.
        EditorApplication.delayCall += () => Build(newKey);
        GUIUtility.ExitGUI();
    }

    private void Build(bool newKey)
    {
        try
        {
            if (newKey) CreateKey(KeyPath, password);
            BuildScript.BuildSigned(KeyPath, password);
            EditorUtility.RevealInFinder(BuildScript.ReleaseApk);
        }
        catch (Exception e)
        {
            EditorUtility.DisplayDialog("Signed build", e.Message, "OK");
        }
        password = repeated = "";
    }

    public static void CreateKey(string path, string password)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path));
        string keytool = Path.Combine(AndroidExternalToolsSettings.jdkRootPath, "bin", "keytool");
        var start = new ProcessStartInfo(keytool,
            $"-genkeypair -keystore \"{path}\" -storetype PKCS12 -alias {Alias} -keyalg RSA -keysize 2048 -validity 10000 " +
            "-dname \"CN=Last Signal Team, O=Narxoz University, C=KZ\" -storepass:env LASTSIGNAL_PASSWORD")
        {
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardOutput = true,
        };
        start.EnvironmentVariables["LASTSIGNAL_PASSWORD"] = password; // not an argument: those are visible to other programs

        using Process process = Process.Start(start);
        string output = process.StandardOutput.ReadToEnd();
        process.WaitForExit();
        if (process.ExitCode != 0) throw new Exception("The key was not created. " + output);
    }
}
