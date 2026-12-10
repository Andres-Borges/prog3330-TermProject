//++ **CLI Program**
// Created by Andres Borges on 2026-12-08
//
// The entry point of the CLI application.

using Cca.Application.Settings;
using Cca.Infrastructure.Settings;

namespace Cca.Cli;

/// <summary>
/// The entry point of the CLI application.
/// </summary>
/// <remarks>
/// It is a requirement for the application to run. All work happens in the <see cref="ConsoleApp"/> class.
/// </remarks>
public static class Program
{
    /// <summary>
    /// Loads the settings and runs the app.
    /// </summary>
    /// <param name="args">An optional command (<c>test</c>, <c>run-all</c> or <c>experiment</c>), and an optional <c>--settings &lt;path&gt;</c>.</param>
    /// <returns>The process exit code: 0 on success, 1 on a failure or a bad argument.</returns>
    public static int Main(string[] args)
    {
        // The settings load before the app exists, so we take out --settings <path> here
        string? settingsPath = null;
        List<string> rest = new();

        for (int i = 0; i < args.Length; i++)
        {
            if (string.Equals(args[i], "--settings", StringComparison.OrdinalIgnoreCase))
            {
                if (i + 1 >= args.Length)
                {
                    Console.WriteLine("--settings needs a path after it, e.g. --settings ..\\cca.settings.json");
                    return 1;
                }

                settingsPath = args[++i];
            }
            else
                rest.Add(args[i]);
        }

        AppSettings settings = SettingsLoader.Load(settingsPath);
        var app = new ConsoleApp(Console.In, Console.Out, settings);
        return app.Run(rest.ToArray());
    }
}