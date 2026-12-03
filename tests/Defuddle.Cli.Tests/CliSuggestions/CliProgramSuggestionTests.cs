// Copyright (c) 2025 Steph Ango (@kepano)
// Copyright (c) 2026 Darío Kondratiuk
// SPDX-License-Identifier: MIT

namespace Defuddle.Cli.Tests.CliSuggestions;

// No upstream `it`: commander gives upstream these messages, and CliProgram does the same here.
public sealed class CliProgramSuggestionTests
{
    [Theory]
    [InlineData("--vers", "error: unknown option '--vers'\n(Did you mean --version?)\n")]
    [InlineData("--hlep", "error: unknown option '--hlep'\n(Did you mean --help?)\n")]
    [InlineData("pars", "error: unknown command 'pars'\n(Did you mean parse?)\n")]
    [InlineData("--foo", "error: unknown option '--foo'\n")]
    public async Task SuggestsLikeCommander(string arg, string expected)
    {
        using var output = new StringWriter();
        using var error = new StringWriter();
        using var stdin = new StringReader(string.Empty);

        var code = await Defuddle.Cli.CliProgram.RunAsync(
            [arg],
            new CliInput(stdin, false),
            new CliConsole(output, error, false)
        );

        Assert.Equal(1, code);
        Assert.Equal(expected, error.ToString());
    }

    [Fact]
    public async Task OffersTheOptionsOfTheProgramInTheParseCommand()
    {
        using var output = new StringWriter();
        using var error = new StringWriter();
        using var stdin = new StringReader(string.Empty);

        var code = await Defuddle.Cli.CliProgram.RunAsync(
            ["parse", "--versio"],
            new CliInput(stdin, false),
            new CliConsole(output, error, false)
        );

        Assert.Equal(1, code);
        Assert.Equal(
            "error: unknown option '--versio'\n(Did you mean --version?)\n",
            error.ToString()
        );
    }
}
