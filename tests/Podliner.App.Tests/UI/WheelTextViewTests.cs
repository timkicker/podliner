using System.Linq;
using System.Text.RegularExpressions;
using FluentAssertions;
using Podliner.App.UI;
using Podliner.App.UI.Controls;
using Terminal.Gui;
using Xunit;

namespace Podliner.App.Tests.UI;

// The wheel fix from #42 only covered the log window. The details pane, the
// help browser and the sync help are wrapped text views with the same
// overscroll.
[Collection(TuiCollection.Name)]
public sealed class WheelTextViewTests
{
    static void Wheel(TextView tv, MouseFlags flags, int times)
    {
        for (int i = 0; i < times; i++)
            tv.MouseEvent(new MouseEvent { Flags = flags, X = 1, Y = 1, View = tv });
    }

    static string LongText() =>
        string.Join("\n", Enumerable.Range(0, 60).Select(i =>
            $"para-{i} " + string.Concat(Enumerable.Repeat("word ", 20))));

    // Text goes in after the first layout, as in the app, so word wrap
    // knows the width.
    static Dialog Show(TuiHarness h, TextView tv)
    {
        var dlg = new Dialog("t", 44, 14);
        tv.X = 0; tv.Y = 0; tv.Width = Dim.Fill(); tv.Height = Dim.Fill();
        tv.ReadOnly = true; tv.WordWrap = true;
        dlg.Add(tv);
        h.Render(dlg);
        tv.Text = LongText();
        h.Render(dlg);
        return dlg;
    }

    [Fact]
    public void Wheel_down_on_wrapped_text_stops_at_the_last_line()
    {
        using var h = new TuiHarness(80, 25);
        var tv = new WheelTextView();
        var top = Show(h, tv);

        Wheel(tv, MouseFlags.WheeledDown, 2000);
        h.Render(top);

        tv.Lines.Should().BeGreaterThan(60, "the paragraphs are wrapped");
        tv.TopRow.Should().Be(tv.Lines - tv.Frame.Height, "the view stays full:\n" + h.Screen());
        h.ScreenContains("para-59").Should().BeTrue(h.Screen());
    }

    [Fact]
    public void Wheel_up_still_scrolls_back()
    {
        using var h = new TuiHarness(80, 25);
        var tv = new WheelTextView();
        var top = Show(h, tv);

        Wheel(tv, MouseFlags.WheeledDown, 2000);
        var bottom = tv.TopRow;
        Wheel(tv, MouseFlags.WheeledUp, 5);

        tv.TopRow.Should().Be(bottom - 5);
    }

    [Fact]
    public void Plain_text_view_overscrolls_so_the_fix_is_needed()
    {
        using var h = new TuiHarness(80, 25);
        var tv = new TextView();
        var top = Show(h, tv);

        Wheel(tv, MouseFlags.WheeledDown, 2000);

        tv.TopRow.Should().BeGreaterThan(tv.Lines - tv.Frame.Height);
    }

    [Fact]
    public void Episode_details_use_the_bounded_view()
    {
        new UiEpisodesPane().Details.Should().BeOfType<WheelTextView>();
    }

    [Fact]
    public void No_scrolling_text_view_is_built_from_the_plain_class()
    {
        var dir = new System.IO.DirectoryInfo(System.AppContext.BaseDirectory);
        while (dir != null && !System.IO.Directory.Exists(System.IO.Path.Combine(dir.FullName, "Podliner.App", "UI")))
            dir = dir.Parent;
        dir.Should().NotBeNull();

        var offenders = System.IO.Directory
            .GetFiles(System.IO.Path.Combine(dir!.FullName, "Podliner.App"), "*.cs", System.IO.SearchOption.AllDirectories)
            .Where(f => !f.Contains($"{System.IO.Path.DirectorySeparatorChar}obj{System.IO.Path.DirectorySeparatorChar}"))
            .Where(f => Regex.IsMatch(System.IO.File.ReadAllText(f), @"new\s+TextView\b"))
            .ToList();

        offenders.Should().BeEmpty("use WheelTextView so the wheel stops at the last line");
    }
}
