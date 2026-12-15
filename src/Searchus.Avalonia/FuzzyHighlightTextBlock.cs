using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.Media;

namespace Searchus.Avalonia;

/// <summary>
/// A text block that shows <see cref="HighlightSegment"/>s and draws the matched characters in bold
/// (and in <see cref="MatchForeground"/> when set). Use it in a custom item template bound to <see cref="FuzzyResult{T}.Segments"/>.
/// </summary>
public class FuzzyHighlightTextBlock : TextBlock
{
    /// <summary>Defines the <see cref="Segments"/> property.</summary>
    public static readonly StyledProperty<IReadOnlyList<HighlightSegment>?> SegmentsProperty =
        AvaloniaProperty.Register<FuzzyHighlightTextBlock, IReadOnlyList<HighlightSegment>?>(nameof(Segments));

    /// <summary>Defines the <see cref="MatchForeground"/> property.</summary>
    public static readonly StyledProperty<IBrush?> MatchForegroundProperty =
        AvaloniaProperty.Register<FuzzyHighlightTextBlock, IBrush?>(nameof(MatchForeground));

    /// <summary>The text to show, split into matched and unmatched runs.</summary>
    public IReadOnlyList<HighlightSegment>? Segments
    {
        get => GetValue(SegmentsProperty);
        set => SetValue(SegmentsProperty, value);
    }

    /// <summary>The brush for matched characters; null keeps the normal foreground.</summary>
    public IBrush? MatchForeground
    {
        get => GetValue(MatchForegroundProperty);
        set => SetValue(MatchForegroundProperty, value);
    }

    /// <inheritdoc />
    protected override Type StyleKeyOverride => typeof(TextBlock);

    /// <inheritdoc />
    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == SegmentsProperty || change.Property == MatchForegroundProperty)
        {
            BuildInlines();
        }
    }

    private void BuildInlines()
    {
        var inlines = new InlineCollection();
        foreach (var segment in Segments ?? [])
        {
            var run = new Run(segment.Text);
            if (segment.IsMatch)
            {
                run.FontWeight = FontWeight.Bold;
                if (MatchForeground is { } brush)
                {
                    run.Foreground = brush;
                }
            }

            inlines.Add(run);
        }

        Inlines = inlines;
    }
}
