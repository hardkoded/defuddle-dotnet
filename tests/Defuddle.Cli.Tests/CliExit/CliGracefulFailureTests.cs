// Copyright (c) 2025 Steph Ango (@kepano)
// Copyright (c) 2026 Darío Kondratiuk
// SPDX-License-Identifier: MIT

using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using System.Text;

namespace Defuddle.Cli.Tests.CliExit;

public sealed class CliGracefulFailureTests
{
    [Theory]
    [InlineData(503, "Content-Type: text/html", "Failed to fetch: 503")]
    [InlineData(200, "Content-Type: text/event-stream", "Not an HTML page")]
    [InlineData(200, "Content-Type: text/html\r\nContent-Length: 6291456", "Page too large")]
    public async Task ExitsAfterRejectingAStreamingResponse(
        int status,
        string headers,
        string error
    )
    {
        using var server = new TcpListener(IPAddress.Loopback, 0);
        server.Start();
        using var serverStop = new CancellationTokenSource();
        var serving = ServeAsync(server, status, headers, serverStop.Token);

        var port = ((IPEndPoint)server.LocalEndpoint).Port;
        var startInfo = new ProcessStartInfo(
            Environment.GetEnvironmentVariable("DOTNET_HOST_PATH") ?? "dotnet"
        )
        {
            RedirectStandardInput = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
        };
        startInfo.ArgumentList.Add(Path.Combine(AppContext.BaseDirectory, "Defuddle.Cli.dll"));
        startInfo.ArgumentList.Add("parse");
        startInfo.ArgumentList.Add("http://127.0.0.1:" + port + "/");
        startInfo.Environment["NO_PROXY"] = "*";
        startInfo.Environment["no_proxy"] = "*";

        using var child = Process.Start(startInfo)!;
        try
        {
            var stderr = child.StandardError.ReadToEndAsync();
            var stdout = child.StandardOutput.ReadToEndAsync();
            using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(5));
            await child.WaitForExitAsync(timeout.Token);

            Assert.Contains(error, await stderr);
            Assert.Equal(1, child.ExitCode);
            Assert.Empty(await stdout);
        }
        finally
        {
            if (!child.HasExited)
            {
                child.Kill(true);
            }

            await serverStop.CancelAsync();
            await serving;
        }
    }

    // Answers one request and keeps streaming the body until the client closes the connection.
    private static async Task ServeAsync(
        TcpListener server,
        int status,
        string headers,
        CancellationToken cancellationToken
    )
    {
        try
        {
            using var client = await server.AcceptTcpClientAsync(cancellationToken);
            var stream = client.GetStream();
            _ = await stream.ReadAsync(new byte[4096], cancellationToken);
            var head = "HTTP/1.1 " + status + " Test\r\n" + headers + "\r\n\r\nstreaming body\n";
            await stream.WriteAsync(Encoding.ASCII.GetBytes(head), cancellationToken);
            while (true)
            {
                await Task.Delay(100, cancellationToken);
                await stream.WriteAsync("still streaming\n"u8.ToArray(), cancellationToken);
            }
        }
        catch (Exception exception)
            when (exception is IOException or SocketException or OperationCanceledException)
        {
            // The client closed the connection, or the test ended.
        }
    }
}
