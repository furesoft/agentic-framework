using System;
using System.Globalization;

namespace Example.Calculator.Services;

/// <summary>
/// Evaluates the arithmetic expressions the plugin accepts.
/// </summary>
/// <remarks>
/// A hand-written recursive descent parser keeps the plugin free of extra packages and stops
/// arbitrary code from being evaluated: only numbers, the four operators, unary signs and
/// parentheses are understood.
/// </remarks>
public sealed class ExpressionEvaluator
{
    private readonly string _input;
    private int _position;

    private ExpressionEvaluator(string input)
    {
        _input = input;
    }

    /// <summary>Evaluates <paramref name="expression"/>.</summary>
    /// <param name="expression">Expression such as <c>2 + 3 * (4 - 1)</c>.</param>
    /// <param name="value">Numeric result.</param>
    /// <param name="error">Reason why the expression could not be evaluated.</param>
    /// <returns><see langword="true"/> when the expression was evaluated.</returns>
    public static bool TryEvaluate(string? expression, out double value, out string? error)
    {
        value = 0;
        error = null;

        if (string.IsNullOrWhiteSpace(expression))
        {
            error = "The expression is empty.";
            return false;
        }

        // Accept the decimal comma of the current UI language.
        var normalized = expression.Replace(',', '.');
        var evaluator = new ExpressionEvaluator(normalized);

        try
        {
            value = evaluator.ParseExpression();

            evaluator.SkipWhitespace();
            if (!evaluator.IsAtEnd)
            {
                error = $"Unexpected character '{evaluator.Current}' at position {evaluator._position + 1}.";
                return false;
            }

            if (double.IsNaN(value) || double.IsInfinity(value))
            {
                error = "The result is not a finite number.";
                return false;
            }

            return true;
        }
        catch (FormatException exception)
        {
            error = exception.Message;
            return false;
        }
    }

    /// <summary>Formats a result without trailing zeros.</summary>
    /// <param name="value">Value to format.</param>
    /// <returns>The formatted value.</returns>
    public static string Format(double value)
        => value.ToString("0.############", CultureInfo.InvariantCulture);

    private bool IsAtEnd => _position >= _input.Length;

    private char Current => _input[_position];

    private double ParseExpression()
    {
        var value = ParseTerm();

        while (true)
        {
            SkipWhitespace();
            if (IsAtEnd || (Current != '+' && Current != '-'))
            {
                return value;
            }

            var op = Current;
            _position++;
            var right = ParseTerm();
            value = op == '+' ? value + right : value - right;
        }
    }

    private double ParseTerm()
    {
        var value = ParseUnary();

        while (true)
        {
            SkipWhitespace();
            if (IsAtEnd || (Current != '*' && Current != '/' && Current != 'x' && Current != 'X' && Current != ':'))
            {
                return value;
            }

            var op = Current;
            _position++;
            var right = ParseUnary();

            if ((op == '/' || op == ':') && right == 0)
            {
                throw new FormatException("Division by zero.");
            }

            value = op switch
            {
                '*' or 'x' or 'X' => value * right,
                _ => value / right,
            };
        }
    }

    private double ParseUnary()
    {
        SkipWhitespace();

        if (IsAtEnd)
        {
            throw new FormatException("The expression ends unexpectedly.");
        }

        if (Current == '+')
        {
            _position++;
            return ParseUnary();
        }

        if (Current == '-')
        {
            _position++;
            return -ParseUnary();
        }

        return ParsePrimary();
    }

    private double ParsePrimary()
    {
        SkipWhitespace();

        if (IsAtEnd)
        {
            throw new FormatException("The expression ends unexpectedly.");
        }

        if (Current == '(')
        {
            _position++;
            var inner = ParseExpression();
            SkipWhitespace();

            if (IsAtEnd || Current != ')')
            {
                throw new FormatException("A closing bracket is missing.");
            }

            _position++;
            return inner;
        }

        var start = _position;

        while (!IsAtEnd && (char.IsDigit(Current) || Current == '.'))
        {
            _position++;
        }

        if (start == _position)
        {
            throw new FormatException($"Expected a number at position {start + 1}.");
        }

        var literal = _input[start.._position];

        if (!double.TryParse(literal, NumberStyles.Float, CultureInfo.InvariantCulture, out var number))
        {
            throw new FormatException($"'{literal}' is not a number.");
        }

        return number;
    }

    private void SkipWhitespace()
    {
        while (!IsAtEnd && char.IsWhiteSpace(Current))
        {
            _position++;
        }
    }
}
