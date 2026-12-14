// Stand-ins for the few UnityEngine members the Data loaders use, so Core + Data build outside Unity.
namespace UnityEngine
{
    internal static class Application
    {
        public static string Root = System.IO.Path.GetFullPath(".");
        public static bool isEditor => true;
        public static string dataPath => System.IO.Path.Combine(Root, "Assets");
        public static string streamingAssetsPath => dataPath;
    }

    internal static class Debug
    {
        public static void Log(object o) => System.Console.WriteLine(o);
        public static void LogWarning(object o) => System.Console.WriteLine(o);
    }
}
