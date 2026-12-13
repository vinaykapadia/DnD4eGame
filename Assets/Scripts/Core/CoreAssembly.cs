namespace DnD4e.Core
{
    /// <summary>
    /// Marker for the pure C# rules assembly. It has no UnityEngine references;
    /// tests use it to confirm the assembly builds and loads.
    /// </summary>
    public static class CoreAssembly
    {
        public const string Name = "DnD4e.Core";
    }
}
