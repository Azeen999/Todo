using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Effects;

namespace PaperTodo;

internal static class TodoReminderDialog
{
    public static bool TryShow(
        Window owner,
        DateTimeOffset initialValue,
        bool animate,
        out DateTimeOffset reminderAt)
    {
        reminderAt = default;
        DateTimeOffset? result = null;
        var initial = RoundUpToMinute(
            initialValue.ToLocalTime());
        var selectedDate = initial.Date;
        var selectedTime = initial.TimeOfDay;

        var dialog = new Window
        {
            Owner = owner,
            Title = Strings.Get("TodoReminderCustomTitle"),
            Width = 356,
            SizeToContent = SizeToContent.Height,
            WindowStartupLocation =
                WindowStartupLocation.CenterOwner,
            WindowStyle = WindowStyle.None,
            ResizeMode = ResizeMode.NoResize,
            AllowsTransparency = true,
            Background = Brushes.Transparent,
            ShowInTaskbar = false,
            Topmost = owner.Topmost,
            FontFamily = AppTypography.UiFontFamily,
            FontSize = AppTypography.Scale(12),
            Language = AppTypography.Language,
            SnapsToDevicePixels = true,
            UseLayoutRounding = true
        };
        AppTypography.ApplyTextRendering(dialog);

        var root = new Border
        {
            Margin = new Thickness(10),
            Padding = new Thickness(16, 14, 16, 15),
            Background = Theme.PaperBrush,
            BorderBrush = Theme.PaperBorderBrush,
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(12),
            Effect = new DropShadowEffect
            {
                BlurRadius = 20,
                ShadowDepth = 3,
                Opacity = Theme.IsDark ? 0.34 : 0.2
            }
        };
        var content = new StackPanel();

        var close = TodoReminderDialogControls.Button(
            "×",
            compact: true);
        close.IsCancel = true;
        close.Click += (_, _) => dialog.DialogResult = false;
        var title = new TextBlock
        {
            Text = Strings.Get("TodoReminderCustomTitle"),
            Foreground = Theme.TextBrush,
            FontSize = AppTypography.Scale(14),
            FontWeight = FontWeights.SemiBold,
            VerticalAlignment = VerticalAlignment.Center
        };
        var header = new Grid();
        header.ColumnDefinitions.Add(new ColumnDefinition
        {
            Width = new GridLength(1, GridUnitType.Star)
        });
        header.ColumnDefinitions.Add(new ColumnDefinition
        {
            Width = GridLength.Auto
        });
        Grid.SetColumn(close, 1);
        header.Children.Add(title);
        header.Children.Add(close);
        var hint = new TextBlock
        {
            Text = Strings.Get("TodoReminderCustomHint"),
            Foreground = Theme.WeakTextBrush,
            FontSize = AppTypography.Scale(10.8),
            TextWrapping = TextWrapping.Wrap,
            Margin = new Thickness(0, 3, 0, 0)
        };
        var heading = new StackPanel();
        heading.Children.Add(header);
        heading.Children.Add(hint);
        var dragSurface = new Border
        {
            Cursor = Cursors.SizeAll,
            Margin = new Thickness(-4, -4, -4, 4),
            Padding = new Thickness(4, 4, 4, 8),
            Child = heading
        };
        dragSurface.MouseLeftButtonDown += (_, e) =>
        {
            if (e.ChangedButton != MouseButton.Left ||
                close.IsMouseOver)
            {
                return;
            }

            try
            {
                dialog.DragMove();
            }
            catch (InvalidOperationException)
            {
                // Windows may release the pointer while native moving starts.
            }
        };
        content.Children.Add(dragSurface);

        var isZh = string.Equals(
            UiLanguages.EffectiveUiCulture.TwoLetterISOLanguageName,
            "zh",
            StringComparison.OrdinalIgnoreCase);
        var isCountdownMode = true;
        var initialDeltaMinutes = Math.Max(1, (int)Math.Ceiling((initial - DateTimeOffset.Now).TotalMinutes));
        var countdownHours = Math.Clamp(initialDeltaMinutes / 60, 0, 99);
        var countdownMinutes = initialDeltaMinutes % 60;
        if (countdownHours == 0 && countdownMinutes == 0)
        {
            countdownMinutes = 30;
        }

        // 双模式切换：倒计时 / 指定时间
        var modeSwitch = new Border
        {
            Background = Theme.Tint((byte)(Theme.IsDark ? 24 : 14)),
            BorderBrush = Theme.PaperBorderBrush,
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(7),
            Padding = new Thickness(2),
            Margin = new Thickness(0, 2, 0, 10)
        };
        var modeGrid = new Grid();
        modeGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        modeGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        var countdownModeTab = new Border
        {
            CornerRadius = new CornerRadius(5),
            Padding = new Thickness(8, 5, 8, 5),
            Cursor = Cursors.Hand
        };
        var countdownModeText = new TextBlock
        {
            Text = isZh ? "提醒倒计时" : "Countdown",
            FontSize = AppTypography.Scale(11.8),
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center
        };
        countdownModeTab.Child = countdownModeText;
        var exactModeTab = new Border
        {
            CornerRadius = new CornerRadius(5),
            Padding = new Thickness(8, 5, 8, 5),
            Cursor = Cursors.Hand
        };
        var exactModeText = new TextBlock
        {
            Text = isZh ? "指定时间" : "Specific time",
            FontSize = AppTypography.Scale(11.8),
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center
        };
        exactModeTab.Child = exactModeText;
        Grid.SetColumn(countdownModeTab, 0);
        Grid.SetColumn(exactModeTab, 1);
        modeGrid.Children.Add(countdownModeTab);
        modeGrid.Children.Add(exactModeTab);
        modeSwitch.Child = modeGrid;
        content.Children.Add(modeSwitch);

        // 倒计时面板
        var countdownPanel = new StackPanel();
        var hoursInput = CreateInput(
            countdownHours.ToString(CultureInfo.InvariantCulture),
            maximumLength: 2);
        var decHours = TodoReminderDialogControls.RepeatButton("−");
        var incHours = TodoReminderDialogControls.RepeatButton("+");
        countdownPanel.Children.Add(BuildAdjustableField(
            isZh ? "小时" : "Hours",
            hoursInput,
            decHours,
            incHours));

        var minsInput = CreateInput(
            countdownMinutes.ToString(CultureInfo.InvariantCulture),
            maximumLength: 4);
        var decMins = TodoReminderDialogControls.RepeatButton("−");
        var incMins = TodoReminderDialogControls.RepeatButton("+");
        var minsField = BuildAdjustableField(
            isZh ? "分钟" : "Minutes",
            minsInput,
            decMins,
            incMins);
        minsField.Margin = new Thickness(0, 9, 0, 0);
        countdownPanel.Children.Add(minsField);

        var countdownPreview = new TextBlock
        {
            Foreground = Theme.WeakTextBrush,
            FontSize = AppTypography.Scale(11),
            Margin = new Thickness(2, 8, 2, 0)
        };
        countdownPanel.Children.Add(countdownPreview);
        content.Children.Add(countdownPanel);

        // 指定时间面板
        var exactPanel = new StackPanel { Visibility = Visibility.Collapsed };
        var dateInput = CreateInput(
            selectedDate.ToString(
                "yyyy-MM-dd",
                CultureInfo.InvariantCulture),
            maximumLength: 10);
        var previousDay =
            TodoReminderDialogControls.RepeatButton("−");
        var nextDay =
            TodoReminderDialogControls.RepeatButton("+");
        var today = CreateQuickDateButton(
            Strings.Get("TodoReminderToday"));
        var tomorrow = CreateQuickDateButton(
            Strings.Get("TodoReminderTomorrow"));
        exactPanel.Children.Add(BuildAdjustableField(
            Strings.Get("TodoReminderDate"),
            dateInput,
            previousDay,
            nextDay,
            today,
            tomorrow));

        var timeInput = CreateInput(
            selectedTime.ToString(
                @"hh\:mm",
                CultureInfo.InvariantCulture),
            maximumLength: 5);
        var previousMinute =
            TodoReminderDialogControls.RepeatButton("−");
        var nextMinute =
            TodoReminderDialogControls.RepeatButton("+");
        var timeField = BuildAdjustableField(
            Strings.Get("TodoReminderTime"),
            timeInput,
            previousMinute,
            nextMinute);
        timeField.Margin = new Thickness(0, 9, 0, 0);
        exactPanel.Children.Add(timeField);
        content.Children.Add(exactPanel);

        var validation = new TextBlock
        {
            Foreground = Theme.DangerBrush,
            FontSize = AppTypography.Scale(10.8),
            TextWrapping = TextWrapping.Wrap,
            Visibility = Visibility.Collapsed,
            Margin = new Thickness(2, 9, 2, 0)
        };

        void UpdateCountdownPreview()
        {
            if (TryReadCountdown(out var h, out var m) && (h > 0 || m > 0))
            {
                var target = DateTimeOffset.Now.AddHours(h).AddMinutes(m);
                countdownPreview.Text = isZh
                    ? $"将在 {target:HH:mm} 提醒"
                    : $"Reminds at {target:HH:mm}";
            }
            else
            {
                countdownPreview.Text = isZh
                    ? "请输入大于 0 的倒计时时间"
                    : "Enter a countdown greater than 0";
            }
        }

        void UpdateModeVisuals()
        {
            countdownModeTab.Background = isCountdownMode ? Theme.ActiveBrush : Brushes.Transparent;
            countdownModeText.Foreground = isCountdownMode ? Theme.PaperBrush : Theme.TextBrush;
            countdownModeText.FontWeight = isCountdownMode ? FontWeights.SemiBold : FontWeights.Normal;
            exactModeTab.Background = !isCountdownMode ? Theme.ActiveBrush : Brushes.Transparent;
            exactModeText.Foreground = !isCountdownMode ? Theme.PaperBrush : Theme.TextBrush;
            exactModeText.FontWeight = !isCountdownMode ? FontWeights.SemiBold : FontWeights.Normal;
            countdownPanel.Visibility = isCountdownMode ? Visibility.Visible : Visibility.Collapsed;
            exactPanel.Visibility = !isCountdownMode ? Visibility.Visible : Visibility.Collapsed;
            validation.Visibility = Visibility.Collapsed;
            if (isCountdownMode)
            {
                UpdateCountdownPreview();
            }
        }

        void AdjustCountdownHours(int delta)
        {
            TryReadCountdown(out countdownHours, out countdownMinutes);
            countdownHours = Math.Clamp(countdownHours + delta, 0, 99);
            hoursInput.Text = countdownHours.ToString(CultureInfo.InvariantCulture);
            validation.Visibility = Visibility.Collapsed;
            UpdateCountdownPreview();
        }

        void AdjustCountdownMinutes(int delta)
        {
            TryReadCountdown(out countdownHours, out countdownMinutes);
            var total = Math.Clamp(countdownHours * 60 + countdownMinutes + delta, 1, 99 * 60 + 59);
            countdownHours = total / 60;
            countdownMinutes = total % 60;
            hoursInput.Text = countdownHours.ToString(CultureInfo.InvariantCulture);
            minsInput.Text = countdownMinutes.ToString(CultureInfo.InvariantCulture);
            validation.Visibility = Visibility.Collapsed;
            UpdateCountdownPreview();
        }

        bool TryReadCountdown(out int h, out int m)
        {
            h = 0;
            m = 0;
            var hText = hoursInput.Text.Trim();
            var mText = minsInput.Text.Trim();
            var hOk = string.IsNullOrEmpty(hText) ||
                      (int.TryParse(hText, NumberStyles.Integer, CultureInfo.InvariantCulture, out h) && h >= 0 && h <= 99);
            var mOk = string.IsNullOrEmpty(mText) ||
                      (int.TryParse(mText, NumberStyles.Integer, CultureInfo.InvariantCulture, out m) && m >= 0 && m <= 1440);
            return hOk && mOk;
        }

        countdownModeTab.MouseLeftButtonDown += (_, _) => { isCountdownMode = true; UpdateModeVisuals(); };
        exactModeTab.MouseLeftButtonDown += (_, _) => { isCountdownMode = false; UpdateModeVisuals(); };
        decHours.Click += (_, _) => AdjustCountdownHours(-1);
        incHours.Click += (_, _) => AdjustCountdownHours(1);
        decMins.Click += (_, _) => AdjustCountdownMinutes(-1);
        incMins.Click += (_, _) => AdjustCountdownMinutes(1);
        hoursInput.TextChanged += (_, _) => UpdateCountdownPreview();
        minsInput.TextChanged += (_, _) => UpdateCountdownPreview();
        hoursInput.PreviewMouseWheel += (_, e) => { AdjustCountdownHours(e.Delta > 0 ? 1 : -1); e.Handled = true; };
        minsInput.PreviewMouseWheel += (_, e) => { AdjustCountdownMinutes(e.Delta > 0 ? 1 : -1); e.Handled = true; };
        hoursInput.PreviewKeyDown += (_, e) => HandleAdjustmentKey(e, AdjustCountdownHours);
        minsInput.PreviewKeyDown += (_, e) => HandleAdjustmentKey(e, AdjustCountdownMinutes);

        content.Children.Add(validation);
        UpdateModeVisuals();

        var cancel = TodoReminderDialogControls.Button(
            Strings.Get("CommonCancel"));
        cancel.IsCancel = true;
        cancel.Click += (_, _) => dialog.DialogResult = false;
        var confirm = TodoReminderDialogControls.Button(
            Strings.Get("CommonOk"),
            primary: true);
        confirm.IsDefault = true;
        confirm.Margin = new Thickness(8, 0, 0, 0);
        confirm.Click += (_, _) =>
        {
            if (isCountdownMode)
            {
                if (!TryReadCountdown(out var h, out var m) || (h == 0 && m == 0))
                {
                    ShowValidation(isZh
                        ? "请输入有效的小时或分钟倒计时。"
                        : "Enter a valid countdown duration.");
                    return;
                }

                result = DateTimeOffset.Now.AddHours(h).AddMinutes(m);
                dialog.DialogResult = true;
                return;
            }

            if (!TryReadDate(out selectedDate))
            {
                ShowValidation(
                    Strings.Get("TodoReminderInvalidDate"));
                return;
            }
            if (!TryReadTime(out selectedTime))
            {
                ShowValidation(
                    Strings.Get("TodoReminderInvalidTime"));
                return;
            }

            var local = DateTime.SpecifyKind(
                selectedDate.Date.Add(selectedTime),
                DateTimeKind.Unspecified);
            if (TimeZoneInfo.Local.IsInvalidTime(local))
            {
                ShowValidation(
                    Strings.Get("TodoReminderInvalidLocalTime"));
                return;
            }

            var candidate = new DateTimeOffset(
                local,
                TimeZoneInfo.Local.GetUtcOffset(local));
            if (candidate <= DateTimeOffset.Now)
            {
                ShowValidation(
                    Strings.Get("TodoReminderFutureRequired"));
                return;
            }

            result = candidate;
            dialog.DialogResult = true;
        };
        var actions = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            HorizontalAlignment = HorizontalAlignment.Right,
            Margin = new Thickness(0, 14, 0, 0)
        };
        actions.Children.Add(cancel);
        actions.Children.Add(confirm);
        content.Children.Add(actions);

