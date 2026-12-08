//++ **CLI Program**
// Created by Andres Borges on 2026-12-08
//
// The entry point of the CLI application.

namespace Cca.Cli;

/// <summary>
/// The entry point of the CLI application.
/// </summary>
/// <remarks>
/// It is a requirement for the application to run. All work happens in the <see cref="ConsoleApp"/> class.
/// </remarks>
public static class Program
{
    public static int Main(string[] args)
    {
        var app = new ConsoleApp(Console.In, Console.Out);
        return app.Run(args);
    }
}