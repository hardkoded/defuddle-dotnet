// Copyright (c) 2025 Steph Ango (@kepano)
// Copyright (c) 2026 Darío Kondratiuk
// SPDX-License-Identifier: MIT

namespace Defuddle.MathMlToLatex;

/// <summary>
/// Renders the converted children as a LaTeX matrix environment chosen from the open/close fences. Maps to
/// <c>Matrix</c> in <c>mfenced/matrix.ts</c>.
/// </summary>
internal sealed class Matrix
{
    private const string GenericCommand = "matrix";

    private readonly Separators _separators;

    /// <summary>Creates a matrix renderer for the given fences.</summary>
    public Matrix(string open, string close) => _separators = new Separators(open, close);

    private string Command
    {
        get
        {
            if (_separators.AreParentheses())
            {
                return "pmatrix";
            }

            if (_separators.AreSquareBrackets())
            {
                return "bmatrix";
            }

            if (_separators.AreBrackets())
            {
                return "Bmatrix";
            }

            if (_separators.AreDivides())
            {
                return "vmatrix";
            }

            if (_separators.AreParallels())
            {
                return "Vmatrix";
            }

            if (_separators.AreNotEqual())
            {
                return GenericCommand;
            }

            return "bmatrix";
        }
    }

    /// <summary>Joins the converted children into the matrix environment.</summary>
    public string Apply(IReadOnlyList<string> latexContents)
    {
        var command = Command;
        var matrix =
            "\\begin{"
            + command
            + "}\n"
            + string.Concat(latexContents)
            + "\n\\end{"
            + command
            + "}";

        return command == GenericCommand ? _separators.Wrap(matrix) : matrix;
    }
}