        previousDay.Click += (_, _) => AdjustDays(-1);
        nextDay.Click += (_, _) => AdjustDays(1);
        today.Click += (_, _) => SetDate(DateTime.Today);
        tomorrow.Click += (_, _) =>
            SetDate(DateTime.Today.AddDays(1));
        previousMinute.Click += (_, _) => AdjustMinutes(-1);
        nextMinute.Click += (_, _) => AdjustMinutes(1);
        dateInput.PreviewMouseWheel += (_, e) =>
        {
            AdjustDays(e.Delta > 0 ? 1 : -1);
            e.Handled = true;
        };
        timeInput.PreviewMouseWheel += (_, e) =>
        {
            AdjustMinutes(e.Delta > 0 ? 1 : -1);
            e.Handled = true;
        };
        dateInput.PreviewKeyDown += (_, e) =>
            HandleAdjustmentKey(e, AdjustDays);
        timeInput.PreviewKeyDown += (_, e) =>
            HandleAdjustmentKey(e, AdjustMinutes);

        root.Child = content;
        dialog.Content = root;
        if (animate)
        {
            root.Opacity = 0;
            dialog.ContentRendered += (_, _) =>
                AnimationHelper.FadeIn(root, duration: 110);
        }

        if (dialog.ShowDialog() == true && result.HasValue)
        {
            reminderAt = result.Value;
            return true;
        }
        return false;

