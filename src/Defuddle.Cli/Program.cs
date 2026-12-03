// Copyright (c) 2025 Steph Ango (@kepano)
// Copyright (c) 2026 Darío Kondratiuk
// SPDX-License-Identifier: MIT

using System.Text;
using Defuddle.Cli;

var utf8 = new UTF8Encoding(false);
var redirectedOutput = Console.IsOutputRedirected;
var previousEncoding = Console.OutputEncoding;

// A redirected stream gets UTF-8 bytes without touching the code page of the console.
using var standardOutput = new StreamWriter(Console.OpenStandardOutput(), utf8);
using var standardError = new StreamWriter(Console.OpenStandardError(), utf8);
using var standardInput = new StreamReader(Console.OpenStandardInput(), utf8);
try
{
    if (!redirectedOutput)
    {
        Console.OutputEncoding = utf8;
    }

    var console = new CliConsole(
        redirectedOutput ? standardOutput : Console.Out,
        Console.IsErrorRedirected ? standardError : Console.Error,
        !redirectedOutput
    );
    var input = new CliInput(standardInput, !Console.IsInputRedirected);

    // The exit code is returned instead of calling Environment.Exit, so that pending cleanup runs.
    return await CliProgram.RunAsync(args, input, console);
}
finally
{
    if (!redirectedOutput)
    {
        Console.OutputEncoding = previousEncoding;
    }
}
