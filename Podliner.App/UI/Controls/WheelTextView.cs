using Terminal.Gui;

namespace Podliner.App.UI.Controls;

// Terminal.Gui's TextView lets the mouse wheel scroll until only the last
// line is left at the top, so long text runs into a blank view (#42). Keys
// were fine. Keep the wheel inside the text.
internal sealed class WheelTextView : TextView
{
    public override bool MouseEvent(MouseEvent ev)
    {
        var handled = base.MouseEvent(ev);
        if (ev.Flags.HasFlag(MouseFlags.WheeledDown))
        {
            var last = Math.Max(0, Lines - Math.Max(1, Frame.Height));
            if (TopRow > last)
            {
                TopRow = last;
                SetNeedsDisplay();
            }
        }
        return handled;
    }
}
