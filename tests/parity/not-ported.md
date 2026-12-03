# Upstream tests that are not ported

Upstream is [kepano/defuddle](https://github.com/kepano/defuddle) 0.19.13 (commit `aabdc31`). Every other test of
`tests/*.test.ts` has a counterpart in `tests/`.

## Whole files

| Upstream file | Reason |
| --- | --- |
| `website-docs.test.ts` | Tests the upstream documentation website, which is not part of the port. |
| `website-page-markdown.test.ts` | Tests the upstream documentation website. |
| `website-playground.test.ts` | Tests the upstream website playground. |
| `website-search.test.ts` | Tests the upstream website search. |

The tests of the command line tool (`cli.test.ts`, `cli-exit.test.ts`, `fetch.test.ts`, `proxy.test.ts`) belong to
`tests/Defuddle.Cli.Tests`, which records its own omissions.

## Single tests

| Upstream file and test | Reason |
| --- | --- |
| `gmail-published-date.test.ts`: reports the date Gmail rendered, whatever the reader timezone | The test changes the time zone of the running process. .NET cannot do that safely while other tests run. |
| `math-variants.test.ts`: full converts LaTeX-only math to MathML | The LaTeX-to-MathML converter (`temml`) is not ported yet. Tracked by #13, #14, #15 and #16. |
| `math-variants.test.ts`: full falls back to LaTeX text when LaTeX conversion throws | Mocks `temml`. |
| `math-variants.test.ts`: full falls back to LaTeX text when conversion yields no math element | Mocks `temml`. |
| `math-variants.test.ts`: math.core does not import full-build conversion libraries | Scans the imports of the TypeScript sources. The port is one assembly. |
| `math-variants.test.ts`: dependency scan detects full-build libraries in math.full | Same as above. |
| `youtube-transcript.test.ts`: falls back to transcript panel DOM and preserves language code | The test clicks a button and reads the panel that the page script adds. A parsed document runs no script, so the port never opens the panel. |

## Assertions that are checked differently

| Upstream file | Difference |
| --- | --- |
| `code-blocks.test.ts` | Upstream spies on `querySelector` and counts the line searches. AngleSharp nodes cannot be spied on, so only the output is checked. |
| `conversation-linkedom.test.ts` | Upstream spies on `console`. The port checks that the response carries no debug errors. |
| `extractor-timeouts.test.ts` | Upstream mocks `AbortSignal.timeout`. The port answers with a stalled handler and waits for the real time limits. |
| `youtube-transcript.test.ts`, `bilibili-transcript.test.ts` | Upstream replaces private methods such as `fetchTranscript`. The port answers the requests those methods send. Tests of the transcript panel button check that nothing clicks it. |
| `math-variants.test.ts` | Where upstream makes the MathML converter throw with a mock, the port gives it a fraction with one child. |
| `reddit-feed.test.ts` | A response of the test fetch carries no final URL, so the login wall is told apart by its missing post. |
