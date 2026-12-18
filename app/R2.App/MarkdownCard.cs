using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;
using System.Windows.Threading;

namespace R2.App;

/// <summary>A markdown file shown in the chat, on R2's side: file name, a COPY key, and the text laid out in the colours of the design.</summary>
public sealed class MarkdownCard : Border
{
    private static readonly Brush Holo = Frozen("#6FD8FF"), Yellow = Frozen("#FFE066"), Text = Frozen("#E8F6FF"), Dark = Frozen("#050B1A"), Code = Frozen("#1F6FD8FF");

    private readonly string _markdown;
    private readonly Plate _key = new() { Fill = Dark, Stroke = Frozen("#BF6FD8FF"), Cursor = Cursors.Hand };
    private readonly TextBlock _copy = new() { Text = "COPIER", Foreground = Holo, FontSize = 10, FontWeight = FontWeights.Bold, VerticalAlignment = VerticalAlignment.Center };

    public MarkdownCard(string name, string markdown)
    {
        _markdown = markdown;
        Background = Frozen("#E0020510");
        BorderBrush = Frozen("#486FD8FF");
        BorderThickness = new Thickness(1);
        HorizontalAlignment = HorizontalAlignment.Left;
        MinWidth = 300;
        MaxWidth = 560;
        Margin = new Thickness(0, 14, 0, 22);

        _key.Child = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            Margin = new Thickness(10, 4, 14, 4),
            Children = { new Path { Data = Geometry.Parse("M0,0 L6,4 L0,8 Z"), Fill = Holo, Margin = new Thickness(0, 0, 7, 0), VerticalAlignment = VerticalAlignment.Center }, _copy }
        };
        _key.MouseLeftButtonUp += (_, _) => Copied();

        var header = new Grid { Margin = new Thickness(14, 8, 10, 8) };
        header.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        header.ColumnDefinitions.Add(new ColumnDefinition());
        header.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        header.Children.Add(new Ellipse { Width = 7, Height = 7, Fill = Holo, VerticalAlignment = VerticalAlignment.Center });
        var title = new TextBlock { Text = name, Foreground = Holo, FontSize = 12, FontWeight = FontWeights.Bold, Margin = new Thickness(10, 0, 18, 0), VerticalAlignment = VerticalAlignment.Center, TextTrimming = TextTrimming.CharacterEllipsis };
        Grid.SetColumn(title, 1);
        header.Children.Add(title);
        Grid.SetColumn(_key, 2);
        header.Children.Add(_key);

        var body = new StackPanel { Margin = new Thickness(18, 12, 18, 14) };
        foreach (var line in markdown.Replace("\r\n", "\n").Split('\n'))
            if (Block(line) is { } block) body.Children.Add(block);

        var stack = new StackPanel();
        stack.Children.Add(header);
        stack.Children.Add(new Border { Height = 1, Background = Frozen("#386FD8FF") });
        stack.Children.Add(new ScrollViewer { MaxHeight = 230, VerticalScrollBarVisibility = ScrollBarVisibility.Hidden, Content = body });
        Child = stack;
    }

    // The text goes to the clipboard and the key says so for a moment.
    private void Copied()
    {
        Clipboard.SetText(_markdown);
        _copy.Text = "COPIÉ";
        _copy.Foreground = Yellow;
        _key.Stroke = Yellow;
        var back = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(1800) };
        back.Tick += (_, _) =>
        {
            back.Stop();
            _copy.Text = "COPIER";
            _copy.Foreground = Holo;
            _key.Stroke = Frozen("#BF6FD8FF");
        };
        back.Start();
    }

    private static UIElement? Block(string line)
    {
        if (line.Trim().Length == 0) return null;
        if (line.StartsWith("## ")) return Paragraph(line[3..], 16, Holo, FontWeights.Bold, new Thickness(0, 12, 0, 4));
        if (line.StartsWith("# ")) return Paragraph(line[2..], 20, Yellow, FontWeights.Bold, new Thickness(0, 0, 0, 6));
        if (line.StartsWith("- ") || line.StartsWith("* "))
            return Item(new Path { Data = Geometry.Parse("M0,0 L6,4 L0,8 Z"), Fill = Holo, Margin = new Thickness(2, 7, 0, 0), VerticalAlignment = VerticalAlignment.Top }, line[2..]);
        var numbered = Regex.Match(line, @"^(\d+)\.\s+(.*)$");
        if (numbered.Success)
            return Item(new TextBlock { Text = numbered.Groups[1].Value + ".", Foreground = Yellow, FontWeight = FontWeights.Bold, FontSize = 15 }, numbered.Groups[2].Value);
        return Paragraph(line, 15, Text, FontWeights.Normal, new Thickness(0, 0, 0, 2));
    }

    private static Grid Item(UIElement marker, string text)
    {
        var row = new Grid();
        row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(20) });
        row.ColumnDefinitions.Add(new ColumnDefinition());
        row.Children.Add(marker);
        var content = Paragraph(text, 15, Text, FontWeights.Normal, new Thickness(0));
        Grid.SetColumn(content, 1);
        row.Children.Add(content);
        return row;
    }

    private static TextBlock Paragraph(string markdown, double size, Brush brush, FontWeight weight, Thickness margin)
    {
        var block = new TextBlock { FontSize = size, Foreground = brush, FontWeight = weight, Margin = margin, TextWrapping = TextWrapping.Wrap };
        // **bold** and `code` inside a line.
        foreach (var part in Regex.Split(markdown, @"(\*\*[^*]+\*\*|`[^`]+`)"))
        {
            if (part.Length == 0) continue;
            if (part.StartsWith("**") && part.EndsWith("**") && part.Length > 4) block.Inlines.Add(new System.Windows.Documents.Run(part[2..^2]) { FontWeight = FontWeights.Bold, Foreground = Brushes.White });
            else if (part.StartsWith('`') && part.EndsWith('`') && part.Length > 2) block.Inlines.Add(new System.Windows.Documents.Run(" " + part[1..^1] + " ") { FontFamily = new FontFamily("Consolas"), Foreground = Yellow, Background = Code });
            else block.Inlines.Add(new System.Windows.Documents.Run(part));
        }
        return block;
    }

    private static Brush Frozen(string colour)
    {
        var brush = new SolidColorBrush((Color)ColorConverter.ConvertFromString(colour));
        brush.Freeze();
        return brush;
    }
}
