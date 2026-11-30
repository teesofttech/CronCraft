# CronCraft .NET tool

Explain, validate, or preview cron expressions from the terminal with .NET 8.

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

Commands print a result to standard output and exit with code `0` on
success. Errors go to standard error, with code `1` for invalid expressions,
invalid timezones or conversion settings, or schedules without future matches.
Code `2` indicates a command-line usage error.
Place options after the expression.

With `--json`, the result is one JSON object with `schemaVersion: 1` and
`description` for `explain`, `valid: true` for `validate`, or an
`occurrences` array for `next`. An error
produces a JSON object on standard error with `schemaVersion: 1` and an
`error` object containing `code`, `message`, `field`, and `value`.

## Preview scheduled runs

```bash
croncraft next "30 2 * * *" --timezone America/New_York --from 2026-03-07T00:00:00Z --count 2
# 2026-03-07T02:30:00-05:00
# 2026-03-09T02:30:00-04:00

croncraft next "0 9 * * MON-FRI" --from 2026-03-06T09:00:00+00:00 --count 3 --json
```

- `--timezone` sets the schedule timezone. It defaults to UTC.
- `--from` accepts an ISO 8601 timestamp with `Z` or a numeric offset. It
  defaults to the current UTC instant. The search starts strictly after that
  instant.
- `--count` accepts a limit from 1 to 100 and defaults to 5.

Text output shows one timestamp with its UTC offset per line. JSON output
contains the same ordered instants. A skipped local time produces no run.
A repeated local time produces both instants with their respective offsets.
A finite schedule may return fewer timestamps than requested. If there are
no future matches, the command reports `no_future_occurrence` and exits with
code `1`.