        void AdjustDays(int days)
        {
            if (TryReadDate(out var date))
            {
                selectedDate = date;
            }
            SetDate(selectedDate.AddDays(days));
        }

        void SetDate(DateTime date)
        {
            selectedDate = date.Date;
            dateInput.Text = selectedDate.ToString(
                "yyyy-MM-dd",
                CultureInfo.InvariantCulture);
            validation.Visibility = Visibility.Collapsed;
        }

        void AdjustMinutes(int minutes)
        {
            if (TryReadDate(out var date))
            {
                selectedDate = date;
            }
            if (TryReadTime(out var time))
            {
                selectedTime = time;
            }

            var adjusted = selectedDate.Date
                .Add(selectedTime)
                .AddMinutes(minutes);
            selectedDate = adjusted.Date;
            selectedTime = adjusted.TimeOfDay;
            dateInput.Text = selectedDate.ToString(
                "yyyy-MM-dd",
                CultureInfo.InvariantCulture);
            timeInput.Text = selectedTime.ToString(
                @"hh\:mm",
                CultureInfo.InvariantCulture);
            validation.Visibility = Visibility.Collapsed;
        }

        bool TryReadDate(out DateTime value)
        {
            return DateTime.TryParseExact(
                    dateInput.Text.Trim(),
                    "yyyy-MM-dd",
                    CultureInfo.InvariantCulture,
                    DateTimeStyles.AllowWhiteSpaces,
                    out value) ||
                DateTime.TryParse(
                    dateInput.Text.Trim(),
                    UiLanguages.EffectiveCulture,
                    DateTimeStyles.AllowWhiteSpaces,
                    out value);
        }

