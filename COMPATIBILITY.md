# Compatibility

This port tracks [kepano/defuddle](https://github.com/kepano/defuddle).

| | |
| --- | --- |
| Upstream version | 0.19.13 |
| Upstream commit | `aabdc31` |

Upstream tests that have no .NET equivalent are listed in `tests/parity/not-ported.md`. Fixtures that are expected to fail are
listed in `tests/parity/known-failures.txt`.

## Performance on flat pages

A page with tens of thousands of sibling elements under one parent takes seconds to parse. A Release build took about 3.5 s at
10,000 `<div>` siblings, 5.5 s at 20,000 and 20 s at 40,000, so the cost is quadratic.

Upstream has the same shape of algorithm: `flattenWrapperElements` replaces each sibling, `removeEmptyLines` inserts a space between
siblings, and `removeByContentPattern` calls `indexOf` over the whole text per element. It runs on linkedom, whose child nodes form
a linked list, so insert, replace and remove cost O(1). AngleSharp keeps children in a `List<Node>`, so each of those operations
costs O(n) on a flat parent (about 20 to 170 µs at 40,000 siblings, and about 0.4 ms for `Children.Length`).

The port keeps upstream's algorithm and does not work around this with chunked or batched DOM edits. Do not try to fix it by
swapping `Replace(nodes)` or fragments for single-node moves, or by changing sibling walks in `IsNodeBefore`: these measured as no
improvement. See issue #10.
