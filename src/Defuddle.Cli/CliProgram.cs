// Copyright (c) 2025 Steph Ango (@kepano)
// Copyright (c) 2026 Darío Kondratiuk
// SPDX-License-Identifier: MIT

using System.Reflection;
using System.Text;

namespace Defuddle.Cli;

/// <summary>One option of the `parse` command.</summary>
internal sealed record CliOption(
    char? Short,
    string Long,
    string? ValueName,
    string Description,
    Action<ParseOptions, string> Apply
)
{
    public string Flags =>
        (Short == null ? string.Empty : "-" + Short + ", ")
        + Long
        + (ValueName == null ? string.Empty : " <" + ValueName + ">");
}

/// <summary>The arguments of the `parse` command: the options, or a request for help, or an error.</summary>
internal sealed record ParseArguments(
    string? Source,
    ParseOptions Options,
    string? Error = null,
    bool Help = false
);

/// <summary>
/// The command line of the program. Maps to `createProgram` in `cli.ts`, and does the argument parsing, help and error
/// messages that upstream gets from the `commander` package.
/// </summary>
internal static class CliProgram
{
    private const string Name = "defuddle";

    private const string Description = "Extract article content from web pages";

    private const string ParseDescription = "Parse HTML content from a file, URL, or stdin";

    private static readonly (string Term, string Description) s_helpOption = (
        "-h, --help",
        "display help for command"
    );

    public static IReadOnlyList<CliOption> ParseCommandOptions { get; } =
    [
        new('o', "--output", "file", "Output file path (default: stdout)", (o, v) => o.Output = v),
        new('m', "--markdown", null, "Convert content to markdown format", (o, _) =>
            o.Markdown = true
        ),
        new(null, "--md", null, "Alias for --markdown", (o, _) => o.Md = true),
        new('j', "--json", null, "Output as JSON with metadata and content", (o, _) =>
            o.Json = true
        ),
        new(
            'f',
            "--frontmatter",
            null,
            "Prepend YAML frontmatter (title, author, source, etc.) to the output",
            (o, _) => o.Frontmatter = true
        ),
        new(
            'p',
            "--property",
            "name",
            "Extract a specific property (e.g., title, description, domain)",
            (o, v) => o.Property = v
        ),
        new(null, "--debug", null, "Enable debug mode", (o, _) => o.Debug = true),
        new('l', "--lang", "code", "Preferred language (BCP 47, e.g. en, fr, ja)", (o, v) =>
            o.Lang = v
        ),
        new(
            'u',
            "--user-agent",
            "string",
            "Custom User-Agent header for HTTP requests (helps with 403/FORBIDDEN responses)",
            (o, v) => o.UserAgent = v
        ),
    ];

    public static string Version { get; } =
        typeof(CliProgram)
            .Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()
            ?.InformationalVersion.Split('+')[0]
        ?? "0.0.0";

    public static async Task<int> RunAsync(
        IReadOnlyList<string> args,
        CliInput input,
        CliConsole console,
        CancellationToken cancellationToken = default
    )
    {
        // Options of the program may come before the command, and --version also right after it.
        var index = 0;
        string? command = null;
        for (; index < args.Count; index++)
        {
            var arg = args[index];
            if (arg is "-V" or "--version")
            {
                WriteLine(console.Out, Version);
                return 0;
            }

            if (command != null)
            {
                break;
            }

            if (arg is "-h" or "--help")
            {
                console.Out.Write(ProgramHelp());
                return 0;
            }

            if (arg.Length > 1 && arg[0] == '-')
            {
                return Fail(console, UnknownOption(arg, ["--version", "--help"]));
            }

            command = arg;
        }

        var rest = args.Skip(index).ToList();
        switch (command)
        {
            case null:
                console.Error.Write(ProgramHelp());
                return 1;
            case "help" when rest.Count == 0:
                console.Out.Write(ProgramHelp());
                return 0;
            case "help" when rest[0] == "parse":
                console.Out.Write(ParseHelp());
                return 0;
            case "help":
                console.Error.Write(ProgramHelp());
                return 1;
            case "parse":
                return await RunParseAsync(rest, input, console, cancellationToken)
                    .ConfigureAwait(false);
            default:
                return Fail(
                    console,
                    "error: unknown command '" + command + "'" + Suggest(command, ["parse", "help"])
                );
        }
    }

