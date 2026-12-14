using System.Text.RegularExpressions;
using Avalonia.Controls.Documents;
using Avalonia.Media;
using Avalonia.Media.Immutable;

namespace Dialarium.Gallery.Views;

/// <summary>
/// Colours XAML for the gallery's code dock and marks the lines that changed since the previous version, so an edit in
/// the inspector visibly lands in the snippet. The dock is always dark, so the colours are fixed.
/// </summary>
internal static partial class XamlHighlighter
{
    internal static readonly IImmutableSolidColorBrush Punctuation = new ImmutableSolidColorBrush(Color.Parse("#7D8497"));
    internal static readonly IImmutableSolidColorBrush Element = new ImmutableSolidColorBrush(Color.Parse("#C3B2FF"));
    internal static readonly IImmutableSolidColorBrush Attribute = new ImmutableSolidColorBrush(Color.Parse("#7FDCEB"));
    internal static readonly IImmutableSolidColorBrush Text = new ImmutableSolidColorBrush(Color.Parse("#F2D49B"));
    internal static readonly IImmutableSolidColorBrush Comment = new ImmutableSolidColorBrush(Color.Parse("#6F7689"));
    internal static readonly IImmutableSolidColorBrush Plain = new ImmutableSolidColorBrush(Color.Parse("#E6E8EF"));
    internal static readonly IImmutableSolidColorBrush Changed = new ImmutableSolidColorBrush(Color.Parse("#3A2F6B"));

    [GeneratedRegex("""(?<comment><!--.*?-->)|(?<string>"[^"]*")|(?<element>(?<=</?)[\w:.]+)|(?<attribute>[\w:.]+(?==))|(?<punct></?|/?>|=)""")]
    private static partial Regex Tokens();

    /// <summary>Gets the indexes of lines in <paramref name="current"/> that were not in <paramref name="previous"/>.</summary>
    internal static HashSet<int> ChangedLines(string previous, string current)
    {
        var changed = new HashSet<int>();
        if (previous.Length == 0 || previous == current)
        {
            return changed;
        }

        var remaining = previous.Split('\n').GroupBy(line => line).ToDictionary(group => group.Key, group => group.Count());
        var lines = current.Split('\n');
        for (var index = 0; index < lines.Length; index++)
        {
            if (remaining.TryGetValue(lines[index], out var count) && count > 0)
            {
                remaining[lines[index]] = count - 1;
            }
            else if (lines[index].Trim().Length > 0)
            {
                changed.Add(index);
            }
        }

        // A new look rewrites most of the snippet; highlighting everything would say nothing.
        return changed.Count > lines.Length / 2 ? [] : changed;
    }

    internal static InlineCollection Render(string previous, string current)
    {
        var inlines = new InlineCollection();
        var changed = ChangedLines(previous, current);
        var lines = current.Split('\n');
        var inComment = false;
        for (var index = 0; index < lines.Length; index++)
        {
            var background = changed.Contains(index) ? Changed : null;
            var line = lines[index];
            var position = 0;
            if (inComment || (line.Contains("<!--", StringComparison.Ordinal) && !line.Contains("-->", StringComparison.Ordinal)))
            {
                // A comment that spans lines (the namespace note) is coloured as a comment throughout.
                inComment = !line.Contains("-->", StringComparison.Ordinal);
                inlines.Add(Run(line, Comment, background));
                if (index < lines.Length - 1)
                {
                    inlines.Add(new LineBreak());
                }

                continue;
            }

            foreach (Match match in Tokens().Matches(line))
            {
                if (match.Index > position)
                {
                    inlines.Add(Run(line[position..match.Index], Plain, background));
                }

                var brush = match.Groups["comment"].Success ? Comment
                    : match.Groups["string"].Success ? Text
                    : match.Groups["element"].Success ? Element
                    : match.Groups["attribute"].Success ? Attribute
                    : Punctuation;
                inlines.Add(Run(match.Value, brush, background));
                position = match.Index + match.Length;
            }

            if (position < line.Length)
            {
                inlines.Add(Run(line[position..], Plain, background));
            }

            if (index < lines.Length - 1)
            {
                inlines.Add(new LineBreak());
            }
        }

        return inlines;
    }

    private static Run Run(string text, IBrush foreground, IBrush? background) =>
        new(text) { Foreground = foreground, Background = background };
}
