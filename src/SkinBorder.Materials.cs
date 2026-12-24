using System;
using System.Windows;
using System.Windows.Media;

namespace PaperTodo;

internal sealed partial class SkinBorder
{
    private Brush _header = Brushes.Transparent;
    private Brush _aeroReadabilityVeil = Brushes.Transparent;
    private readonly MatrixTransform _reflectionShift = new();
    private readonly LinearGradientBrush _aeroReflection = new()
    {
        MappingMode = BrushMappingMode.Absolute,
        StartPoint = new Point(-180, -100), EndPoint = new Point(680, 430),
        SpreadMethod = GradientSpreadMethod.Reflect
    };
    private DrawingGroup? _relief;
    internal bool HasMaterialRelief => _relief != null;
    private (Size Size, CornerRadius Radius, Thickness Border, double DpiX, double DpiY, string Skin, bool Dark)? _reliefKey;

    private void EnsureBrushes(Color background)
    {
        var palette = PreviewSkinOverride != null ? Theme.MaterialColorsFor(Skin) : Theme.MaterialColors;
        var key = (Skin, _dark, IsCapsule, IsMenu, MaterialStrength, background,
            palette, Theme.PaperBrush, Theme.ActiveBrush, UseLightweightMaterial, IsEdgeActiveMaterial);
        if (_brushKey == key) return;
        _brushKey = key;
        BrushBuildCount++;
        _surfaceVersion++;
        var paper = palette.Surface;
        _aeroReadabilityVeil = Brushes.Transparent;
        if (UseLightweightMaterial && PaperSkins.UsesNativeBackdrop(Skin))
        {
            var preview = palette.Preview;
            if (IsAuxiliary)
                preview = Color.FromArgb(255, preview.R, preview.G, preview.B);
            _fill = Frozen(new SolidColorBrush(preview));
            _shine = _header = Brushes.Transparent;
            return;
        }
        var opaque = PreviewSkinOverride == null && (IsFormTransition || !PaperSkins.UsesNativeBackdrop(Skin) || background.A == 255);
        byte alpha = PreviewSkinOverride != null
            ? PreviewSwatchAlpha(Skin, palette.TransmissionAlpha)
            : EffectiveTransmissionAlpha(opaque, palette.TransmissionAlpha);
        _fill = Frozen(new SolidColorBrush(WithAlpha(paper, alpha)));
        _shine = _header = Brushes.Transparent;
        switch (Skin)
        {
            case PaperSkins.Mica:
            case PaperSkins.Acrylic:
            case PaperSkins.ClearAcrylic:
                // Main Mica/Acrylic keeps its native DWM backdrop. Layered
                // auxiliary surfaces receive an opaque, readable color recipe.
                var nativeHighlight = Skin == PaperSkins.Mica ? .045 : Skin == PaperSkins.Acrylic ? .095 : .14;
                var density = alpha;
                _fill = Gradient(0, WithAlpha(Mix(paper, Colors.White, nativeHighlight), density),
                    1, WithAlpha(paper, density));
                _shine = Skin == PaperSkins.ClearAcrylic
                    ? Frozen(new LinearGradientBrush(new GradientStopCollection
                    {
                        new(White(_dark ? 34 : 78), 0),
                        new(White(_dark ? 8 : 24), 0.45),
                        new(White(0), 1)
                    }, new Point(0, 0), new Point(1, 1)))
                    : Gradient(0, White(_dark ? 18 : 34), 1, White(0));
                break;
            case PaperSkins.Aero:
                // Aero needs colored transmission and bounded specular bands. Mixing
                // blue into opaque white paper and stacking a broad white wash made milk.
                var glass = opaque ? Mix(((SolidColorBrush)Theme.PaperBrush).Color, paper, .18) : paper;
                var top = Mix(glass, Colors.White, .035);
                var low = Mix(glass, Color.FromRgb(12, 39, 66), opaque ? .06 : .25);
                byte a = alpha;
                _fill = Frozen(new LinearGradientBrush(new GradientStopCollection
                {
                    new(WithAlpha(top, a), 0), new(WithAlpha(glass, a), .15),
                    new(WithAlpha(glass, a), .82), new(WithAlpha(low, a), 1)
                }, new Point(0, 0), new Point(0, 1)));
                _aeroReflection.GradientStops = new GradientStopCollection
                {
                    new(White(0), 0), new(White(0), .12),
                    new(White(_dark ? 10 : 18), .17), new(White(_dark ? 29 : 50), .21),
                    new(White(_dark ? 12 : 21), .29), new(White(0), .38),
                    new(White(0), .49), new(White(_dark ? 11 : 21), .56),
                    new(White(_dark ? 5 : 10), .63), new(White(0), .72), new(White(0), 1)
                };
                _aeroReflection.Transform = _reflectionShift;
                _shine = _aeroReflection;
                // Low-transparency Aero is intentionally denser, but complex desktop content
                // can still fight the foreground. Add only a tiny readability underlay there;
                // Medium/High/VeryHigh retain the existing baseline so the glass does not drift
                // toward Acrylic as transparency increases.
                var readabilityAlpha = MaterialTransparencyLevels.Normalize(
                    AppController.Current?.State.MaterialTransparency) switch
                {
                    MaterialTransparencyLevels.VeryLow => _dark ? (byte)22 : (byte)30,
                    MaterialTransparencyLevels.Low => _dark ? (byte)17 : (byte)24,
                    _ => _dark ? (byte)12 : (byte)18
                };
                _aeroReadabilityVeil = Frozen(new SolidColorBrush(_dark
                    ? Color.FromArgb(readabilityAlpha, 0, 0, 0)
                    : Color.FromArgb(readabilityAlpha, 255, 255, 255)));
                break;
            case PaperSkins.Pixel:
                // Pixel identity comes from geometry/icons. Keep only a light retro bias so
                // Ink/Forest/Rose/Neutral still read as their selected color family.
                var retroTarget = Mix(paper,
                    _dark ? Color.FromRgb(22, 29, 46) : Color.FromRgb(240, 235, 217),
                    _dark ? .10 : .14);
                // Pixel is opaque. Bake quiet strength into the color without
                // lowering the surface alpha; active edge capsules keep a stronger floor.
                var pixelStrength = IsEdgeActiveMaterial ? Math.Max(MaterialStrength, .70) : MaterialStrength;
                var semanticPaper = ((SolidColorBrush)Theme.PaperBrush).Color;
                var retro = Mix(semanticPaper, retroTarget, pixelStrength);
                _fill = Frozen(new SolidColorBrush(retro));
                var headerTarget = Mix(retroTarget, ((SolidColorBrush)Theme.ActiveBrush).Color, _dark ? .12 : .16);
                _header = Frozen(new SolidColorBrush(Mix(semanticPaper, headerTarget, pixelStrength)));
                break;
            case PaperSkins.TracingPaper:
                var tracing = Mix(paper, _dark ? Color.FromRgb(29, 30, 32) : Colors.White, .50);
                _fill = Gradient(0, WithAlpha(tracing, alpha), 1, WithAlpha(Mix(tracing, paper, .10), alpha));
                break;
        }
    }

