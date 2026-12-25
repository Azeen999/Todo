using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace PaperTodo;

internal sealed class TodoEdgeCapsulePreviewProvider : IEdgeCapsulePreviewProvider
{
    // Load up to 200 meaningful todo items so wheel scrolling and expanding via "..." can view
    // the entire list, while the initial open height cleanly frames the first 3 items.
    internal const int MaximumRenderedItems = 200;
    internal const int DefaultVisibleItems = 3;
    internal const int MaximumItemCharacters = 512;
    internal const double LinkedTargetButtonSizeDip = 20;

    // Total card width lost before todo text reaches its Grid column:
    // host close/chrome 22 + view margins 12 + items right margin 2 + row padding 4 +
    // checkbox column 22 + text margins 4 = 66 DIPs (tighter compact card).
    private const double TodoTextLaneFixedReserveDip = 56;

    public static TodoEdgeCapsulePreviewProvider Instance { get; } = new();

    private TodoEdgeCapsulePreviewProvider()
    {
    }

    public EdgeCapsulePreviewDescriptor Describe(EdgeCapsulePreviewContext context)
    {
        var snapshot = CaptureSnapshot(context.Paper);
        var items = snapshot.Items;
        var initialVisibleCount = Math.Min(items.Count, DefaultVisibleItems);
        var initialItems = items.Take(initialVisibleCount).ToArray();
        var body = string.Join(
            Environment.NewLine,
            items.Take(12).Select(item => PreviewItemText(item.Text)));
        var markerReserve = MaximumMarkerReserveDip(items);
        var textLaneReserve = TodoTextLaneFixedReserveDip + markerReserve;
        var width = EdgeCapsulePreviewMeasure.MeasureWidth(
            context.Title,
            body,
            minimum: 132,
            maximum: 280,
            fixedReserveWidthDip: textLaneReserve,
            bodyScale: 0.88);
        // Estimate exact height for the first 3 todo items so opening cleanly frames them
        // without slicing the 4th checkbox in half.
        var availableTextWidth = Math.Max(1, width - textLaneReserve);
        double height;
        if (items.Count == 0)
        {
            width = Math.Max(132, width);
            height = 104;
        }
        else
        {
            var chromeAndHeaderHeight = EdgeCapsuleLayout.WindowChromeMargin * 2 + 13 + AppTypography.Scale(24);
            var rowsHeight = 0.0;
            foreach (var item in initialItems)
            {
                var lines = Math.Clamp(
                    EdgeCapsulePreviewMeasure.EstimateWrappedLines(
                        PreviewItemText(item.Text),
                        availableTextWidth),
                    1,
                    3);
                rowsHeight += AppTypography.Scale(26) + (lines - 1) * AppTypography.Scale(16);
            }
            var hasMore = snapshot.Total > DefaultVisibleItems;
            var overflowFooterHeight = hasMore ? AppTypography.Scale(24) : 0;
            height = Math.Clamp(
                Math.Ceiling(chromeAndHeaderHeight + rowsHeight + overflowFooterHeight + 2),
                104,
                EdgeCapsulePreviewSize.BuiltInMaximumHeightDip);
        }

        return new EdgeCapsulePreviewDescriptor(
            new EdgeCapsulePreviewSize(width, height),
            size => new TodoEdgeCapsulePreviewView(context, size, snapshot));
    }

    internal static TodoEdgeCapsulePreviewSnapshot CaptureSnapshot(PaperData paper)
    {
        var selected = new List<PaperItem>(MaximumRenderedItems);
        var total = 0;
        var done = 0;
        foreach (var item in paper.Items)
        {
            if (!TodoRules.HasMeaningfulContent(item))
            {
                continue;
            }

            total++;
            if (item.Done)
            {
                done++;
            }

            // Keep only the stable first 12 items by Order. With a fixed-size insertion list this
            // is one model pass, O(n * 12), and never sorts/materializes the complete todo model.
            var insertionIndex = selected.Count;
            for (var index = 0; index < selected.Count; index++)
            {
                if (item.Order < selected[index].Order)
                {
                    insertionIndex = index;
                    break;
                }
            }
            if (insertionIndex == selected.Count)
            {
                if (selected.Count < MaximumRenderedItems)
                {
                    selected.Add(item);
                }
                continue;
            }

            selected.Insert(insertionIndex, item);
            if (selected.Count > MaximumRenderedItems)
            {
                selected.RemoveAt(MaximumRenderedItems);
            }
        }

        return new TodoEdgeCapsulePreviewSnapshot(selected, total, done);
    }

