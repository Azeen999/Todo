using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;
using System.Windows.Threading;

namespace PaperTodo;

public sealed partial class AppController
{
    private const double SettingsSidebarBaseWidth = 158;
    private readonly Dictionary<SettingsPage, double> _settingsPageScrollOffsets = new();
    private string? _settingsNativePalette;

    // 设置界面默认采用纯净月牙白主区 + 淡雾灰侧边栏（自动适配深浅主题）
    private static SolidColorBrush CreateFrozenBrush(byte r, byte g, byte b)
    {
        var brush = new SolidColorBrush(Color.FromRgb(r, g, b));
        brush.Freeze();
        return brush;
    }

    private static readonly Brush SettingsMainLightBrush = CreateFrozenBrush(250, 251, 253);      // 月牙白 #FAFBFD
    private static readonly Brush SettingsMainDarkBrush = CreateFrozenBrush(31, 34, 39);          // #1F2227
    private static readonly Brush SettingsSidebarLightBrush = CreateFrozenBrush(243, 245, 248);   // 淡雾灰 #F3F5F8
    private static readonly Brush SettingsSidebarDarkBrush = CreateFrozenBrush(24, 26, 31);       // #181A1F
    private static readonly Brush SettingsBorderLightBrush = CreateFrozenBrush(229, 233, 240);    // #E5E9F0
    private static readonly Brush SettingsBorderDarkBrush = CreateFrozenBrush(50, 54, 62);        // #32363E
    private static readonly Brush SettingsNavSelectedLightBrush = CreateFrozenBrush(232, 237, 245); // #E8EDF5
    private static readonly Brush SettingsNavSelectedDarkBrush = CreateFrozenBrush(43, 48, 58);     // #2B303A
    private static readonly Brush SettingsNavHoverLightBrush = CreateFrozenBrush(237, 240, 245);    // #EDF0F5
    private static readonly Brush SettingsNavHoverDarkBrush = CreateFrozenBrush(36, 40, 48);        // #242830
    private static readonly Brush SettingsAccentLightBrush = CreateFrozenBrush(76, 110, 215);       // 清爽蓝灰强调
    private static readonly Brush SettingsAccentDarkBrush = CreateFrozenBrush(130, 166, 255);
    private static readonly Brush SettingsTextLightBrush = CreateFrozenBrush(31, 35, 41);           // #1F2329
    private static readonly Brush SettingsTextDarkBrush = CreateFrozenBrush(230, 233, 239);         // #E6E9EF
    private static readonly Brush SettingsWeakTextLightBrush = CreateFrozenBrush(100, 106, 115);    // #646A73
    private static readonly Brush SettingsWeakTextDarkBrush = CreateFrozenBrush(154, 161, 174);     // #9AA1AE
    private static readonly Brush SettingsCardLightBrush = CreateFrozenBrush(244, 246, 250);        // #F4F6FA
    private static readonly Brush SettingsCardDarkBrush = CreateFrozenBrush(37, 41, 49);            // #252931

    private static Brush SettingsMainBackgroundBrush => Theme.IsDark ? SettingsMainDarkBrush : SettingsMainLightBrush;
    private static Brush SettingsSidebarBackgroundBrush => Theme.IsDark ? SettingsSidebarDarkBrush : SettingsSidebarLightBrush;
    private static Brush SettingsBorderBrush => Theme.IsDark ? SettingsBorderDarkBrush : SettingsBorderLightBrush;
    private static Brush SettingsNavSelectedBrush => Theme.IsDark ? SettingsNavSelectedDarkBrush : SettingsNavSelectedLightBrush;
    private static Brush SettingsNavHoverBrush => Theme.IsDark ? SettingsNavHoverDarkBrush : SettingsNavHoverLightBrush;
    private static Brush SettingsAccentBrush => Theme.IsDark ? SettingsAccentDarkBrush : SettingsAccentLightBrush;
    private static Brush SettingsTextBrush => Theme.IsDark ? SettingsTextDarkBrush : SettingsTextLightBrush;
    private static Brush SettingsWeakTextBrush => Theme.IsDark ? SettingsWeakTextDarkBrush : SettingsWeakTextLightBrush;
    private static Brush SettingsCardBackgroundBrush => Theme.IsDark ? SettingsCardDarkBrush : SettingsCardLightBrush;

