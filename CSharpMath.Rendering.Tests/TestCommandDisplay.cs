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
  }
}