    private void PaintMaterialDetails(DrawingContext dc)
    {
        if (UseLightweightMaterial && Skin == PaperSkins.Aero)
        {
            // Preview changes size every frame without rebuilding relief strips.
            return;
        }
        if (Skin == PaperSkins.Aero)
        {
            dc.DrawRectangle(_aeroReadabilityVeil, null, new Rect(RenderSize));
            var dpi = VisualTreeHelper.GetDpi(this);
            if (IsFormTransition)
            {
                _formRelief ??= new MaterialTransitionRelief(
                    MaterialRelief.Create(RenderSize, CornerRadius, BorderThickness, dpi, _dark),
                    RenderSize, CornerRadius);
                _formRelief.Draw(dc, RenderSize, CornerRadius);
                return;
            }
            var key = (RenderSize, CornerRadius, BorderThickness, dpi.DpiScaleX, dpi.DpiScaleY, Skin, _dark);
            if (_reliefKey != key)
            {
                _relief = MaterialRelief.Create(RenderSize, CornerRadius, BorderThickness, dpi, _dark);
                _reliefKey = key;
            }
            dc.DrawDrawing(_relief);
        }
        if (Skin == PaperSkins.Pixel && !IsCapsule && HeaderHeight > 0)
        {
            var dpi = VisualTreeHelper.GetDpi(this);
            var bottom = Math.Min(ActualHeight, Math.Round((HeaderHeight + BorderThickness.Top) * dpi.DpiScaleY) / dpi.DpiScaleY);
            if (bottom > 0)
            {
                dc.DrawRectangle(_header, null, new Rect(0, 0, ActualWidth, bottom));
                dc.DrawRectangle(Theme.PaperBorderBrush, null, new Rect(0, bottom, ActualWidth, 1 / dpi.DpiScaleY));
            }
        }
    }
    private byte EffectiveTransmissionAlpha(bool opaque, byte alpha) =>
        opaque || IsAuxiliary ? (byte)255 : alpha;

