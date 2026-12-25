using System; using System.IO; using System.Text; using UnityEditor; using UnityEngine;
// Shaders can't be compiled by the game, so new ones travel inside the update, already compiled. Mac only for now.
// Windows would get them if Assets/Shaders moved into Assets/Resources, but then everyone has to download the game again.
public static class ShaderPacker {
  const string OUT = "Assets/Scripts/ShaderPack.cs";
  [MenuItem("Baad Wars/Pack shaders")] public static void Pack() {
    if (!File.ReadAllText("Packages/manifest.json").Contains("modules.assetbundle")) throw new Exception("Put \"com.unity.modules.assetbundle\": \"1.0.0\" into Packages/manifest.json first, and take it out again afterwards (left in, everyone has to download the game again)");
    foreach (var (n, inst) in new[] { ("GoofyPaint", true), ("UILayer", false), ("SnowFade", true) }) { var p = $"Assets/Shaders/{n}.mat"; var m = AssetDatabase.LoadAssetAtPath<Material>(p); if (!m) { m = new Material(AssetDatabase.LoadAssetAtPath<Shader>($"Assets/Shaders/{n}.shader")); m.enableInstancing = inst; AssetDatabase.CreateAsset(m, p); } }
    AssetDatabase.SaveAssets(); var tmp = Path.GetFullPath("Temp/ShaderPack"); Directory.CreateDirectory(tmp);
    var ok = BuildPipeline.BuildAssetBundles(tmp, new[] { new AssetBundleBuild { assetBundleName = "mac", assetNames = new[] { "Assets/Shaders/GoofyPaint.mat", "Assets/Shaders/UILayer.mat", "Assets/Shaders/SnowFade.mat" } } }, BuildAssetBundleOptions.ForceRebuildAssetBundle, BuildTarget.StandaloneOSX);
    if (!ok) throw new Exception("Shader pack failed"); var b = File.ReadAllBytes(tmp + "/mac"); var s = Convert.ToBase64String(b); var o = new StringBuilder("// Made by Baad Wars > Pack shaders. Don't edit.\nstatic class ShaderPack { public const string Mac =\n"); for (int i = 0; i < s.Length; i += 16000) o.Append(i > 0 ? "+\n" : "").Append('"').Append(s, i, Math.Min(16000, s.Length - i)).Append('"'); File.WriteAllText(OUT, o.Append("; }\n").ToString());
    Debug.Log($"PACKED {b.Length / 1024} KB"); AssetDatabase.Refresh(); if (Application.isBatchMode) EditorApplication.Exit(0);
  }
}
