using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using Application = System.Windows.Application;

namespace PaperTodo;

public sealed partial class AppController
{
    // Session policy only, not a second saved preference. AllowsTransparency cannot change
    // after HWND creation; keep live editors/undo stacks instead of rebuilding them on selection.
    internal bool UsesNativeMicaWindows { get; private set; }
    private NativeMicaBackdrop? _settingsMica;
    private bool _nativeMicaPreferenceRefreshQueued;

    private void SetPaperSkin(string id)
    {
        if (!PaperSkins.IsValid(id) || PaperSkins.Resolve(State) == id) return;
        if (!SetSettingFromUi("appearance.paper_skin", id)) return;

        var restartRequired = PaperSkins.UsesNativeBackdrop(id) &&
            NativeMicaBackdrop.IsSupported &&
            !UsesNativeMicaWindows;
        if (!restartRequired || _settingsWindow == null)
        {
            return;
        }

        if (!PaperNoticeDialog.ShowChoice(
                _settingsWindow,
                SettingsSidebarLocalized(
                    "重启 Todo",
                    "Restart Todo",
                    "Todo を再起動",
                    "Todo 다시 시작"),
                SettingsSidebarLocalized(
                    "原生材质将在重启 Todo 后生效。要现在立即重启吗？",
                    "The native material will take effect after restarting Todo. Restart now?",
                    "ネイティブ素材は Todo の再起動後に反映されます。今すぐ再起動しますか？",
                    "네이티브 재질은 Todo를 다시 시작한 후 적용됩니다. 지금 다시 시작할까요?"),
                SettingsSidebarLocalized("稍后", "Later", "後で", "나중에"),
                SettingsSidebarLocalized(
                    "立即重启",
                    "Restart now",
                    "今すぐ再起動",
                    "지금 다시 시작")))
        {
            return;
        }

        if (Application.Current is App app)
        {
            app.RequestRestartAfterExit();
        }
        Exit();
    }
    private UIElement CreateSkinSettings()
    {
        var panel = new StackPanel();
        var skin = PaperSkins.Resolve(State);
        panel.Children.Add(WrapWithHint(SettingsFieldLabel(Strings.Get("SettingsPaperSkin")), skin switch
        {
            PaperSkins.TracingPaper => "TipSkinTracingPaper",
            PaperSkins.Aero => "TipSkinAero", PaperSkins.Pixel => "TipSkinPixel", _ => "TipPaperSkin"
        }));
        panel.Children.Add(CreateSkinSelector(skin));
        if (State.AdvancedSettingsMode)
        {
            if (PaperSkins.UsesNativeBackdrop(skin))
            {
                panel.Children.Add(SettingsFieldLabel(SettingsSidebarLocalized(
                    "展开纸片材质透明度", "Expanded paper material transparency", "展開した紙片の素材透明度", "펼친 메모의 재질 투명도")));
                panel.Children.Add(CreateSegmentSelector(
                    [
                        (MaterialTransparencyLevels.VeryLow, SettingsSidebarLocalized("最低", "Very low", "最低", "매우 낮음")),
                        (MaterialTransparencyLevels.Low, SettingsSidebarLocalized("较低", "Low", "低め", "낮음")),
                        (MaterialTransparencyLevels.Medium, SettingsSidebarLocalized("中", "Medium", "中", "중간")),
                        (MaterialTransparencyLevels.High, SettingsSidebarLocalized("较高", "High", "高め", "높음")),
                        (MaterialTransparencyLevels.VeryHigh, SettingsSidebarLocalized("最高", "Very high", "最高", "매우 높음"))
                    ],
                    MaterialTransparencyLevels.Normalize(State.MaterialTransparency),
                    value => SetSettingFromUi("appearance.material_transparency", value)));
            }
            panel.Children.Add(WrapWithHint(SettingsToggle(
                SettingsSidebarLocalized("隐藏外轮廓", "Hide outer border", "外枠を隠す", "외곽선 숨기기"),
                State.HideSurfaceOutline, () =>
                {
                    SetSettingFromUi("appearance.hide_surface_outline", !State.HideSurfaceOutline);
                }), "TipHideSurfaceOutline"));
            if (PaperSkins.UsesNativeBackdrop(skin))
            {
                if (!NativeMicaBackdrop.IsSupported || !UsesNativeMicaWindows)
                    panel.Children.Add(new TextBlock
                    {
                        Text = Strings.Get(!NativeMicaBackdrop.IsSupported ? "SkinNativeUnsupported" : "SkinRestartRequired"),
                        TextWrapping = TextWrapping.Wrap, Foreground = TrayWeakTextBrush,
                        FontSize = AppTypography.Scale(11), Margin = new Thickness(2, 2, 2, 5)
                    });
                panel.Children.Add(WrapWithHint(SettingsToggle(
                    Strings.Get("SettingsMicaAlwaysActive"), State.MicaAlwaysActive, ToggleMicaAlwaysActive), "TipMicaAlwaysActive"));
            }
        }
        return panel;
    }
    private sealed record SkinSelectItem(string Id, string Label, bool IsCurrent);