    private void RefreshSettingsWindowContent()
    {
        if (_settingsWindow is not { } window)
        {
            return;
        }

        // Rebuilding or navigating away from the workspace page discards its inline
        // rename draft, without silently saving it.
        CancelWorkspaceRenameOnPointer(null);

        // Focus loss after detaching the old tree is deferred. Commit the active editor
        // before its replacement reads State, so a theme/display refresh keeps the draft.
        // Unfocused editors may still show values superseded by a page-defaults restore.
        if (_settingsExternalMarkdownTextBox is { IsKeyboardFocusWithin: true } editor)
        {
            CommitExternalMarkdownExtension(editor);
        }

        // The viewer belongs to the page that was displayed before navigation or refresh.
        // A tree rebuilt again before Loaded has not restored its saved offset yet.
        if (_settingsPageScrollViewerPage is { } displayedPage &&
            _settingsPageScrollViewer is { IsLoaded: true } previousViewer)
        {
            _settingsPageScrollOffsets[displayedPage] = previousViewer.VerticalOffset;
        }

        if (!State.AdvancedSettingsMode &&
            _settingsPage is SettingsPage.Shortcuts or SettingsPage.Labs or SettingsPage.Workspaces or SettingsPage.Plugins)
        {
            _settingsPage = SettingsPage.General;
            _shortcutRecordingCommandId = null;
            ClearShortcutApplyFailure();
        }
        if (SupportsShortcutRecording(_settingsPage))
        {
            EnsureShortcutDraft();
        }

        InvalidateSystemThemeCacheIfNeeded();
        _settingsRegionRefreshers.Clear();
        _pluginStatusRefreshers.Clear();
        _settingsExternalMarkdownTextBox = null;
        _settingsHidePapersFromTaskbarCheckBox = null;
        _settingsHidePapersFromWindowSwitcherCheckBox = null;

        window.Title = Strings.Get("TraySettings");
        window.SizeToContent = SizeToContent.Manual;
        window.FontFamily = AppTypography.UiFontFamily;
        window.FontSize = AppTypography.Scale(12);
        window.Language = AppTypography.Language;
        AppTypography.ApplyTextRendering(window);
        window.Content = BuildSettingsSidebarWindowContent(window);
        ApplySettingsSidebarFrame(window);
        _settingsMica?.Refresh(Theme.UsesNativeBackdrop, Theme.IsDark, PaperSkins.NativeBackdrop(Theme.Skin), State.MicaAlwaysActive, force: _settingsNativePalette != State.ColorScheme);
        _settingsNativePalette = State.ColorScheme;
    }

