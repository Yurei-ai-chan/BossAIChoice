using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Runtime.Loader;
using System.Threading;
using GuardTests;

namespace BossChoiceTests;

static class Program
{
    static int _failed, _skipped;

    static int Main(string[] args)
    {
        if (args.Length != 1)
        {
            Console.WriteLine("Pass the tModLoader folder as the argument.");
            return 1;
        }
        UseGameFolder(args[0]);
        InstalledMods.UseGameFolder(args[0]);

        int count = 0;
        foreach (var suite in Suites())
        {
            foreach (var test in suite.GetMethods().Where(method => method.IsStatic && method.GetParameters().Length == 0))
            {
                count++;
                Run($"{suite.Name}.{test.Name}", test.CreateDelegate<Action>());
            }
        }
        Console.WriteLine($"{count - _failed - _skipped}/{count} passed" + (_skipped > 0 ? $", {_skipped} skipped" : ""));
        return _failed == 0 ? 0 : 1;
    }

    // On its own, because some of these classes can only be loaded when the folder of the game is known.
    [MethodImpl(MethodImplOptions.NoInlining)]
    static Type[] Suites() =>
    [
        typeof(UnchangedTests), typeof(PolicyTests), typeof(StateTests), typeof(CollectionTests), typeof(TextTests), typeof(TableTests), typeof(ConfigTests), typeof(ReportTests), typeof(AddedTests), typeof(LifeTests), typeof(MechdusaTests),
        typeof(InstalledModTests), typeof(InstalledBossTests), typeof(InstalledHookTests), typeof(InstalledNewBossTests), typeof(SystemTests), typeof(NetTests), typeof(RushTests), typeof(LoadOrderTests),
        typeof(OldFightsTests),
    ];

    static void UseGameFolder(string folder)
    {
        AssemblyLoadContext.Default.Resolving += (context, name) =>
        {
            string file = name.Name + ".dll";
            string path = Path.Combine(folder, file);
            if (!File.Exists(path))
                path = Directory.EnumerateFiles(Path.Combine(folder, "Libraries"), file, SearchOption.AllDirectories).FirstOrDefault();
            return path == null ? null : context.LoadFromAssemblyPath(path);
        };
        PrepareGame();
    }

    // Without these, Terraria.Main cannot be used at all outside the game. Nothing is written to the folder.
    [MethodImpl(MethodImplOptions.NoInlining)]
    static void PrepareGame()
    {
        Terraria.Program.SavePath = Path.GetTempPath();
        typeof(Terraria.Program).GetProperty(nameof(Terraria.Program.MainThread)).SetValue(null, Thread.CurrentThread);
    }

    static void Run(string name, Action test)
    {
        try
        {
            test();
            Console.WriteLine("ok    " + name);
        }
        catch (NotInstalledException e)
        {
            _skipped++;
            Console.WriteLine($"SKIP  {name}: {e.Message} is not installed");
        }
        catch (Exception e)
        {
            _failed++;
            Console.WriteLine($"FAIL  {name}: {e}");
            Console.WriteLine(new StackTrace(e, false));
        }
    }
}

sealed class NotInstalledException(string mod) : Exception(mod);

static class Check
{
    public static void Equal<T>(T expected, T actual, string what)
    {
        if (!EqualityComparer<T>.Default.Equals(expected, actual))
            throw new Exception($"{what}: expected {expected}, got {actual}");
    }

    public static void True(bool condition, string what)
    {
        if (!condition)
            throw new Exception(what);
    }

    public static void Throws(Action action, string what)
    {
        try
        {
            action();
        }
        catch
        {
            return;
        }
        throw new Exception($"{what}: nothing was thrown");
    }
}
