// Copyright (c) 2025 Steph Ango (@kepano)
// Copyright (c) 2026 Darío Kondratiuk
// SPDX-License-Identifier: MIT

namespace Defuddle.Tests.MathMlStringsFixtures;

/// <summary>
/// Maps to <c>__fixtures__/mathmlStrings.ts</c> in <c>mathml-to-latex@1.8.0</c>. Only the fixtures a ported test uses are here.
/// </summary>
internal static class MathMlStrings
{
    public const string SingleMi = "<root><math><mi>a</mi></math></root>";

    public const string SingleMiNoRoot = "<math><mi>b</mi></math>";

    public const string Mrow = """

        <root>
          <math>
            <mrow>
              <mn>2</mn>
              <mo>+</mo>
              <mn>2</mn>
            </mrow>
          </math>
        </root>

        """;

    public const string MfencedWithSeparatorAttribute = """

        <root>
          <math>
          <mfenced separators=';;;'>
            <mn>3</mn>
            <mn>2</mn>
            <mn>1</mn>
          </mfenced>
          </math>
        </root>

        """;

    public const string MfencedWithBrokenAttributeCase1 = """

        <root>
          <math>
          <mfenced open='{' close  >
            <mn>3</mn>
          </mfenced>
          </math>
        </root>

        """;

    public const string MfencedWithBrokenAttributeCase2 = """

        <root>
          <math>
          <mfenced open='{' close= >
            <mn>3</mn>
          </mfenced>
          </math>
        </root>

        """;

    public const string MfencedWithBrokenAttributeCase3 = """

        <root>
        <math>
        <mfenced open='{' close >
          <mn>3</mn>
        </mfenced>
        <mfenced open='{' close >
          <mn>5</mn>
        </mfenced>
        </math>
        </root>

        """;

    public const string MfencedWithBrokenAttributeCase4 = """

        <root>
        <math>
        <mfenced open='{' close= >
          <mn>3</mn>
        </mfenced>
        <mfenced open='{' close= >
          <mn>5</mn>
        </mfenced>
        </math>
        </root>

        """;

    public const string MfencedWithBrokenAttributeCase5 = """

        <root>
        <math>
        <mfenced open='' close= >
          <mn>3</mn>
        </mfenced>
        </math>
        </root>

        """;
}
