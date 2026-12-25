using UnityEditor; using UnityEditor.Build; using UnityEditor.Build.Reporting; using UnityEngine;
/// The browser version. Run by web.sh, in a copy of the project where web/Loader.cs replaces the real one.
public static class WebBuild {
  public static void Build(){
    PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Disabled; // web.sh zips it, and the page unzips it
    PlayerSettings.WebGL.initialMemorySize = 256; PlayerSettings.WebGL.dataCaching = false; // the page loads from memory, so there is nothing to cache
    var r = BuildPipeline.BuildPlayer(new BuildPlayerOptions { scenes = new[]{ "Assets/Main.unity" }, target = BuildTarget.WebGL, targetGroup = BuildTargetGroup.WebGL, locationPathName = "Out/Web" });
    if (r.summary.result != BuildResult.Succeeded) { Debug.LogError("WEB FAILED: " + r.summary.result); EditorApplication.Exit(1); }
  }
}