    public static ParseArguments ReadParseArguments(IReadOnlyList<string> args)
    {
        var options = new ParseOptions();
        var operands = new List<string>();
        var queue = new LinkedList<string>(args);
        while (queue.First is { } node)
        {
            var arg = node.Value;
            queue.RemoveFirst();

            if (arg == "--")
            {
                operands.AddRange(queue);
                break;
            }

            if (arg.Length < 2 || arg[0] != '-')
            {
                operands.Add(arg);
                continue;
            }

            if (arg is "-h" or "--help")
            {
                return new ParseArguments(null, options, Help: true);
            }

            string? attached = null;
            CliOption? option;
            if (arg[1] == '-')
            {
                var equals = arg.IndexOf('=');
                var flag = equals < 0 ? arg : arg[..equals];
                option = ParseCommandOptions.FirstOrDefault(o => o.Long == flag);
                if (equals >= 0)
                {
                    attached = arg[(equals + 1)..];
                    if (option is { ValueName: null })
                    {
                        option = null;
                    }
                }
            }
            else
            {
                option = ParseCommandOptions.FirstOrDefault(o => o.Short == arg[1]);
                if (option != null && arg.Length > 2)
                {
                    if (option.ValueName != null)
                    {
                        attached = arg[2..];
                    }
                    else
                    {
                        // Combined flags, such as -mj.
                        queue.AddFirst("-" + arg[2..]);
                    }
                }
            }

            if (option == null)
            {
                // Commander also offers the options of the program, which come last.
                var known = ParseCommandOptions
                    .Select(o => o.Long)
                    .Append("--help")
                    .Append("--version");
                return new ParseArguments(null, options, UnknownOption(arg, known));
            }

            var value = attached ?? string.Empty;
            if (option.ValueName != null && attached == null)
            {
                if (queue.First is not { } next)
                {
                    return new ParseArguments(
                        null,
                        options,
                        "error: option '" + option.Flags + "' argument missing"
                    );
                }

                value = next.Value;
                queue.RemoveFirst();
            }

            option.Apply(options, value);
        }

        // As upstream, arguments after the source are ignored.
        return new ParseArguments(operands.FirstOrDefault(), options);
    }

    private static async Task<int> RunParseAsync(
        IReadOnlyList<string> args,
        CliInput input,
        CliConsole console,
        CancellationToken cancellationToken
    )
    {
        var arguments = ReadParseArguments(args);
        if (arguments.Help)
        {
            console.Out.Write(ParseHelp());
            return 0;
        }

        if (arguments.Error != null)
        {
            return Fail(console, arguments.Error);
        }

        var options = arguments.Options;
        try
        {
            var result = await DefuddleCli
                .ParseSourceAsync(
                    arguments.Source,
                    options,
                    input,
                    cancellationToken: cancellationToken
                )
                .ConfigureAwait(false);

            // Handle output
            if (!string.IsNullOrEmpty(options.Output))
            {
                await WriteFileAsync(options.Output!, result.Output, cancellationToken)
                    .ConfigureAwait(false);
                WriteLine(console.Out, Green(console, "Output written to " + options.Output));
            }
            else
            {
                WriteLine(console.Out, result.Output);
            }

            return 0;
        }
        catch (Exception exception)
            when (exception is not OutOfMemoryException
                && !cancellationToken.IsCancellationRequested
            )
        {
            return Fail(console, Red(console, "Error:") + " " + exception.Message);
        }
    }

    private static async Task WriteFileAsync(
        string output,
        string content,
        CancellationToken cancellationToken
    )
    {
        var outputPath = Path.GetFullPath(output);
        try
        {
            await File.WriteAllTextAsync(
                    outputPath,
                    content,
                    new UTF8Encoding(false),
                    cancellationToken
                )
                .ConfigureAwait(false);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            throw DefuddleCli.FileError(exception, outputPath);
        }
    }

    // As console.log, which ends lines with a line feed on every system.
    private static void WriteLine(TextWriter writer, string text)
    {
        writer.Write(text);
        writer.Write('\n');
    }

    private static int Fail(CliConsole console, string message)
    {
        WriteLine(console.Error, message);
        return 1;
    }

    private static string Red(CliConsole console, string text) =>
        console.UseColor ? "\e[31m" + text + "\e[39m" : text;

    private static string Green(CliConsole console, string text) =>
        console.UseColor ? "\e[32m" + text + "\e[39m" : text;