    internal static string PreviewItemText(string? value)
    {
        if (string.IsNullOrEmpty(value))
        {
            return "—";
        }

        // Bound work before trimming/measuring. A single malformed or pasted multi-megabyte item
        // must not make opening the preview proportional to its complete text length.
        var truncated = value.Length > MaximumItemCharacters;
        var bounded = truncated
            ? value[..MaximumItemCharacters]
            : value;
        var text = bounded.Trim();
        if (text.Length == 0)
        {
            return truncated ? "…" : "—";
        }
        if (!truncated)
        {
            return text;
        }
        return text.Length < MaximumItemCharacters
            ? text + "…"
            : text[..(MaximumItemCharacters - 1)] + "…";
    }

    private static double MaximumMarkerReserveDip(IReadOnlyList<PaperItem> items)
    {
        var maximum = 0.0;
        foreach (var item in items)
        {
            var reserve = 0.0;
            if (item.ReminderAt.HasValue || item.ReminderTriggered)
            {
                reserve += AppTypography.Scale(10.5) + 2;
            }
            if (HasLinkedTarget(item))
            {
                // 20 DIP button + its horizontal margin. The final 2 DIP below belongs to the
                // marker lane itself and is shared with a reminder marker on the same row.
                reserve += LinkedTargetButtonSizeDip + 2;
            }
            if (reserve > 0)
            {
                reserve += 2;
            }
            maximum = Math.Max(maximum, reserve);
        }
        return maximum;
    }

    private static bool HasLinkedTarget(PaperItem item) =>
        !string.IsNullOrWhiteSpace(item.LinkedPaperId) ||
        !string.IsNullOrWhiteSpace(item.LinkedPath);
}

internal sealed record TodoEdgeCapsulePreviewSnapshot(
    IReadOnlyList<PaperItem> Items,
    int Total,
    int Done);

internal sealed class TodoEdgeCapsulePreviewView : EdgeCapsuleLivePreviewView
{
    private readonly TextBlock _title;
    private readonly TextBlock _summary;
    private readonly StackPanel _items;
    private readonly TodoEdgeCapsulePreviewViewport _viewport;
    private readonly Grid _heading;
    private bool _rebuilding;
    private TodoEdgeCapsulePreviewSnapshot? _initialSnapshot;

    public TodoEdgeCapsulePreviewView(
        EdgeCapsulePreviewContext context,
        EdgeCapsulePreviewSize size,
        TodoEdgeCapsulePreviewSnapshot initialSnapshot)
        : base(context, size)
    {
        _initialSnapshot = initialSnapshot;
        Margin = new Thickness(7, 7, 5, 6);
        RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        RowDefinitions.Add(new RowDefinition());

        var heading = _heading = new Grid
        {
            Margin = new Thickness(2, 0, 1, 4)
        };
        heading.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        heading.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        heading.ColumnDefinitions.Add(new ColumnDefinition());

        _title = new TextBlock
        {
            FontFamily = AppTypography.UiFontFamily,
            FontSize = AppTypography.Scale(13),
            FontWeight = FontWeights.SemiBold,
            TextTrimming = TextTrimming.CharacterEllipsis,
            VerticalAlignment = VerticalAlignment.Center,
            MaxWidth = Math.Max(48, size.WidthDip - 68)
        };
        _title.SetResourceReference(TextBlock.ForegroundProperty, "TextBrushKey");
        heading.Children.Add(_title);

        _summary = new TextBlock
        {
            Margin = new Thickness(6, 0, 0, 0),
            FontFamily = AppTypography.UiFontFamily,
            FontSize = AppTypography.Scale(11),
            VerticalAlignment = VerticalAlignment.Center
        };
        _summary.SetResourceReference(TextBlock.ForegroundProperty, "WeakTextBrushKey");
        Grid.SetColumn(_summary, 1);
        heading.Children.Add(_summary);
        Children.Add(heading);

        _items = new StackPanel
        {
            Margin = new Thickness(0, 0, 2, 0)
        };
        _viewport = new TodoEdgeCapsulePreviewViewport(_items, ExpandToShowAllItems);
        Grid.SetRow(_viewport, 1);
        Children.Add(_viewport);

        SizeChanged += (_, e) =>
        {
            if (double.IsFinite(e.NewSize.Width) && e.NewSize.Width > 0)
            {
                _title.MaxWidth = Math.Max(48, e.NewSize.Width - 64);
            }
        };

        InitializeLiveContent();
    }

