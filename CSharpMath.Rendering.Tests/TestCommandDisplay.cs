using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using CSharpMath.Atom;
using CSharpMath.Display;
using CSharpMath.Display.Displays;
using CSharpMath.Display.FrontEnd;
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
    public void UdotsRisesWhenTheFirstFaceLacksTheGlyph(LineStyle style) {
      var missing = typefaces.First(face => face.GetGlyphIndex(0x22F0) == 0);
      var painter = new SkiaSharp.MathPainter {
        LaTeX = @"\udots", LineStyle = style, FontSize = 64, LocalTypefaces = new[] { missing }
      };
      Assert.Null(painter.ErrorMessage);
      using var bitmap = new SKBitmap(128, 128);
      using var canvas = new SKCanvas(bitmap);
      canvas.Clear(SKColors.Transparent);
      painter.Draw(canvas);
      // Image coordinates increase downwards, so the right dot must be higher.
      var ink = Enumerable.Range(0, bitmap.Width * bitmap.Height)
        .Select(i => (x: i % bitmap.Width, y: i / bitmap.Width))
        .Where(p => bitmap.GetPixel(p.x, p.y).Alpha > 128).ToArray();
      Assert.NotEmpty(ink);
      var center = ink.Average(p => p.x);
      Assert.True(ink.Where(p => p.x < center).Average(p => p.y) >
        ink.Where(p => p.x > center).Average(p => p.y));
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

    [Fact]
    public void NotProportionalToOverlaysProportionalTo() {
      var fonts = new Fonts(Array.Empty<Typography.OpenFont.Typeface>(), 20);
      var negatedLine = Assert.Single(ParseLine(@"\not\propto", fonts).Displays);
      var baseLine = Assert.Single(ParseLine(@"\propto", fonts).Displays);
      Assert.IsType<TextLineDisplay<Fonts, Glyph>>(negatedLine);
      Assert.IsType<TextLineDisplay<Fonts, Glyph>>(baseLine);
      var negatedTextLine = (TextLineDisplay<Fonts, Glyph>)negatedLine;
      var baseTextLine = (TextLineDisplay<Fonts, Glyph>)baseLine;
      var negatedRun = Assert.Single(negatedTextLine.Runs);
      Assert.Single(baseTextLine.Runs);
      Assert.Equal(2, negatedRun.Run.Length);

      var expectedBase = GlyphFinder.Instance.Lookup(fonts, 0x221D);
      var expectedOverlay = GlyphFinder.Instance.Lookup(fonts, 0x0338);
      Assert.Equal(expectedBase.Info.GlyphIndex, negatedRun.Run.GlyphInfos[0].Glyph.Info.GlyphIndex);
      Assert.Same(expectedBase.Typeface, negatedRun.Run.GlyphInfos[0].Glyph.Typeface);
      Assert.Equal(expectedOverlay.Info.GlyphIndex, negatedRun.Run.GlyphInfos[1].Glyph.Info.GlyphIndex);
      Assert.Same(expectedOverlay.Typeface, negatedRun.Run.GlyphInfos[1].Glyph.Typeface);

      var advances = GlyphBoundsProvider.Instance.GetAdvancesForGlyphs(
        fonts, negatedRun.Run.Glyphs, negatedRun.Run.Length).Advances.ToArray();
      Assert.Equal(0, advances[1]);
      Assert.Equal(baseTextLine.Width, negatedTextLine.Width);

      var bounds = GlyphBoundsProvider.Instance.GetBoundingRectsForGlyphs(
        fonts, negatedRun.Run.Glyphs, negatedRun.Run.Length).ToArray();
      var baseInk = bounds[0];
      var overlayInk = bounds[1];
      overlayInk.Offset(advances[0], 0);
      Assert.True(overlayInk.IntersectsWith(baseInk));
    }

    static ListDisplay<Fonts, Glyph> ParseLine(string latex, Fonts fonts) {
      var result = Atom.LaTeXParser.MathListFromLaTeX(latex);
      Assert.Null(result.Error);
      return Assert.IsType<ListDisplay<Fonts, Glyph>>(
        Typesetter.CreateLine(result.Match(list => list, _ => throw new InvalidOperationException()),
          fonts, TypesettingContext.Instance, LineStyle.Display));
    }
  }
}
