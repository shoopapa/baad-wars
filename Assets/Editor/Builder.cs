using System; using System.Diagnostics; using System.IO; using System.Linq; using System.Text;
using UnityEditor; using UnityEditor.Build; using UnityEditor.Build.Player; using UnityEditor.SceneManagement; using UnityEngine; using Debug = UnityEngine.Debug;

// The game code is not built into the players (only into the browser version, see WebBuild.cs). It ships as a signed package that Loader (Assets/Boot) verifies and runs.
class LeaveGameOut : IFilterBuildAssemblies {
  public int callbackOrder => 0;
  public string[] OnFilterAssemblies(BuildOptions o, string[] a) => EditorUserBuildSettings.activeBuildTarget == BuildTarget.WebGL ? a : a.Where(x => !Path.GetFileName(x).StartsWith("BaadGame_")).ToArray();
}

public static class Builder {
  const string NAME = "BaadGame_000000000000", BUNDLED = "Assets/StreamingAssets/game.baad";
  static string Key => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".baadwars/signing-key.pem");
  static string Updates => Environment.GetEnvironmentVariable("BAAD_UPDATES") ?? Path.Combine(Application.persistentDataPath, "updates");

  [InitializeOnLoadMethod] static void Init(){ EditorApplication.delayCall += () => { if (!File.Exists("Assets/Main.unity")) Setup(); }; }
  public static void Setup(){
    var so = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset")[0]);
    var ih = so.FindProperty("activeInputHandler"); if (ih != null) { ih.intValue = 0; so.ApplyModifiedPropertiesWithoutUndo(); }
    PlayerSettings.productName = "Baad Wars"; PlayerSettings.companyName = "Baad"; PlayerSettings.runInBackground = true;
    PlayerSettings.fullScreenMode = FullScreenMode.Windowed; PlayerSettings.defaultScreenWidth = 1280; PlayerSettings.defaultScreenHeight = 720; PlayerSettings.resizableWindow = true;
    PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Standalone, "com.baad.wars");
    PlayerSettings.SetManagedStrippingLevel(NamedBuildTarget.Standalone, ManagedStrippingLevel.Disabled); // updates may use engine code the first build didn't
    var s = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single); EditorSceneManager.SaveScene(s, "Assets/Main.unity");
    EditorBuildSettings.scenes = new[]{ new EditorBuildSettingsScene("Assets/Main.unity", true) }; AssetDatabase.SaveAssets();
  }

  /// Compile only the game code, stamp a version, sign it. Works for every platform.
  static byte[] Pack(out long version){
    if (!File.Exists(Key)) throw new Exception("Signing key missing: " + Key);
    var tmp = Path.GetFullPath("Temp/BaadPack"); Directory.CreateDirectory(tmp);
    var r = PlayerBuildInterface.CompilePlayerScripts(new ScriptCompilationSettings { target = BuildTarget.StandaloneOSX, group = BuildTargetGroup.Standalone }, tmp);
    if (r.assemblies == null || !r.assemblies.Any(a => a.StartsWith(NAME))) throw new Exception("Game code did not compile");
    version = long.Parse(DateTime.UtcNow.ToString("yyMMddHHmmss"));
    if (Directory.Exists(Updates)) foreach (var f in Directory.GetFiles(Updates, "*.baad")) if (long.TryParse(Path.GetFileNameWithoutExtension(f), out var v) && v >= version) version = v + 1;
    var dll = File.ReadAllBytes(Path.Combine(tmp, NAME + ".dll"));
    // Every version needs its own assembly name so it can load next to the old one: overwrite the zeros in place (same length).
    byte[] from = Encoding.ASCII.GetBytes(NAME), to = Encoding.ASCII.GetBytes("BaadGame_" + version.ToString("D12")); int hits = 0;
    for (int i = 0; i + from.Length <= dll.Length; i++) { int j = 0; while (j < from.Length && dll[i + j] == from[j]) j++; if (j == from.Length) { Buffer.BlockCopy(to, 0, dll, i, to.Length); hits++; } }
    if (hits == 0) throw new Exception("Could not stamp version");
    var head = Encoding.ASCII.GetBytes("BAADPK01").Concat(BitConverter.GetBytes(version)).ToArray();
    string bodyF = Path.Combine(tmp, "body"), sigF = Path.Combine(tmp, "sig"); File.WriteAllBytes(bodyF, head.Concat(dll).ToArray());
    var p = Process.Start(new ProcessStartInfo("/usr/bin/openssl", $"dgst -sha256 -sign \"{Key}\" -out \"{sigF}\" \"{bodyF}\"") { UseShellExecute = false, RedirectStandardError = true });
    var err = p.StandardError.ReadToEnd(); p.WaitForExit(); if (p.ExitCode != 0) throw new Exception("Signing failed: " + err);
    var sig = File.ReadAllBytes(sigF); var pk = head.Concat(BitConverter.GetBytes(dll.Length)).Concat(BitConverter.GetBytes(sig.Length)).Concat(dll).Concat(sig).ToArray();
    Loader.Parse(pk); // same check the players run
    return pk;
  }
  static void Run(Action a){ try { a(); if (Application.isBatchMode) EditorApplication.Exit(0); } catch (Exception e) { Debug.LogError("SHIP FAILED: " + e); if (Application.isBatchMode) EditorApplication.Exit(1); } }

  [MenuItem("Baad Wars/Ship update")] public static void Ship() => Run(() => {
    var pk = Pack(out var v); Directory.CreateDirectory(Updates); var f = Path.Combine(Updates, v + ".baad"); File.WriteAllBytes(f + ".tmp", pk); File.Move(f + ".tmp", f);
    Debug.Log($"SHIPPED {v} ({pk.Length / 1024} KB) -> {f}");
  });
  [MenuItem("Baad Wars/Build full apps")] public static void BuildAll() => Run(() => {
    Setup(); var pk = Pack(out var v); Directory.CreateDirectory("Assets/StreamingAssets"); File.WriteAllBytes(BUNDLED, pk); AssetDatabase.Refresh();
    var outDir = Environment.GetEnvironmentVariable("BAAD_OUT") ?? "Ship";
    Player(BuildTarget.StandaloneWindows64, outDir + "/BaadWars-Windows/BaadWars.exe");
    UnityEditor.OSXStandalone.UserBuildSettings.architecture = OSArchitecture.x64ARM64; Player(BuildTarget.StandaloneOSX, outDir + "/BaadWars-Mac/BaadWars.app");
    Debug.Log("SHIPPED full apps " + v);
  });
  static void Player(BuildTarget t, string path){
    var r = BuildPipeline.BuildPlayer(new BuildPlayerOptions { scenes = new[]{"Assets/Main.unity"}, locationPathName = path, target = t, targetGroup = BuildTargetGroup.Standalone });
    if (r.summary.result != UnityEditor.Build.Reporting.BuildResult.Succeeded) throw new Exception(t + " build " + r.summary.result);
  }
}
