using System;
using System.Linq;
using System.Reflection;
using System.Text;

[AttributeUsage(AttributeTargets.Method)]
public sealed class CaseAttribute : Attribute
{
    public readonly string Name;
    public CaseAttribute(string name) { Name = name; }
}

public sealed class CheckFailed : Exception
{
    public CheckFailed(string message) : base(message) { }
}

public static class Check
{
    public static void Equal(object expected, object actual)
    {
        if (!object.Equals(expected, actual)) throw new CheckFailed("expected <" + expected + "> but got <" + actual + ">");
    }

    public static void True(bool condition, string what)
    {
        if (!condition) throw new CheckFailed("not true: " + what);
    }

    public static void Null(object value)
    {
        if (value != null) throw new CheckFailed("expected null but got <" + value + ">");
    }
}

public static class TestRunner
{
    public static int Main()
    {
        Console.OutputEncoding = Encoding.UTF8;
        var failures = 0;
        var cases = typeof(TestRunner).Assembly.GetTypes()
            .SelectMany(type => type.GetMethods(BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic))
            .Select(method => new { Method = method, Case = (CaseAttribute)Attribute.GetCustomAttribute(method, typeof(CaseAttribute)) })
            .Where(found => found.Case != null)
            .OrderBy(found => found.Method.DeclaringType.Name)
            .ToList();
        foreach (var found in cases)
        {
            try
            {
                found.Method.Invoke(null, null);
                Console.WriteLine("ok     " + found.Case.Name);
            }
            catch (TargetInvocationException error)
            {
                failures++;
                Console.WriteLine("FAILED " + found.Case.Name + ": " + Reason(error.InnerException));
            }
        }
        Console.WriteLine(failures == 0 ? cases.Count + " passed" : failures + " of " + cases.Count + " failed");
        return failures;
    }

    static string Reason(Exception error)
    {
        return error is CheckFailed ? error.Message : error.GetType().Name + ": " + error.Message + Environment.NewLine + error.StackTrace;
    }
}
