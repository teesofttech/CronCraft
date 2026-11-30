# CronCraft .NET tool

Explain or validate cron expressions from the terminal with .NET 8.

When the tool is published to NuGet, install it with:

```bash
dotnet tool install --global CronCraft.Tool
```

To build and install from a checkout:

```bash
dotnet pack CronCraft.Tool -c Release -o ./artifacts
dotnet tool install --global CronCraft.Tool --add-source ./artifacts --version 0.1.0
```

```bash
croncraft explain "0 9 * * MON-FRI"
croncraft explain "0 9 * * 1" --language fr --day-format full
croncraft explain "0 4 * * *" --timezone Europe/London --time-format HH:mm
croncraft validate "*/15 * * * *"
croncraft explain "0 9 * * 1" --json
croncraft --help
```

Use the same language codes and timezone behavior as the .NET library.
Day formats are `full`, `short`, and `single`.

Both commands print a result to standard output and exit with code `0` on
success. Errors go to standard error, with code `1` for invalid expressions
or conversion settings and code `2` for command-line usage errors.
Place options after the expression.

With `--json`, the result is one JSON object with `schemaVersion: 1` and
either `description` (explain) or `valid: true` (validate). An error
produces a JSON object on standard error with `schemaVersion: 1` and an
`error` object containing `code`, `message`, `field`, and `value`.
