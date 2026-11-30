using System.Globalization;
using System.Text.Json;
using CronCraft.Extensions;
using CronCraft.Models;

namespace CronCraft.Tool;

internal static class CronCommand
{
    private const string Help = """
        Usage:
          croncraft explain "<expression>" [--language <code>] [--day-format <full|short|single>]
                            [--timezone <id>] [--time-format <format>] [--json]
          croncraft validate "<expression>" [--json]

        Examples:
          croncraft explain "0 9 * * MON-FRI" --language fr --day-format full
          croncraft explain "0 4 * * *" --timezone Europe/London --time-format HH:mm
          croncraft validate "*/15 * * * *" --json
        """;

    internal static int Run(string[] args, TextWriter output, TextWriter diagnostics)
    {
        if (args.Length == 0 || (args.Length == 1 && IsHelp(args[0]))
            || (args.Length == 2 && (args[0] is "explain" or "validate") && IsHelp(args[1])))
        {
            output.WriteLine(Help);
            return 0;
        }

        bool json = args.Skip(1).Contains("--json", StringComparer.Ordinal);
        string command = args[0];
        if (command is not ("explain" or "validate"))
            return UsageError($"Unknown command '{command}'.", diagnostics, json);

        if (args.Length < 2 || args[1].StartsWith("--", StringComparison.Ordinal))
            return UsageError("Provide a quoted cron expression after the command.", diagnostics, json);

        string expression = args[1];
        var settings = new CronSettings();
        var options = new HashSet<string>(StringComparer.Ordinal);

        for (int i = 2; i < args.Length; i++)
        {
            string option = args[i];
            if (!options.Add(option))
                return UsageError($"Option '{option}' was supplied more than once.", diagnostics, json);

            if (option == "--json")
                continue;

            if (command != "explain" || option is not ("--language" or "--day-format" or "--timezone" or "--time-format"))
                return UsageError($"Unknown option '{option}' for {command}.", diagnostics, json);

            if (++i >= args.Length || string.IsNullOrWhiteSpace(args[i])
                || args[i].StartsWith("--", StringComparison.Ordinal))
                return UsageError($"Option '{option}' requires a value.", diagnostics, json);

            string? optionError = ApplyOption(settings, option, args[i]);
            if (optionError is not null)
                return UsageError(optionError, diagnostics, json);
        }

        if (!expression.TryToHumanReadable(settings, out var description, out var error))
        {
            WriteError(diagnostics, json, error!.Code, error.Message, error.Field, error.Value);
            return 1;
        }

        if (command == "explain")
            output.WriteLine(json ? JsonSerializer.Serialize(new { schemaVersion = 1, description }) : description);
        else
            output.WriteLine(json ? JsonSerializer.Serialize(new { schemaVersion = 1, valid = true }) : "Valid cron expression.");

        return 0;
    }

    private static string? ApplyOption(CronSettings settings, string option, string value)
    {
        switch (option)
        {
            case "--language":
                settings.Language = value;
                break;
            case "--day-format":
                string format = value.ToLowerInvariant();
                if (format is not ("full" or "short" or "single"))
                    return "Day format must be full, short, or single.";
                settings.DayNameFormat = format;
                break;
            case "--timezone":
                settings.TimeZone = value;
                break;
            case "--time-format":
                try
                {
                    _ = DateTime.UnixEpoch.ToString(value, CultureInfo.InvariantCulture);
                    settings.TimeFormat = value;
                }
                catch (FormatException)
                {
                    return "Provide a valid .NET time format, such as HH:mm.";
                }
                break;
        }

        return null;
    }

    private static bool IsHelp(string arg) => arg is "--help" or "-h";

    private static int UsageError(string message, TextWriter diagnostics, bool json)
    {
        WriteError(diagnostics, json, "invalid_usage", message);
        if (!json)
            diagnostics.WriteLine("Run croncraft --help for examples.");
        return 2;
    }

    private static void WriteError(
        TextWriter diagnostics, bool json, string code, string message, string? field = null, string? value = null)
    {
        diagnostics.WriteLine(json
            ? JsonSerializer.Serialize(new { schemaVersion = 1, error = new { code, message, field, value } })
            : message);
    }
}