    private void ExpandToShowAllItems()
    {
        if (Context.ResizePreview == null)
        {
            return;
        }

        var currentWidth = double.IsFinite(ActualWidth) && ActualWidth > 1
            ? ActualWidth + Margin.Left + Margin.Right + EdgeCapsuleLayout.CapsuleCloseWidth + EdgeCapsuleLayout.WindowChromeMargin
            : PreviewSize.WidthDip;
        var itemsWidth = Math.Max(40, _viewport.ActualWidth > 1 ? _viewport.ActualWidth - 4 : Math.Max(40, ActualWidth - 6));
        _items.Measure(new Size(itemsWidth, double.PositiveInfinity));
        var measuredItemsHeight = Math.Max(
            _items.DesiredSize.Height,
            _items.Children.Count * AppTypography.Scale(26));
        var headingHeight = _heading.ActualHeight > 1
            ? _heading.ActualHeight + _heading.Margin.Top + _heading.Margin.Bottom
            : AppTypography.Scale(24);
        var fullCardHeight = Math.Ceiling(
            EdgeCapsuleLayout.WindowChromeMargin * 2 +
            Margin.Top + Margin.Bottom +
            headingHeight +
            measuredItemsHeight + 10);
        _viewport.ResetScrollToTop();
        Context.ResizePreview(new EdgeCapsulePreviewSize(currentWidth, fullCardHeight), true);
    }

    protected override void RebuildContent()
    {
        var snapshot = _initialSnapshot ??
            TodoEdgeCapsulePreviewProvider.CaptureSnapshot(Context.Paper);
        _initialSnapshot = null;
        var meaningful = snapshot.Items;

        _title.Text = Context.Title;
        _title.ToolTip = Context.Title;
        _summary.Text = $"{snapshot.Done}/{snapshot.Total}";

        _rebuilding = true;
        try
        {
            _items.Children.Clear();
            if (meaningful.Count == 0)
            {
                var empty = new TextBlock
                {
                    Text = "—",
                    Margin = new Thickness(8, 18, 8, 8),
                    FontFamily = AppTypography.UiFontFamily,
                    FontSize = AppTypography.Scale(16),
                    HorizontalAlignment = HorizontalAlignment.Center
                };
                empty.SetResourceReference(TextBlock.ForegroundProperty, "WeakTextBrushKey");
                _items.Children.Add(empty);
            }
            else
            {
                foreach (var item in meaningful)
                {
                    _items.Children.Add(BuildRow(item));
                }
            }
        }
        finally
        {
            _rebuilding = false;
        }

        _viewport.SetSourceTruncated(snapshot.Total > meaningful.Count);
    }