    private void RefreshSettingsForChange(string id)
    {
        if (id is "general.advanced_settings" or "appearance.custom_font_enabled")
        {
            RefreshSettingsWindowContent();
            return;
        }
        if (id is "window.hide_from_taskbar" or "window.hide_from_switcher")
        {
            RefreshSettingsSystemVisibilityToggleStates();
            return;
        }
        if (id is "capsule.enabled" or "capsule.edge_enabled" or "capsule.master_enabled" or
            "capsule.free_queues" or "capsule.show_while_expanded" or
            "capsule.remember_expanded_position" or "capsule.click_to_collapse")
        {
            RefreshSettingsCapsuleToggleStates();
            return;
        }
        if (id is "todo.paper_links" or "todo.hide_linked_paper_capsules")
        {
            RefreshSettingsCapsuleToggleStates();
            RefreshSettingsRegions("general.todos");
            if (id == "todo.paper_links") RefreshSettingsRegions("general.topbar");
            return;
        }
        if (id == "note.external_extension") return; // The live editor is synchronized by its effect.
        var region = id switch
        {
            "general.data_merge_conflicts" => "workspace.data",
            "general.tooltips" => "visual.options",
            "appearance.background_blend" or "appearance.background_stretch" or
                "appearance.background_layout" => "visual.background",
            "window.fullscreen_mode" or "window.hide_papers_in_capture" or
                "window.hide_capsules_in_capture" => "general.options",
            "title.max_length" or "capsule.title_measure_limit" or "capsule.hide_close_button" or
                "capsule.master_compact" => "general.capsuleAppearance",
            "capsule.gap" => "visual.options",
            "note.line_spacing" or "todo.item_spacing" => id,
            "edge.non_topmost" => "general.capsules",
            "scripts.run_linked_on_click" => "general.todos",
            "note.markdown_mode" or "note.edit_animations" or "note.image_reference_text" => "note.markdown",
            "note.compress_large_images" => "note.images",
            _ when id.StartsWith("todo.reminder", StringComparison.Ordinal) => "labs.reminders",
            _ => id.Split('.')[0] switch
            {
                "general" => "general.options",
                "topbar" => "general.topbar",
                "privacy" => "general.telemetry",
                "appearance" => "visual.options",
                "todo" => "general.todos",
                "edge" => "general.edgeBrowsing",
                "focus" => "labs.focus",
                "interaction" => "labs.passive",
                "window" => "labs.window",
                "scripts" => "note.scripts",
                "shortcuts" => "shortcuts.bindings",
                "mcp" => "workspace.mcp",
                _ => ""
            }
        };
        RefreshSettingsRegions(region);
        if (id == "window.tether_enabled") RefreshSettingsRegions("general.topbar");
        if (region == "shortcuts.bindings") RefreshSettingsRegions("labs.passive");
    }

