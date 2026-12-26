using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Xunit;

namespace CSharpMath.Rendering.Tests {
  using BackEnd;
  using CSharpMath.Atom;
  using global::SkiaSharp;
  public class TestCommandDisplay {
    public TestCommandDisplay() =>
      typefaces = Fonts.GlobalTypefaces.ToArray();
    readonly Typography.OpenFont.Typeface[] typefaces;

    [Theory]
    [InlineData(LineStyle.Display)]
    [InlineData(LineStyle.Text)]
    [InlineData(LineStyle.Script)]
    [InlineData(LineStyle.ScriptScript)]
    public void BracketAliasesMatchLiteralMetricsAndPixels(LineStyle style) {
      var painter = new SkiaSharp.MathPainter { FontSize = 32, LineStyle = style };
      (System.Drawing.RectangleF bounds, SKColor[] pixels) Render(string latex) {
        painter.LaTeX = latex;
        Assert.Null(painter.ErrorMessage);
        using var bitmap = new SKBitmap(256, 128);
        using var canvas = new SKCanvas(bitmap);
        canvas.Clear(SKColors.Transparent);
        painter.Draw(canvas);
        Assert.Contains(bitmap.Pixels, pixel => pixel.Alpha != 0);
        return (painter.Measure(), bitmap.Pixels);
      }
      foreach (var (literal, alias) in new[] {
        ("[x", @"\lbrack x"), ("x]", @"x\rbrack"),
        (@"\left[\frac{1}{2}\right]", @"\left\lbrack\frac{1}{2}\right\rbrack")
      }) {
        var expected = Render(literal);
        var actual = Render(alias);
        Assert.Equal(expected.bounds, actual.bounds);
        Assert.Equal(expected.pixels, actual.pixels);
      }
    }

    public static IEnumerable<object[]> AllCommandValues =>
      Atom.LaTeXSettings.CommandSymbols.SecondToFirst.Keys
      .SelectMany(v => v.Nucleus.EnumerateRunes())
      .Distinct()
      .OrderBy(r => r.Value)
      .Select(rune => new object[] { rune });
    [Theory]
    [MemberData(nameof(AllCommandValues))]
    public void CommandsAreDisplayable(Rune ch) =>
      Assert.Contains(typefaces, font => font.GetGlyphIndex(ch.Value) != 0);
  }
}