    private FrameworkElement BuildRow(PaperItem item)
    {
        var row = new Border
        {
            Margin = new Thickness(0, 1, 0, 1),
            Padding = new Thickness(2, 2, 2, 2),
            CornerRadius = new CornerRadius(5),
            Background = Brushes.Transparent
        };
        row.MouseEnter += (_, _) =>
            row.SetResourceReference(Border.BackgroundProperty, "HoverBrushKey");
        row.MouseLeave += (_, _) => row.Background = Brushes.Transparent;

        var grid = new Grid();
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(22) });
        grid.ColumnDefinitions.Add(new ColumnDefinition());
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

        var check = new CheckBox
        {
            IsChecked = item.Done,
            Width = 20,
            Height = 20,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Top,
            Margin = new Thickness(0, 1, 0, 0),
            Cursor = Cursors.Hand,
            Focusable = false,
            FocusVisualStyle = null,
            Style = Context.ReadTodoCheckStyle()
        };
        EdgeCapsulePreviewInteraction.SetConsumesPointer(check, true);
        check.Click += (_, _) =>
        {
            if (_rebuilding)
            {
                return;
            }

            var requested = check.IsChecked == true;
            if (!Context.SetTodoDone(item.Id, requested))
            {
                _rebuilding = true;
                check.IsChecked = item.Done;
                _rebuilding = false;
                return;
            }
        };
        grid.Children.Add(check);

        var text = new TextBlock
        {
            Text = TodoEdgeCapsulePreviewProvider.PreviewItemText(item.Text),
            Margin = new Thickness(2, 0, 2, 0),
            FontFamily = AppTypography.FontFamilyFor(content: true, bold: false),
            FontSize = AppTypography.Scale(12),
            FontWeight = FontWeights.Normal,
            TextWrapping = TextWrapping.Wrap,
            VerticalAlignment = VerticalAlignment.Center
        };
        text.SetResourceReference(
            TextBlock.ForegroundProperty,
            item.Done ? "WeakTextBrushKey" : "TextBrushKey");
        if (item.Done)
        {
            text.TextDecorations = TextDecorations.Strikethrough;
        }
        Grid.SetColumn(text, 1);
        grid.Children.Add(text);

        var marker = BuildItemMarker(item);
        Grid.SetColumn(marker, 2);
        grid.Children.Add(marker);

        row.Child = grid;
        return row;
    }

    private FrameworkElement BuildItemMarker(PaperItem item)
    {
        var markers = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            Margin = new Thickness(1, 0, 1, 0),
            VerticalAlignment = VerticalAlignment.Center
        };

        if (item.ReminderAt.HasValue || item.ReminderTriggered)
        {
            markers.Children.Add(CreateMarkerText("◷"));
        }

        string? linkedMarker = null;
        if (!string.IsNullOrWhiteSpace(item.LinkedPaperId))
        {
            linkedMarker = "↗";
        }
        else if (!string.IsNullOrWhiteSpace(item.LinkedPath))
        {
            linkedMarker = "⌁";
        }

        if (linkedMarker != null)
        {
            var glyph = CreateMarkerText(linkedMarker);
            glyph.Margin = new Thickness(0);
            var link = new Button
            {
                Content = glyph,
                Width = TodoEdgeCapsulePreviewProvider.LinkedTargetButtonSizeDip,
                Height = TodoEdgeCapsulePreviewProvider.LinkedTargetButtonSizeDip,
                Margin = new Thickness(1, 0, 1, 0),
                Padding = new Thickness(0),
                Background = Brushes.Transparent,
                BorderBrush = Brushes.Transparent,
                BorderThickness = new Thickness(0),
                Cursor = Cursors.Hand,
                Focusable = false,
                FocusVisualStyle = null,
                HorizontalContentAlignment = HorizontalAlignment.Center,
                VerticalContentAlignment = VerticalAlignment.Center
            };
            EdgeCapsulePreviewInteraction.SetConsumesPointer(link, true);
            link.MouseEnter += (_, _) =>
            {
                link.SetResourceReference(
                    Control.BackgroundProperty,
                    "HoverBrushKey");
                glyph.SetResourceReference(
                    TextBlock.ForegroundProperty,
                    "LinkBrushKey");
            };
            link.MouseLeave += (_, _) =>
            {
                link.Background = Brushes.Transparent;
                glyph.SetResourceReference(
                    TextBlock.ForegroundProperty,
                    "WeakTextBrushKey");
            };
            link.Click += (_, e) =>
            {
                Context.OpenTodoLinkedTarget(item.Id);
                e.Handled = true;
            };
            markers.Children.Add(link);
        }

        return markers;
    }

    private static TextBlock CreateMarkerText(string text)
    {
        var marker = new TextBlock
        {
            Text = text,
            Margin = new Thickness(1, 0, 1, 0),
            FontFamily = AppTypography.SymbolFontFamily,
            FontSize = AppTypography.Scale(10.5),
            VerticalAlignment = VerticalAlignment.Center
        };
        marker.SetResourceReference(
            TextBlock.ForegroundProperty,
            "WeakTextBrushKey");
        return marker;
    }
}

// Scrollable todo preview viewport with subtle vertical wheel scrolling and a clickable "..."
// footer bar that expands the preview card downward to show all todo items.
internal sealed class TodoEdgeCapsulePreviewViewport : Grid
{
    private readonly StackPanel _items;
    private readonly ScrollViewer _scrollViewer;
    private readonly Button _expandFooter;
    private readonly TextBlock _overflowIndicator;
    private bool _sourceTruncated;

