// Copyright (c) 2025 Steph Ango (@kepano)
// Copyright (c) 2026 Darío Kondratiuk
// SPDX-License-Identifier: MIT

using Defuddle.MathMlToLatex;

namespace Defuddle.Tests.ErrorHandler;

/// <summary>
/// Ports <c>src/infra/usecases/xmldom-to-mathml-elements/error-handler.test.ts</c> of <c>mathml-to-latex@1.8.0</c>.
/// </summary>
public sealed class ErrorHandlerTests
{
    [Fact]
    public void LeavesTheXmlUntouchedAndRecordsNothingForAnUnrelatedError()
    {
        var handler = new Defuddle.MathMlToLatex.ErrorHandler();

        Assert.Equal(
            "<math></math>",
            handler.FixError("<math></math>", "some unrelated parse error")
        );
        Assert.False(handler.IsThereAnyErrors());
    }

    [Fact]
    public void StripsAValueLessAttributeReportedAsAMissedValueWarning()
    {
        var handler = new Defuddle.MathMlToLatex.ErrorHandler();

        var fixedXml = handler.FixError(
            "<mfenced open='{' close ></mfenced>",
            "attribute \"close\" missed value!! \"close\" instead!!"
        );

        Assert.True(handler.IsThereAnyErrors());
        Assert.DoesNotContain("close", fixedXml);
    }

    [Fact]
    public void RecoversFromTheAttValueFatalErrorOfAnAttrWithNoValue()
    {
        var handler = new Defuddle.MathMlToLatex.ErrorHandler();

        var fixedXml = handler.FixError(
            "<mfenced open='{' close= ></mfenced>",
            "AttValue: ' or \" expected"
        );

        Assert.True(handler.IsThereAnyErrors());
        Assert.DoesNotContain("close=", fixedXml);
    }

    [Fact]
    public void ClearsRecordedErrors()
    {
        var handler = new Defuddle.MathMlToLatex.ErrorHandler();

        handler.FixError("<x close ></x>", "attribute \"close\" missed value");
        handler.CleanErrors();

        Assert.False(handler.IsThereAnyErrors());
    }
}
