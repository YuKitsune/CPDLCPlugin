using System.Windows.Media;
using CPDLCPlugin.Extensions;
using vatsys;

namespace CPDLCPlugin;

// The CPDLC colours that the vatSys profile does not have.
// For the colours in the profile, use VatSysColours or the VatSysColour markup extension.
// Also the font sizes of the vatSys menus that the toolbox does not have.
public static class Theme
{
    public static SolidColorBrush CPDLCSelectedDownlinkBackgroundColor { get; set; } = CreateColor(255, 220, 220, 220);
    public static SolidColorBrush CPDLCClosedColor { get; set; } = CreateColor(255, 000, 000, 000);
    public static SolidColorBrush CPDLCControllerLateColor { get; set; } = CreateColor(255, 170, 255, 170);
    public static SolidColorBrush CPDLCPilotLateColor { get; set; } = CreateColor(255, 000, 255 ,255);
    public static SolidColorBrush CPDLCUrgentColor { get; set; } = CreateColor(255, 209, 046, 046);
    public static SolidColorBrush CPDLCFailedColor { get; set; } = CreateColor(255, 255, 255, 0);

    public static SolidColorBrush CPDLCUnableDownlinkColor { get; set; } = CreateColor(255, 230, 127, 127);
    public static SolidColorBrush CPDLCSuspendedColor { get; set; } = CreateColor(255, 255, 255, 255);

    public static SolidColorBrush SelectedUtilityColor { get; set; } = CreateColor(255, 0, 255, 255);

    // The font size of the list in the vatSys CFL menu, in pixels.
    // vatSys sets this font in the CFL menu (15.75 points), and not in MMI. Thus, the value is a copy.
    public static double MenuListFontSize { get; } = 21;

    // The font size of the buttons below the list in the vatSys CFL menu, in pixels
    public static double MenuButtonFontSize { get; } = MMI.eurofont_sml.Size;

    static SolidColorBrush CreateColor(int alpha, int red, int green, int blue)
    {
        return new SolidColorBrush(System.Drawing.Color.FromArgb(alpha, red, green, blue).ToWindowsColor());
    }
}
