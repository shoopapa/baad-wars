// The browser version gets this instead of Assets/Boot/Loader.cs (web.sh swaps it in). Same names, but nothing to update: the page always brings the right version.
using System;

public static class Loader {
    public static long Version { get; set; } public static bool Dev => false; public static bool Swapped => false; public static bool CustomPort => false; public static int Port => 7787;
    public static string PendingIp, PendingName;
    public class Package { public long version; public byte[] dll, raw; }
    public enum Result { Same, Updated, Failed }
    public static Package Parse(byte[] b) => throw new NotSupportedException();
    public static Result Sync(string ip, out string why) { why = null; return Result.Same; }
    public static bool NewerReady() => false; public static void Healthy() { } public static void Swap() { } public static void Serve(bool on) { }
}
