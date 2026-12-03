// Copyright (c) 2025 Steph Ango (@kepano)
// Copyright (c) 2026 Darío Kondratiuk
// SPDX-License-Identifier: MIT

namespace Defuddle.Tests.TableAndSectionSelectors;

// Upstream runs these with linkedom and jsdom; the port has the one DOM.
public sealed class TableAndSectionSelectorPreservationTests
{
    [Fact]
    public void PreservesTableHeaderRowsAndCellsWithClutterLikeClassNames()
    {
        var content = Parse(
            """
            <!doctype html><html><head><title>Tables</title></head><body><article>
                <h1>Tables</h1>
                <p>This guide documents table output across Pandoc, Quarto, and technical documentation sites with enough prose for extraction.</p>
                <table>
                    <thead><tr class="header"><th>Default</th><th>Date</th><th>Timestamp</th></tr></thead>
                    <tbody>
                        <tr><td>Row 1</td><td class="date">2026-01-01</td><td class="timestamp">12:00</td></tr>
                        <tr><td>Row 2</td><td class="date">2026-01-02</td><td class="timestamp">13:00</td></tr>
                    </tbody>
                </table>
            </article></body></html>
            """
        );

        Assert.Contains("Default", content);
        Assert.Contains("Date", content);
        Assert.Contains("Timestamp", content);
        Assert.Contains("2026-01-01", content);
        Assert.Contains("12:00", content);
    }

    [Fact]
    public void StillRemovesClutterCellsInLayoutTables()
    {
        var content = Parse(
            """
            <!doctype html><html><head><title>Newsletter</title></head><body>
                <table>
                    <tr><td class="content"><h1>Notes from the garden</h1><p>This week the tomatoes finally ripened after a long cool summer, so I made a simple sauce with garlic and basil.</p></td></tr>
                    <tr><td class="content"><p>The beans are still producing more than we can eat, so I have started blanching and freezing them for winter soups.</p></td></tr>
                    <tr><td class="content"><p>Next week I will write about saving seeds, which is easier than most people think and saves a surprising amount of money each spring.</p></td></tr>
                    <tr><td class="social-share">Share on Facebook</td></tr>
                    <tr><td class="footer">Unsubscribe from this list</td></tr>
                </table>
            </body></html>
            """
        );

        Assert.Contains("blanching and freezing", content);
        Assert.DoesNotContain("Share on Facebook", content);
        Assert.DoesNotContain("Unsubscribe", content);
    }

    [Fact]
    public void StillRemovesTdGutterInsideCodeBlockTables()
    {
        var content = Parse(
            """
            <!doctype html><html><head><title>Code</title></head><body><article>
                <h1>Code example</h1>
                <p>This article contains a Hexo-style highlighted code block with a line-number table alongside regular prose. It explains the code in detail so content extraction keeps the main article body intact.</p>
                <figure class="highlight"><table><tbody><tr>
                    <td class="gutter"><pre><span>1</span><br><span>2</span></pre></td>
                    <td class="code"><pre><span>const a = 1;</span><br><span>const b = 2;</span></pre></td>
                </tr></tbody></table></figure>
            </article></body></html>
            """
        );

        Assert.Contains("const a = 1;", content);
        Assert.DoesNotContain("gutter", content);
    }

    [Fact]
    public void PreservesPandocQuartoLevelSectionsWhoseIdIsASecLabelOrHeadingSlugWhileStillRemovingClutterSections()
    {
        var prose = string.Concat(
            Enumerable.Repeat(
                "<p>This chapter introduces forecasting concepts with meaningful prose about practical experiments. It explains the methods used to collect observations and the reasoning behind the conclusions so readers understand how the results were obtained.</p>",
                3
            )
        );

        var content = Parse(
            $"""
            <!doctype html><html><head><title>Sections</title></head><body><article>
                <h1>Forecasting</h1>
                {prose}
                <section id="two-types-of-errors" class="level2">
                    <h2><span class="header-section-number">11.2</span> Two types of errors</h2>
                    <p>Training errors and test errors behave differently when evaluating forecasting accuracy across horizons.</p>
                </section>
                <section id="sec-taxonomy" class="level2">
                    <h2>Taxonomy</h2>
                    <p>Classification of forecasting models by structure and assumptions.</p>
                </section>
                <section id="related-posts">
                    <h2>Related Posts</h2>
                    <p>More articles you might like.</p>
                </section>
            </article></body></html>
            """
        );

        Assert.Contains("Two types of errors", content);
        Assert.Contains("Training errors and test errors", content);
        Assert.Contains("Taxonomy", content);
        Assert.Contains("Classification of forecasting models", content);
        Assert.DoesNotContain("More articles you might like", content);
    }

    private static string Parse(string html) =>
        DefuddleParser
            .ParseHtml(
                html,
                new DefuddleOptions { Url = "https://example.com/guide", Markdown = true }
            )
            .Content;
}