    public TodoEdgeCapsulePreviewViewport(StackPanel items, Action onExpandAll)
    {
        ClipToBounds = true;
        _items = items;

        RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
        RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

        _scrollViewer = new ScrollViewer
        {
            Content = _items,
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
            CanContentScroll = false,
            Focusable = false,
            Padding = new Thickness(0),
            Background = Brushes.Transparent
        };
        _scrollViewer.Resources[typeof(System.Windows.Controls.Primitives.ScrollBar)] = BuildThinScrollBarStyle();
        _scrollViewer.ScrollChanged += (_, _) => UpdateOverflowFooterVisibility();
        _scrollViewer.PreviewMouseWheel += (_, e) =>
        {
            if (_scrollViewer.ScrollableHeight <= 0.5)
            {
                return;
            }

            var target = Math.Clamp(
                _scrollViewer.VerticalOffset - e.Delta * 0.45,
                0,
                _scrollViewer.ScrollableHeight);
            _scrollViewer.ScrollToVerticalOffset(target);
            e.Handled = true;
        };
        Grid.SetRow(_scrollViewer, 0);
        Children.Add(_scrollViewer);

        _overflowIndicator = new TextBlock
        {
            Text = "···",
            FontFamily = AppTypography.UiFontFamily,
            FontSize = AppTypography.Scale(13),
            FontWeight = FontWeights.Bold,
            TextAlignment = TextAlignment.Center,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center
        };
        _overflowIndicator.SetResourceReference(TextBlock.ForegroundProperty, "WeakTextBrushKey");

        var isZh = string.Equals(
            UiLanguages.EffectiveUiCulture.TwoLetterISOLanguageName,
            "zh",
            StringComparison.OrdinalIgnoreCase);

        var footerChrome = new FrameworkElementFactory(typeof(Border));
        footerChrome.SetValue(Border.CornerRadiusProperty, new CornerRadius(5));
        footerChrome.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        var footerPresenter = new FrameworkElementFactory(typeof(ContentPresenter));
        footerPresenter.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Center);
        footerPresenter.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        footerChrome.AppendChild(footerPresenter);

        _expandFooter = new Button
        {
            Height = AppTypography.Scale(22),
            Margin = new Thickness(0, 2, 0, 0),
            Padding = new Thickness(0),
            BorderThickness = new Thickness(0),
            Background = Brushes.Transparent,
            Cursor = Cursors.Hand,
            Focusable = false,
            FocusVisualStyle = null,
            HorizontalAlignment = HorizontalAlignment.Stretch,
            Visibility = Visibility.Collapsed,
            ToolTip = isZh ? "点击展开全部待办" : "Click to expand all todos",
            Content = _overflowIndicator,
            Template = new ControlTemplate(typeof(Button)) { VisualTree = footerChrome }
        };
        EdgeCapsulePreviewInteraction.SetConsumesPointer(_expandFooter, true);
        _expandFooter.MouseEnter += (_, _) =>
        {
            _expandFooter.SetResourceReference(Control.BackgroundProperty, "HoverBrushKey");
            _overflowIndicator.SetResourceReference(TextBlock.ForegroundProperty, "TextBrushKey");
        };
        _expandFooter.MouseLeave += (_, _) =>
        {
            _expandFooter.Background = Brushes.Transparent;
            _overflowIndicator.SetResourceReference(TextBlock.ForegroundProperty, "WeakTextBrushKey");
        };
        _expandFooter.Click += (_, e) =>
        {
            onExpandAll();
            e.Handled = true;
        };
        Grid.SetRow(_expandFooter, 1);
        Children.Add(_expandFooter);

        SizeChanged += (_, _) => UpdateOverflowFooterVisibility();
    }

    public void SetSourceTruncated(bool truncated)
    {
        _sourceTruncated = truncated;
        UpdateOverflowFooterVisibility();
    }

    public void ResetScrollToTop()
    {
        _scrollViewer.ScrollToVerticalOffset(0);
    }

    private void UpdateOverflowFooterVisibility()
    {
        var hasOverflow = _sourceTruncated || _scrollViewer.ScrollableHeight > 2.0;
        _expandFooter.Visibility = hasOverflow ? Visibility.Visible : Visibility.Collapsed;
    }

    private static Style BuildThinScrollBarStyle()
    {
        const string xaml = """
            <Style xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
                   xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
                   TargetType="ScrollBar">
                <Setter Property="Width" Value="5"/>
                <Setter Property="MinWidth" Value="5"/>
                <Setter Property="Background" Value="Transparent"/>
                <Setter Property="Template">
                    <Setter.Value>
                        <ControlTemplate TargetType="ScrollBar">
                            <Grid Background="Transparent">
                                <Track x:Name="PART_Track" IsDirectionReversed="True">
                                    <Track.Thumb>
                                        <Thumb Cursor="Hand">
                                            <Thumb.Template>
                                                <ControlTemplate TargetType="Thumb">
                                                    <Border CornerRadius="2.5"
                                                            Margin="0.5,1,0.5,1"
                                                            Background="{DynamicResource WeakTextBrushKey}"
                                                            Opacity="0.42"/>
                                                </ControlTemplate>
                                            </Thumb.Template>
                                        </Thumb>
                                    </Track.Thumb>
                                </Track>
                            </Grid>
                        </ControlTemplate>
                    </Setter.Value>
                </Setter>
            </Style>
            """;
        return (Style)System.Windows.Markup.XamlReader.Parse(xaml);
    }
}
