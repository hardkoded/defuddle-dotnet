// Copyright (c) 2025 Steph Ango (@kepano)
// Copyright (c) 2026 Darío Kondratiuk
// SPDX-License-Identifier: MIT

using System.Globalization;

namespace Defuddle.MathMlToLatex;

/// <summary>
/// Thrown when an element does not have the number of children its tag requires. Maps to
/// <c>InvalidNumberOfChildrenError</c>.
/// </summary>
internal sealed class InvalidNumberOfChildrenException(
    string tagName,
    int expectedNumberOfChild,
    int currentNumberOfChild,
    string comparison = "exactly"
)
    : FormatException(
        tagName
            + " tag must have "
            + comparison
            + " "
            + expectedNumberOfChild.ToString(CultureInfo.InvariantCulture)
            + " children. It's actually "
            + currentNumberOfChild.ToString(CultureInfo.InvariantCulture)
    );