    private static string UnknownOption(string arg, IEnumerable<string> known)
    {
        var suggestion = arg.StartsWith("--", StringComparison.Ordinal)
            ? Suggest(arg[2..], known.Select(flag => flag[2..]), "--")
            : string.Empty;
        return "error: unknown option '" + arg + "'" + suggestion;
    }

    // Maps to suggestSimilar of commander.
    private static string Suggest(string word, IEnumerable<string> candidates, string prefix = "")
    {
        var best = new List<string>();
        var bestDistance = 3;
        foreach (var candidate in candidates.Distinct(StringComparer.Ordinal))
        {
            if (candidate.Length <= 1)
            {
                continue;
            }

            var distance = EditDistance(word, candidate);
            var length = Math.Max(word.Length, candidate.Length);
            if ((length - distance) / (double)length <= 0.4)
            {
                continue;
            }

            if (distance < bestDistance)
            {
                bestDistance = distance;
                best = [candidate];
            }
            else if (distance == bestDistance)
            {
                best.Add(candidate);
            }
        }

        best.Sort(StringComparer.InvariantCulture); // As localeCompare.
        var names = string.Join(", ", best.Select(name => prefix + name));
        return best.Count switch
        {
            0 => string.Empty,
            1 => "\n(Did you mean " + names + "?)",
            _ => "\n(Did you mean one of " + names + "?)",
        };
    }

    // The Damerau-Levenshtein distance (optimal string alignment).
    private static int EditDistance(string a, string b)
    {
        // Quick early exit, return the worst case, as commander does.
        if (Math.Abs(a.Length - b.Length) > 3)
        {
            return Math.Max(a.Length, b.Length);
        }

        var d = new int[a.Length + 1, b.Length + 1];
        for (var i = 0; i <= a.Length; i++)
        {
            d[i, 0] = i;
        }

        for (var j = 0; j <= b.Length; j++)
        {
            d[0, j] = j;
        }

        for (var j = 1; j <= b.Length; j++)
        {
            for (var i = 1; i <= a.Length; i++)
            {
                var cost = a[i - 1] == b[j - 1] ? 0 : 1;
                d[i, j] = Math.Min(
                    Math.Min(d[i - 1, j] + 1, d[i, j - 1] + 1),
                    d[i - 1, j - 1] + cost
                );
                if (i > 1 && j > 1 && a[i - 1] == b[j - 2] && a[i - 2] == b[j - 1])
                {
                    d[i, j] = Math.Min(d[i, j], d[i - 2, j - 2] + 1);
                }
            }
        }

        return d[a.Length, b.Length];
    }

    private static string ProgramHelp() =>
        Help(
            Name + " [options] [command]",
            Description,
            [
                ("Options:", [("-V, --version", "output the version number"), s_helpOption]),
                (
                    "Commands:",
                    [
                        ("parse [options] [source]", ParseDescription),
                        ("help [command]", "display help for command"),
                    ]
                ),
            ]
        );

    private static string ParseHelp() =>
        Help(
            Name + " parse [options] [source]",
            ParseDescription,
            [
                ("Arguments:", [("source", "HTML file path, URL, or \"-\" to read from stdin")]),
                (
                    "Options:",
                    [.. ParseCommandOptions.Select(o => (o.Flags, o.Description)), s_helpOption]
                ),
            ]
        );

    // The layout of the help of commander, with its default width of 80 columns.
    private static string Help(
        string usage,
        string description,
        (string Title, (string Term, string Description)[] Items)[] sections
    )
    {
        const int width = 80;
        var termWidth = sections.SelectMany(s => s.Items).Max(i => i.Term.Length);
        var indent = termWidth + 4;
        var help = new StringBuilder("Usage: " + usage + "\n\n" + description + "\n");
        foreach (var (title, items) in sections)
        {
            help.Append('\n').Append(title).Append('\n');
            foreach (var (term, text) in items)
            {
                help.Append("  ").Append(term.PadRight(termWidth + 2));
                var column = indent;
                foreach (var word in text.Split(' '))
                {
                    if (column > indent)
                    {
                        if (column + 1 + word.Length >= width)
                        {
                            help.Append('\n').Append(' ', indent);
                            column = indent;
                        }
                        else
                        {
                            help.Append(' ');
                            column++;
                        }
                    }

                    help.Append(word);
                    column += word.Length;
                }

                help.Append('\n');
            }
        }

        return help.ToString();
    }
}