        bool TryReadTime(out TimeSpan value)
        {
            var parsed = DateTime.TryParseExact(
                timeInput.Text.Trim(),
                ["H:mm", "HH:mm"],
                CultureInfo.InvariantCulture,
                DateTimeStyles.AllowWhiteSpaces,
                out var time);
            value = parsed ? time.TimeOfDay : default;
            return parsed;
        }

        void ShowValidation(string message)
        {
            validation.Text = message;
            validation.Visibility = Visibility.Visible;
        }
    }

    private static Border BuildAdjustableField(
        string label,
        TextBox input,
        ButtonBase decrease,
        ButtonBase increase,
        params ButtonBase[] trailingButtons)
    {
        var controls = new Grid();
        controls.ColumnDefinitions.Add(new ColumnDefinition
        {
            Width = GridLength.Auto
        });
        controls.ColumnDefinitions.Add(new ColumnDefinition
        {
            Width = new GridLength(1, GridUnitType.Star)
        });
        controls.ColumnDefinitions.Add(new ColumnDefinition
        {
            Width = GridLength.Auto
        });
        foreach (var _ in trailingButtons)
        {
            controls.ColumnDefinitions.Add(new ColumnDefinition
            {
                Width = GridLength.Auto
            });
        }
        input.Margin = new Thickness(7, 0, 7, 0);
        Grid.SetColumn(input, 1);
        Grid.SetColumn(increase, 2);
        controls.Children.Add(decrease);
        controls.Children.Add(input);
        controls.Children.Add(increase);
        for (var index = 0; index < trailingButtons.Length; index++)
        {
            var button = trailingButtons[index];
            button.Margin = new Thickness(6, 0, 0, 0);
            Grid.SetColumn(button, index + 3);
            controls.Children.Add(button);
        }

        var layout = new StackPanel();
        layout.Children.Add(new TextBlock
        {
            Text = label,
            Foreground = Theme.WeakTextBrush,
            FontSize = AppTypography.Scale(10.8),
            FontWeight = FontWeights.SemiBold,
            Margin = new Thickness(2, 0, 0, 5)
        });
        layout.Children.Add(controls);
        return new Border
        {
            Background = Theme.Tint(
                (byte)(Theme.IsDark ? 18 : 10)),
            BorderBrush = Theme.Tint(38),
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(9),
            Padding = new Thickness(9),
            Child = layout
        };
    }

    private static Button CreateQuickDateButton(string text)
    {
        var button = TodoReminderDialogControls.Button(
            text,
            compact: true);
        button.MinWidth = 44;
        button.Padding = new Thickness(7, 0, 7, 0);
        button.FontSize = AppTypography.Scale(10.5);
        return button;
    }

    private static TextBox CreateInput(
        string text,
        int maximumLength) =>
        new()
        {
            Text = text,
            MaxLength = maximumLength,
            Height = 28,
            Padding = new Thickness(7, 3, 7, 3),
            TextAlignment = TextAlignment.Center,
            VerticalContentAlignment = VerticalAlignment.Center,
            Background = Theme.PaperBrush,
            Foreground = Theme.TextBrush,
            BorderBrush = Theme.Tint(58),
            BorderThickness = new Thickness(1),
            FontFamily = AppTypography.UiFontFamily,
            FontSize = AppTypography.Scale(12),
            FontWeight = FontWeights.SemiBold
        };

    private static void HandleAdjustmentKey(
        KeyEventArgs e,
        Action<int> adjust)
    {
        if (e.Key is not (Key.Up or Key.Down))
        {
            return;
        }

        adjust(e.Key == Key.Up ? 1 : -1);
        e.Handled = true;
    }

    private static DateTimeOffset RoundUpToMinute(
        DateTimeOffset value)
    {
        var minute = new DateTimeOffset(
            value.Year,
            value.Month,
            value.Day,
            value.Hour,
            value.Minute,
            0,
            value.Offset);
        return minute == value ? minute : minute.AddMinutes(1);
    }
}

