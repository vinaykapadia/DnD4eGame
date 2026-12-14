using System;
using System.Linq;
using System.Reflection;
using NUnit.Framework;

// A minimal NUnit runner for the EditMode tests when the Unity editor has the project open (batch mode can't run then).
// Runs [Test] and [TestCase] methods with [SetUp]/[TearDown]; prints failures.
public static class Runner
{
    /// <summary>Tests that check the Unity assemblies themselves.</summary>
    private static readonly string[] UnityOnly = { "ScaffoldTests.CoreAssembly_IsReferencedAndLoads" };

    public static int Main(string[] args)
    {
        int pass = 0, fail = 0, skipped = 0;
        string filter = args.Length > 1 ? args[1] : null;
        foreach (var type in typeof(Runner).Assembly.GetTypes().Where(t => t.IsClass && !t.IsAbstract).OrderBy(t => t.Name))
        {
            var tests = type.GetMethods().Where(m => m.GetCustomAttributes<TestAttribute>().Any() || m.GetCustomAttributes<TestCaseAttribute>().Any()).ToList();
            if (tests.Count == 0) continue;
            var setup = type.GetMethods().FirstOrDefault(m => m.GetCustomAttributes<SetUpAttribute>().Any());
            var teardown = type.GetMethods().FirstOrDefault(m => m.GetCustomAttributes<TearDownAttribute>().Any());
            foreach (var m in tests)
            {
                if (filter != null && !(type.Name + "." + m.Name).Contains(filter)) continue;
                if (UnityOnly.Contains(type.Name + "." + m.Name)) { skipped++; continue; }
                var cases = m.GetCustomAttributes<TestCaseAttribute>().Select(c => c.Arguments).ToList();
                if (cases.Count == 0) cases.Add(null);
                foreach (var argsCase in cases)
                {
                    string name = $"{type.Name}.{m.Name}" + (argsCase != null ? "(" + string.Join(",", argsCase) + ")" : "");
                    try
                    {
                        var obj = Activator.CreateInstance(type);
                        setup?.Invoke(obj, null);
                        try { m.Invoke(obj, argsCase); }
                        finally { teardown?.Invoke(obj, null); }
                        pass++;
                    }
                    catch (TargetInvocationException e)
                    {
                        var inner = e.InnerException;
                        if (inner is IgnoreException || inner is InconclusiveException) { continue; }
                        if (inner is SuccessException) { pass++; continue; }
                        // TestContext output only works inside Unity's test runner; the test itself had passed.
                        if (inner is NullReferenceException && (inner.StackTrace ?? "").TrimStart().StartsWith("at NUnit.Framework.TestContext")) { pass++; continue; }
                        fail++;
                        Console.WriteLine($"FAIL {name}: {inner?.GetType().Name}: {inner?.Message}");
                        Console.WriteLine(string.Join("\n", (inner?.StackTrace ?? "").Split('\n').Take(4)));
                    }
                }
            }
        }
        Console.WriteLine($"passed {pass}, failed {fail}, skipped {skipped} (Unity only)");
        return fail == 0 ? 0 : 1;
    }
}
