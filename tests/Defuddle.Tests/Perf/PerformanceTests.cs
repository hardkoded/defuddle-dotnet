// Copyright (c) 2025 Steph Ango (@kepano)
// Copyright (c) 2026 Darío Kondratiuk
// SPDX-License-Identifier: MIT

using System.Diagnostics;
using System.Globalization;
using Xunit.Abstractions;

namespace Defuddle.Tests.Perf;

/// <summary>Maps to <c>describe('Performance')</c> in <c>tests/perf.test.ts</c>. A report, as upstream: it prints timings.</summary>
public sealed class PerformanceTests(ITestOutputHelper output)
{
    [Fact]
    public async Task ParseTimePerFixtureTotalIncludingDomParsing()
    {
        // Measure local parsing only, without live API requests from async extractors.
        using var client = TestHelpers.OfflineClient();
        var results = new List<(string Name, double Dom, double Parse, int Size)>();
        var steps = new Dictionary<string, double>();
        foreach (
            var path in Directory.GetFiles(
                Path.Combine(TestHelpers.TestsDirectory, "Fixtures"),
                "*.html"
            )
        )
        {
            var html = File.ReadAllText(path);
            var name = Path.GetFileNameWithoutExtension(path);
            var separator = name.IndexOf("--", StringComparison.Ordinal);
            var url =
                "https://" + name.Substring(separator < 0 ? 0 : separator + 2).Replace(':', '/');

            var watch = Stopwatch.StartNew();
            var document = TestHelpers.ParseDocument(html);
            var domTime = watch.Elapsed.TotalMilliseconds;

            watch.Restart();
            var result = await TestHelpers.DefuddleAsync(
                document,
                url,
                new DefuddleOptions { Profile = true, HttpClient = client }
            );
            results.Add((name, domTime, watch.Elapsed.TotalMilliseconds, html.Length));
            foreach (var step in result.Profile ?? new Dictionary<string, double>())
            {
                steps.TryGetValue(step.Key, out var total);
                steps[step.Key] = total + step.Value;
            }
        }

        Assert.NotEmpty(results);
        output.WriteLine("  Total    DOM  Parse  Size    Fixture");
        foreach (var r in results.OrderByDescending(r => r.Dom + r.Parse))
        {
            output.WriteLine(
                string.Format(
                    CultureInfo.InvariantCulture,
                    "  {0,5:F0}  {1,5:F0}  {2,5:F0}  {3,5}KB  {4}",
                    r.Dom + r.Parse,
                    r.Dom,
                    r.Parse,
                    r.Size / 1024,
                    r.Name
                )
            );
        }

        foreach (var step in steps.OrderByDescending(s => s.Value))
        {
            output.WriteLine(
                string.Format(CultureInfo.InvariantCulture, "  {0,6:F0}  {1}", step.Value, step.Key)
            );
        }
    }
}