internal static class TodoReminderDialogControls
{
    public static Button Button(
        string text,
        bool primary = false,
        bool compact = false)
    {
        return new Button
        {
            Content = text,
            Style = CreateButtonStyle(
                typeof(Button),
                primary,
                compact),
            MinWidth = compact ? 28 : 72,
            Height = compact ? 28 : double.NaN,
            FontFamily = AppTypography.UiFontFamily,
            FontSize = AppTypography.Scale(compact ? 14 : 13)
        };
    }

    public static RepeatButton RepeatButton(string text)
    {
        return new RepeatButton
        {
            Content = text,
            Style = CreateButtonStyle(
                typeof(RepeatButton),
                primary: false,
                compact: true),
            MinWidth = 28,
            Height = 28,
            Delay = 360,
            Interval = 70,
            FontFamily = AppTypography.UiFontFamily,
            FontSize = AppTypography.Scale(14)
        };
    }

    private static Style CreateButtonStyle(
        Type targetType,
        bool primary,
        bool compact)
    {
        var style = new Style(targetType);
        style.Setters.Add(new Setter(
            Control.PaddingProperty,
            compact
                ? new Thickness(0)
                : new Thickness(16, 7, 16, 7)));
        style.Setters.Add(new Setter(
            Control.BorderThicknessProperty,
            new Thickness(0)));
        style.Setters.Add(new Setter(
            Control.BackgroundProperty,
            primary ? Theme.ActiveBrush : Theme.Tint(28)));
        style.Setters.Add(new Setter(
            Control.ForegroundProperty,
            primary ? Theme.PaperBrush : Theme.TextBrush));
        style.Setters.Add(new Setter(
            Control.CursorProperty,
            Cursors.Hand));

        var border = new FrameworkElementFactory(typeof(Border));
        border.SetValue(
            Border.CornerRadiusProperty,
            new CornerRadius(compact ? 7 : 8));
        border.SetValue(
            Border.BackgroundProperty,
            new TemplateBindingExtension(
                Control.BackgroundProperty));
        border.SetValue(
            Border.PaddingProperty,
            new TemplateBindingExtension(
                Control.PaddingProperty));
        var presenter = new FrameworkElementFactory(
            typeof(ContentPresenter));
        presenter.SetValue(
            ContentPresenter.ContentProperty,
            new TemplateBindingExtension(
                ContentControl.ContentProperty));
        presenter.SetValue(
            FrameworkElement.HorizontalAlignmentProperty,
            HorizontalAlignment.Center);
        presenter.SetValue(
            FrameworkElement.VerticalAlignmentProperty,
            VerticalAlignment.Center);
        border.AppendChild(presenter);

        var template = new ControlTemplate(targetType)
        {
            VisualTree = border
        };
        var hover = new Trigger
        {
            Property = UIElement.IsMouseOverProperty,
            Value = true
        };
        hover.Setters.Add(new Setter(
            Control.BackgroundProperty,
            primary
                ? Theme.CheckBoxActiveHoverBrush
                : Theme.Tint(46)));
        var pressed = new Trigger
        {
            Property = ButtonBase.IsPressedProperty,
            Value = true
        };
        pressed.Setters.Add(new Setter(
            UIElement.OpacityProperty,
            0.82));
        template.Triggers.Add(hover);
        template.Triggers.Add(pressed);
        style.Setters.Add(new Setter(
            Control.TemplateProperty,
            template));
        return style;
    }
}