    private UIElement CreateSkinSelector(string activeSkin)
    {
        var combo = new ComboBox
        {
            Height = AppTypography.FitChrome(32),
            VerticalContentAlignment = VerticalAlignment.Center,
            HorizontalContentAlignment = HorizontalAlignment.Stretch,
            Focusable = false,
            MaxDropDownHeight = 320
        };
        PaperSelectControl.ApplyAppTheme(combo, AppTypography.Scale(12));
        combo.Padding = new Thickness(4, 2, 8, 2);

        // Build a DataTemplate so each dropdown row (and the selection box) renders its own
        // real SkinBorder material surface without sharing visual tree instances.
        var swatchFactory = new FrameworkElementFactory(typeof(SkinBorder));
        swatchFactory.SetBinding(SkinBorder.PreviewSkinOverrideProperty, new Binding(nameof(SkinSelectItem.Id)));
        swatchFactory.SetValue(Border.BackgroundProperty, Theme.PaperBrush);
        swatchFactory.SetValue(Border.BorderBrushProperty, Theme.PaperBorderBrush);
        swatchFactory.SetValue(Border.BorderThicknessProperty, new Thickness(1));
        swatchFactory.SetValue(Border.CornerRadiusProperty, new CornerRadius(5));
        swatchFactory.SetValue(Border.PaddingProperty, new Thickness(10, 4, 10, 4));
        swatchFactory.SetValue(FrameworkElement.MinHeightProperty, AppTypography.FitChrome(24));
        swatchFactory.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Stretch);
        swatchFactory.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);

        var rowGrid = new FrameworkElementFactory(typeof(Grid));
        var colLabel = new FrameworkElementFactory(typeof(ColumnDefinition));
        colLabel.SetValue(ColumnDefinition.WidthProperty, new GridLength(1, GridUnitType.Star));
        var colCheck = new FrameworkElementFactory(typeof(ColumnDefinition));
        colCheck.SetValue(ColumnDefinition.WidthProperty, GridLength.Auto);
        rowGrid.AppendChild(colLabel);
        rowGrid.AppendChild(colCheck);

        var label = new FrameworkElementFactory(typeof(TextBlock));
        label.SetBinding(TextBlock.TextProperty, new Binding(nameof(SkinSelectItem.Label)));
        label.SetValue(TextBlock.ForegroundProperty, Theme.TextBrush);
        label.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        label.SetValue(Grid.ColumnProperty, 0);
        rowGrid.AppendChild(label);

        var check = new FrameworkElementFactory(typeof(TextBlock));
        check.SetValue(TextBlock.TextProperty, "✓");
        check.SetValue(TextBlock.ForegroundProperty, Theme.ActiveBrush);
        check.SetValue(TextBlock.FontWeightProperty, FontWeights.SemiBold);
        check.SetValue(FrameworkElement.MarginProperty, new Thickness(8, 0, 0, 0));
        check.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        check.SetValue(Grid.ColumnProperty, 1);
        check.SetBinding(UIElement.VisibilityProperty, new Binding(nameof(SkinSelectItem.IsCurrent))
        {
            Converter = new BooleanToVisibilityConverter()
        });
        rowGrid.AppendChild(check);

        swatchFactory.AppendChild(rowGrid);
        combo.ItemTemplate = new DataTemplate(typeof(SkinSelectItem)) { VisualTree = swatchFactory };

        // Compact item container so the SkinBorder fills the entire row cleanly.
        var itemStyle = new Style(typeof(ComboBoxItem));
        itemStyle.Setters.Add(new Setter(Control.OverridesDefaultStyleProperty, true));
        itemStyle.Setters.Add(new Setter(UIElement.SnapsToDevicePixelsProperty, true));
        itemStyle.Setters.Add(new Setter(Control.PaddingProperty, new Thickness(2, 2, 2, 2)));
        itemStyle.Setters.Add(new Setter(Control.CursorProperty, Cursors.Hand));
        itemStyle.Setters.Add(new Setter(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Stretch));
        itemStyle.Setters.Add(new Setter(Control.HorizontalContentAlignmentProperty, HorizontalAlignment.Stretch));

        var itemChrome = new FrameworkElementFactory(typeof(Border));
        itemChrome.Name = "SkinRowChrome";
        itemChrome.SetValue(Border.CornerRadiusProperty, new CornerRadius(6));
        itemChrome.SetValue(Border.BackgroundProperty, Brushes.Transparent);
        itemChrome.SetValue(Border.BorderBrushProperty, Brushes.Transparent);
        itemChrome.SetValue(Border.BorderThicknessProperty, new Thickness(1));
        itemChrome.SetValue(Border.PaddingProperty, new TemplateBindingExtension(Control.PaddingProperty));
        var itemPresenter = new FrameworkElementFactory(typeof(ContentPresenter));
        itemPresenter.SetValue(ContentPresenter.ContentSourceProperty, "Content");
        itemPresenter.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Stretch);
        itemPresenter.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        itemChrome.AppendChild(itemPresenter);

        var itemTemplate = new ControlTemplate(typeof(ComboBoxItem)) { VisualTree = itemChrome };
        var highlighted = new Trigger { Property = ComboBoxItem.IsHighlightedProperty, Value = true };
        highlighted.Setters.Add(new Setter(Border.BorderBrushProperty, Theme.ActiveBrush, "SkinRowChrome"));
        highlighted.Setters.Add(new Setter(Border.BackgroundProperty, Theme.HoverBrush, "SkinRowChrome"));
        itemTemplate.Triggers.Add(highlighted);
        var selectedTrigger = new Trigger { Property = ComboBoxItem.IsSelectedProperty, Value = true };
        selectedTrigger.Setters.Add(new Setter(Border.BorderBrushProperty, Theme.ActiveBrush, "SkinRowChrome"));
        itemTemplate.Triggers.Add(selectedTrigger);
        itemStyle.Setters.Add(new Setter(Control.TemplateProperty, itemTemplate));
        combo.ItemContainerStyle = itemStyle;

        SkinSelectItem? selectedItem = null;
        foreach (var id in PaperSkins.All)
        {
            var item = new SkinSelectItem(id, Strings.Get(PaperSkins.LabelKey(id)), string.Equals(id, activeSkin, StringComparison.Ordinal));
            combo.Items.Add(item);
            if (item.IsCurrent)
            {
                selectedItem = item;
            }
        }
        combo.SelectedItem = selectedItem ?? combo.Items[0];

        combo.SelectionChanged += (_, _) =>
        {
            if (combo.SelectedItem is SkinSelectItem selected)
            {
                SetPaperSkin(selected.Id);
            }
        };
        return combo;
    }

    // Paint subscriptions only: do not rebuild editors when animations are toggled.
    private void RefreshSkinSurfaces() => SkinBorder.RefreshLoadedSurfaces();

    // Also refresh decorated skins in fixed light/dark mode when accessibility changes.
    private void QueueNativeMicaPreferenceRefresh()
    {
        var dispatcher = Application.Current.Dispatcher;
        if (dispatcher.HasShutdownStarted) return;
        dispatcher.BeginInvoke(new Action(() =>
        {
            if (IsExiting || _nativeMicaPreferenceRefreshQueued) return;
            _nativeMicaPreferenceRefreshQueued = true;
            dispatcher.BeginInvoke(new Action(() =>
            {
                _nativeMicaPreferenceRefreshQueued = false;
                if (IsExiting) return;
                DwmMicaApi.Instance.InvalidateEnvironment();
                // Refresh semantic foreground colors too, including fixed light/dark in HC.
                RefreshThemeSurfaces();
            }), DispatcherPriority.Background);
        }));
    }
}
