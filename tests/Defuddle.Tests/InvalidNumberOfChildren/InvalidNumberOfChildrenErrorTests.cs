// Copyright (c) 2025 Steph Ango (@kepano)
// Copyright (c) 2026 Darío Kondratiuk
// SPDX-License-Identifier: MIT

using Defuddle.MathMlToLatex;

namespace Defuddle.Tests.InvalidNumberOfChildren;

/// <summary>
/// Maps to <c>data/errors/invalid-number-of-children.test.ts</c>, <c>describe('InvalidNumberOfChildrenError')</c> in <c>mathml-to-latex@1.8.0</c>.
/// </summary>
public sealed class InvalidNumberOfChildrenErrorTests
{
    [Fact]
    public void WhenErrorIsCreatedWithoutComparisonReturnsErrorMessageTellingThatNeedExactlyGivenNumberOfChildren()
    {
        var invalidNumberOfChildrenError = new InvalidNumberOfChildrenException("tag", 2, 1);

        var result = invalidNumberOfChildrenError.Message;

        Assert.Equal("tag tag must have exactly 2 children. It's actually 1", result);
    }

    // Upstream asserts the error name 'InvalidNumberOfChildrenError'. In .NET the name of an error is its type name.
    [Fact]
    public void WhenErrorIsCreatedWithoutComparisonReturnsNameAsInvalidNumberOfChildrenError()
    {
        var invalidNumberOfChildrenError = new InvalidNumberOfChildrenException("tag", 2, 1);

        var result = invalidNumberOfChildrenError.GetType().Name;

        Assert.Equal("InvalidNumberOfChildrenException", result);
    }

    [Fact]
    public void WhenErrorIsCreatedWithoutComparisonExtendsError()
    {
        var result = new InvalidNumberOfChildrenException("tag", 2, 1);

        Assert.IsAssignableFrom<Exception>(result);
    }

    [Fact]
    public void WhenErrorIsCreatedWithComparisonSettedAsAtLeastReturnsErrorMessageTellingThatNeedExactlyGivenNumberOfChildren()
    {
        var invalidNumberOfChildrenError = new InvalidNumberOfChildrenException(
            "tag",
            4,
            2,
            "at least"
        );

        var result = invalidNumberOfChildrenError.Message;

        Assert.Equal("tag tag must have at least 4 children. It's actually 2", result);
    }
}