    private UIElement BuildSettingsSidebarWindowContent(Window window)
    {
        // Navigation replaces page content, not the HWND's material owner. Keep its
        // current scene, exclusion lease and DWM state alive across a page switch.
        var frame = window.Content as SkinBorder ?? new SkinBorder
        {
            BorderThickness = new Thickness(1),
            SnapsToDevicePixels = true
        };
        if (_settingsMica?.IsActive != true)
        { frame.Background = SettingsMainBackgroundBrush; frame.BorderBrush = SettingsBorderBrush; }
        frame.CornerRadius = new CornerRadius(UsesNativeMicaWindows ? NativeMicaBackdrop.CornerRadius : 10);
        frame.RefreshSkin();

        var root = new Grid();
        root.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(SettingsSidebarNavigationWidth()) });
        root.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1) });
        root.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

        var navigation = BuildSettingsSidebarNavigation(window);
        Grid.SetColumn(navigation, 0);
        root.Children.Add(navigation);

        var separator = new Border
        {
            Background = SettingsBorderBrush,
            Opacity = 0.9
        };
        Grid.SetColumn(separator, 1);
        root.Children.Add(separator);

        var pageArea = new Grid();
        pageArea.RowDefinitions.Add(new RowDefinition { Height = new GridLength(20) });
        pageArea.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
        Grid.SetColumn(pageArea, 2);
        root.Children.Add(pageArea);

        var closeRow = BuildSettingsSidebarCloseRow(window);
        Grid.SetRow(closeRow, 0);
        pageArea.Children.Add(closeRow);

        var pageHost = BuildSettingsPageHost();
        Grid.SetRow(pageHost, 1);
        pageArea.Children.Add(pageHost);

        frame.Child = root;
        return frame;
    }

    private Grid BuildSettingsSidebarTitleRow(Window window)
    {
        var titleRow = new Grid
        {
            Height = 44,
            Background = Brushes.Transparent,
            Cursor = Cursors.SizeAll,
            Margin = new Thickness(14, 4, 10, 0)
        };
        AttachSettingsSidebarDragBehavior(titleRow, window);

        titleRow.Children.Add(new TextBlock
        {
            Text = Strings.Get("TraySettings"),
            Foreground = SettingsTextBrush,
            FontSize = AppTypography.Scale(15),
            FontWeight = FontWeights.SemiBold,
            VerticalAlignment = VerticalAlignment.Center
        });
        return titleRow;
    }

    private Grid BuildSettingsSidebarCloseRow(Window window)
    {
        var closeRow = new Grid
        {
            Height = 20,
            Background = Brushes.Transparent,
            Cursor = Cursors.SizeAll
        };
        AttachSettingsSidebarDragBehavior(closeRow, window);

        var closeGlyph = new Path
        {
            Data = Geometry.Parse("M 1,1 L 7,7 M 7,1 L 1,7"),
            StrokeThickness = 1.2,
            StrokeStartLineCap = PenLineCap.Round,
            StrokeEndLineCap = PenLineCap.Round,
            StrokeLineJoin = PenLineJoin.Round,
            Width = 8,
            Height = 8,
            Stretch = Stretch.None,
            IsHitTestVisible = false,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center
        };
        closeGlyph.SetBinding(
            Shape.StrokeProperty,
            new System.Windows.Data.Binding(nameof(Control.Foreground))
            {
                RelativeSource = new System.Windows.Data.RelativeSource(
                    System.Windows.Data.RelativeSourceMode.FindAncestor,
                    typeof(Button),
                    1)
            });

        var closeButton = new Button
        {
            Content = closeGlyph,
            Width = 26,
            Height = 20,
            Padding = new Thickness(0),
            Margin = new Thickness(0, 0, 1, 0),
            BorderThickness = new Thickness(1),
            Background = Brushes.Transparent,
            Foreground = TrayWeakTextBrush,
            Cursor = Cursors.Hand,
            Focusable = false,
            HorizontalAlignment = HorizontalAlignment.Right,
            VerticalAlignment = VerticalAlignment.Top,
            HorizontalContentAlignment = HorizontalAlignment.Center,
            VerticalContentAlignment = VerticalAlignment.Center,
            Style = BuildSettingsCloseButtonStyle()
        };
        closeButton.Click += (_, _) => window.Close();
        closeRow.Children.Add(closeButton);
        return closeRow;
    }

    private void AttachSettingsSidebarDragBehavior(UIElement surface, Window window)
    {
        surface.MouseLeftButtonDown += (_, e) =>
        {
            if (e.ChangedButton != MouseButton.Left)
            {
                return;
            }

            var previousWorkArea = WindowWorkAreaHelper.WorkAreaFor(window);
            try
            {
                window.DragMove();
            }
            catch
            {
                // DragMove can throw if the button is released before WPF enters the move loop.
            }

            if (!previousWorkArea.Equals(WindowWorkAreaHelper.WorkAreaFor(window)))
            {
                RefreshSettingsSidebarAfterMonitorChange(window);
            }
        };
    }

    private UIElement BuildSettingsSidebarNavigation(Window window)
    {
        var shell = new Border
        {
            Background = SettingsSidebarBackgroundBrush,
            CornerRadius = new CornerRadius(9, 0, 0, 9),
            Margin = new Thickness(1, 1, 0, 1)
        };
        var root = new DockPanel
        {
            LastChildFill = true,
            Background = Brushes.Transparent
        };
        shell.Child = root;

        var titleRow = BuildSettingsSidebarTitleRow(window);
        DockPanel.SetDock(titleRow, Dock.Top);
        root.Children.Add(titleRow);

        var footer = new StackPanel
        {
            Margin = new Thickness(12, 8, 12, 10)
        };
        footer.Children.Add(new Border
        {
            Height = 1,
            Background = SettingsBorderBrush,
            Opacity = 0.85,
            Margin = new Thickness(0, 0, 0, 10)
        });

        var advancedModeToggle = SettingsToggle(
            Strings.Get("SettingsAdvancedMode"),
            State.AdvancedSettingsMode,
            ToggleAdvancedSettingsMode);
        advancedModeToggle.FontSize = AppTypography.Scale(11.5);
        advancedModeToggle.Margin = new Thickness(2, 2, 0, 0);
        advancedModeToggle.IsEnabled = !FollowsMainWorkspaceSettings;
        advancedModeToggle.ToolTip = BuildSettingsHintTooltip(Strings.Get("TipAdvancedSettingsMode"));
        ToolTipService.SetShowOnDisabled(advancedModeToggle, true);
        ToolTipPreferences.SetAlwaysEnabled(advancedModeToggle, true);
        footer.Children.Add(advancedModeToggle);

        DockPanel.SetDock(footer, Dock.Bottom);
        root.Children.Add(footer);

        var navigationItems = new StackPanel
        {
            Margin = new Thickness(10, 10, 10, 0)
        };
        foreach (var page in SettingsPages())
        {
            if (page == SettingsPage.Shortcuts)
                navigationItems.Children.Add(new Border
                {
                    Height = 1,
                    Margin = new Thickness(12, 8, 12, 8),
                    Background = SettingsBorderBrush,
                    Opacity = 0.8,
                    SnapsToDevicePixels = true
                });
            navigationItems.Children.Add(BuildSettingsSidebarNavigationItem(page));
        }
        root.Children.Add(new ScrollViewer
        {
            Content = navigationItems,
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
            CanContentScroll = false,
            PanningMode = PanningMode.VerticalOnly
        });
        return shell;
    }

    private IEnumerable<SettingsPage> SettingsPages()
    {
        yield return SettingsPage.General;
        yield return SettingsPage.NotesAndTodos;
        yield return SettingsPage.Visual;
        if (State.AdvancedSettingsMode)
        {
            yield return SettingsPage.Shortcuts;
            yield return SettingsPage.Workspaces;
            yield return SettingsPage.Plugins;
            yield return SettingsPage.Labs;
        }
    }

    private double SettingsSidebarNavigationWidth()
    {
        double MeasureLabel(string text, double fontSize, double padding)
        {
            var label = new TextBlock
            {
                Text = text,
                FontFamily = AppTypography.UiFontFamily,
                FontSize = AppTypography.Scale(fontSize),
                FontWeight = FontWeights.SemiBold,
                Language = AppTypography.Language
            };
            AppTypography.ApplyTextRendering(label);
            label.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
            return label.DesiredSize.Width + padding;
        }

        // Measure selected-weight labels too, so navigating cannot move the divider.
        var width = MeasureLabel(Strings.Get("SettingsAdvancedMode"), 11.5, 50);
        foreach (var page in SettingsPages())
            width = Math.Max(width, MeasureLabel(SettingsPageLabel(page), 12.5, 42));
        return Math.Clamp(Math.Ceiling(width), SettingsSidebarBaseWidth, SettingsSidebarBaseWidth * 1.2);
    }

    private UIElement BuildSettingsSidebarNavigationItem(SettingsPage page)
    {
        var active = page == _settingsPage;
        var border = new Border
        {
            Height = 34,
            CornerRadius = new CornerRadius(6),
            Background = active
                ? SettingsNavSelectedBrush
                : Brushes.Transparent,
            Cursor = Cursors.Hand,
            Margin = new Thickness(0, 1, 0, 1)
        };

        var grid = new Grid();
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(3) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

        var indicator = new Border
        {
            Width = 3,
            Height = 18,
            CornerRadius = new CornerRadius(1.5),
            Background = active ? SettingsAccentBrush : Brushes.Transparent,
            VerticalAlignment = VerticalAlignment.Center
        };
        Grid.SetColumn(indicator, 0);
        grid.Children.Add(indicator);

        var label = new TextBlock
        {
            Text = SettingsPageLabel(page),
            Foreground = active ? SettingsTextBrush : SettingsWeakTextBrush,
            FontSize = AppTypography.Scale(12.5),
            FontWeight = active ? FontWeights.SemiBold : FontWeights.Normal,
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(10, 0, 8, 0),
            TextTrimming = TextTrimming.CharacterEllipsis
        };
        Grid.SetColumn(label, 1);
        grid.Children.Add(label);
        border.Child = grid;

        border.MouseEnter += (_, _) =>
        {
            if (page != _settingsPage)
            {
                border.Background = SettingsNavHoverBrush;
                label.Foreground = SettingsTextBrush;
            }
        };
        border.MouseLeave += (_, _) =>
        {
            if (page != _settingsPage)
            {
                border.Background = Brushes.Transparent;
                label.Foreground = SettingsWeakTextBrush;
            }
        };
        border.MouseLeftButtonDown += (_, e) =>
        {
            if (page != _settingsPage)
            {
                ShowSettingsWindow(page);
            }
            e.Handled = true;
        };
        return border;
    }

    private Action? RestoreActionForCurrentSettingsPage() => _settingsPage switch
    {
        SettingsPage.General => RestoreSettingsSidebarGeneralDefaults,
        SettingsPage.NotesAndTodos => RestoreSettingsSidebarNotesAndTodosDefaults,
        SettingsPage.Visual => RestoreVisualSettingsPageDefaults,
        SettingsPage.Shortcuts => RestoreShortcutSettingsPageDefaults,
        SettingsPage.Labs => RestoreLabsSettingsPageDefaults,
        _ => null
    };

    private UIElement BuildSettingsPageHost()
    {
        var root = new DockPanel
        {
            LastChildFill = true,
            Margin = new Thickness(14, 0, 4, 12)
        };

        if (RestoreActionForCurrentSettingsPage() is { } restoreAction)
        {
            var footer = new Grid
            {
                Margin = new Thickness(8, 10, 14, 2)
            };
            footer.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            footer.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            var restore = SettingsTextButton(Strings.Get("SettingsRestorePageDefaults"));
            restore.MinWidth = 104;
            restore.Padding = new Thickness(16, 0, 16, 0);
            restore.Click += (_, _) => restoreAction();
            Grid.SetColumn(restore, 1);
            footer.Children.Add(restore);

            DockPanel.SetDock(footer, Dock.Bottom);
            root.Children.Add(footer);
        }

        // Keep the page width static. Use the already-empty host edge as clipping room
        // instead of changing width after the page has been shown.
        var content = new Border
        {
            Width = SettingsContentWidth() + 18,
            Padding = new Thickness(8, 0, 8, 0),
            HorizontalAlignment = HorizontalAlignment.Left,
            Child = WithWorkspaceSettingsInheritance(BuildSettingsPage())
        };

        var scrollViewer = new ScrollViewer
        {
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Auto,
            CanContentScroll = false,
            PanningMode = PanningMode.Both,
            Content = content
        };
        _settingsPageScrollViewer = scrollViewer;
        _settingsPageScrollViewerPage = _settingsPage;
        if (_settingsPageScrollOffsets.TryGetValue(_settingsPage, out var offset) && offset > 0)
        {
            scrollViewer.Loaded += (_, _) => scrollViewer.Dispatcher.BeginInvoke(
                (Action)(() => scrollViewer.ScrollToVerticalOffset(
                    Math.Min(offset, scrollViewer.ScrollableHeight))),
                DispatcherPriority.ContextIdle);
        }
        root.Children.Add(scrollViewer);
        return root;
    }

    private UIElement BuildSettingsPage() => _settingsPage switch
    {
        SettingsPage.General => BuildSettingsSidebarGeneralPage(),
        SettingsPage.Workspaces => BuildWorkspaceSettingsPage(),
        SettingsPage.NotesAndTodos => BuildSettingsSidebarNotesAndTodosPage(),
        SettingsPage.Visual => BuildSettingsLiveRegion("visual.options", BuildVisualSettingsPage),
        SettingsPage.Shortcuts => BuildSettingsLiveRegion("shortcuts.bindings", BuildShortcutSettingsPage),
        SettingsPage.Plugins => BuildPluginsSettingsPage(),
        SettingsPage.Labs => BuildLabsSettingsPage(),
        _ => BuildSettingsSidebarGeneralPage()
    };

    private string SettingsPageLabel(SettingsPage page) => page switch
    {
        SettingsPage.General => SettingsSidebarLocalized(
            "常规", "General", "一般", "일반"),
        SettingsPage.Workspaces => Strings.Get("WorkspaceDataSettingsTitle"),
        SettingsPage.NotesAndTodos => Strings.Get("SettingsNotesAndTodos"),
        SettingsPage.Visual => Strings.Get("SettingsVisual"),
        SettingsPage.Shortcuts => Strings.Get("SettingsShortcuts"),
        SettingsPage.Plugins => Strings.Get("SettingsPlugins"),
        SettingsPage.Labs => Strings.Get("SettingsLabs"),
        _ => Strings.Get("TraySettings")
    };

    private static string SettingsSidebarLocalized(
        string chinese,
        string english,
        string japanese,
        string korean)
    {
        return UiLanguages.EffectiveUiCulture.TwoLetterISOLanguageName switch
        {
            "en" => english,
            "ja" => japanese,
            "ko" => korean,
            _ => chinese
        };
    }

    private void ApplySettingsSidebarFrame(Window window)
    {
        var workArea = WindowWorkAreaHelper.WorkAreaFor(window);
        var (targetWidth, targetHeight) = SettingsSidebarSizeForWorkArea(
            workArea, SettingsSidebarNavigationWidth(), State.AdvancedSettingsMode);

        var wasVisible = window.IsVisible;
        var oldLeft = window.Left;
        var oldTop = window.Top;

        window.WindowStartupLocation = WindowStartupLocation.Manual;
        window.Width = targetWidth;
        window.Height = targetHeight;

        if (!wasVisible || !double.IsFinite(oldLeft) || !double.IsFinite(oldTop))
        {
            window.Left = workArea.Left + (workArea.Width - targetWidth) / 2;
            window.Top = workArea.Top + (workArea.Height - targetHeight) / 2;
            return;
        }

        window.Left = ClampWindowCoordinate(
            oldLeft,
            workArea.Left + 16,
            workArea.Right - targetWidth - 16);
        window.Top = ClampWindowCoordinate(
            oldTop,
            workArea.Top + 16,
            workArea.Bottom - targetHeight - 16);
    }


    private static (double Width, double Height) SettingsSidebarSizeForWorkArea(
        Rect workArea, double navigationWidth, bool advancedMode)
    {
        var baseWidth = advancedMode ? 840 : 560;
        var baseHeight = advancedMode ? 620 : 510;
        var targetWidth = Math.Min(baseWidth + navigationWidth - SettingsSidebarBaseWidth,
            Math.Max(360, workArea.Width - 48));
        var targetHeight = Math.Min(baseHeight, Math.Max(320, workArea.Height - 48));

        // Preserve the normal minimum size when possible, but never let that minimum push the
        // window outside a tiny/high-DPI work area. Keep 16 DIPs of margin on each side.
        targetWidth = Math.Min(targetWidth, Math.Max(1, workArea.Width - 32));
        targetHeight = Math.Min(targetHeight, Math.Max(1, workArea.Height - 32));
        return (targetWidth, targetHeight);
    }

    private void RefreshSettingsSidebarAfterMonitorChange(Window window)
    {
        _ = window.Dispatcher.BeginInvoke(
            (Action)RefreshSettingsWindowContent,
            DispatcherPriority.Background);
    }
}