    private byte PreviewSwatchAlpha(string skin, byte baseAlpha) => skin switch
    {
        PaperSkins.Mica => _dark ? (byte)222 : (byte)216,
        PaperSkins.Acrylic => _dark ? (byte)176 : (byte)162,
        PaperSkins.ClearAcrylic => _dark ? (byte)118 : (byte)96,
        PaperSkins.Aero => _dark ? (byte)132 : (byte)92,
        PaperSkins.TracingPaper => _dark ? (byte)196 : (byte)184,
        _ => baseAlpha
    };

    private void PaintPreviewSwatchBackdrop(DrawingContext dc)
    {
        if (!PaperSkins.UsesNativeBackdrop(Skin))
        {
            return;
        }

        // Subtle wallpaper-like tint behind translucent swatch rows so Mica, Acrylic,
        // ClearAcrylic, TracingPaper, and Aero visibly convey their real depth and diffusion.
        var rect = new Rect(RenderSize);
        var bg = Skin switch
        {
            PaperSkins.Aero => Frozen(new LinearGradientBrush(new GradientStopCollection
            {
                new(_dark ? Color.FromRgb(42, 68, 96) : Color.FromRgb(186, 214, 240), 0),
                new(_dark ? Color.FromRgb(30, 48, 72) : Color.FromRgb(218, 232, 246), 0.55),
                new(_dark ? Color.FromRgb(48, 62, 82) : Color.FromRgb(196, 218, 238), 1)
            }, new Point(0, 0), new Point(1, 1))),
            PaperSkins.ClearAcrylic => Frozen(new LinearGradientBrush(new GradientStopCollection
            {
                new(_dark ? Color.FromRgb(48, 56, 72) : Color.FromRgb(214, 224, 240), 0),
                new(_dark ? Color.FromRgb(38, 44, 58) : Color.FromRgb(236, 240, 248), 0.5),
                new(_dark ? Color.FromRgb(54, 50, 68) : Color.FromRgb(220, 228, 242), 1)
            }, new Point(0, 0), new Point(1, 0.3))),
            PaperSkins.Acrylic => Frozen(new LinearGradientBrush(new GradientStopCollection
            {
                new(_dark ? Color.FromRgb(44, 50, 64) : Color.FromRgb(222, 229, 240), 0),
                new(_dark ? Color.FromRgb(36, 40, 50) : Color.FromRgb(238, 242, 248), 1)
            }, new Point(0, 0), new Point(1, 1))),
            PaperSkins.TracingPaper => Frozen(new LinearGradientBrush(new GradientStopCollection
            {
                new(_dark ? Color.FromRgb(44, 43, 40) : Color.FromRgb(232, 230, 225), 0),
                new(_dark ? Color.FromRgb(36, 36, 38) : Color.FromRgb(244, 243, 240), 1)
            }, new Point(0, 0), new Point(1, 0))),
            _ => Frozen(new LinearGradientBrush(new GradientStopCollection
            {
                new(_dark ? Color.FromRgb(40, 46, 58) : Color.FromRgb(228, 234, 244), 0),
                new(_dark ? Color.FromRgb(34, 38, 46) : Color.FromRgb(242, 244, 249), 1)
            }, new Point(0, 0), new Point(1, 0)))
        };
        dc.DrawGeometry(bg, null, _shape);
    }

    private static Color White(int alpha) => Color.FromArgb((byte)alpha, 255, 255, 255);
}
