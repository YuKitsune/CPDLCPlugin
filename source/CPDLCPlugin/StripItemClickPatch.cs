using System.Collections;
using System.Reflection;
using System.Windows.Forms;
using HarmonyLib;
using vatsys;
using vatsys.Plugin;
using VatSysExtensions.Core;

namespace CPDLCPlugin;

/// <summary>
/// Sends mouse clicks on custom strip items to <see cref="CustomStripItem.OnMouseClick"/>.
/// The ASD calls <see cref="CustomLabelItem.OnMouseClick"/> for custom label items, but the strip panel
/// (vatsys.StripPanelDX) never calls the handler of a custom strip item: it does not keep the custom item in the
/// clickspot, and it does nothing for <see cref="MMI.ClickspotTypes.Label_Custom_Item"/>.
/// These patches keep the custom item in the clickspot when the strip panel paints the item, and call its handler
/// when the strip panel gets a click on it.
/// </summary>
public static class StripItemClickPatch
{
    const string HarmonyId = "CPDLCPlugin.StripItemClick";

    static IErrorWindow? _errorWindow;

    static FieldInfo _clickspotsField = null!;
    static FieldInfo _depressedClickspotField = null!;
    static FieldInfo _clickspotAreaField = null!;
    static FieldInfo _clickspotIdField = null!;
    static FieldInfo _clickspotCustomStripItemField = null!;
    static FieldInfo _clickspotTypeMouseLeftField = null!;
    static FieldInfo _clickspotTypeMouseMiddleField = null!;
    static FieldInfo _clickspotTypeMouseRightField = null!;
    static PropertyInfo _stripSourceTrack = null!;
    static MethodInfo _areaContains = null!;
    static ConstructorInfo _clickEventArgsConstructor = null!;

    // The custom item that Plugins.GetCustomStripItem returned while StripPanelDX.PaintStripItem runs.
    // The strip panels paint on the UI thread.
    [ThreadStatic]
    static CustomStripItem? _customItemBeingPainted;

    [ThreadStatic]
    static bool _paintingStripItem;

    public static void Apply(IErrorWindow errorWindow)
    {
        _errorWindow = errorWindow;

        var panelType = AccessTools.TypeByName("vatsys.StripPanelDX")
            ?? throw new TypeLoadException("Cannot find the vatSys type vatsys.StripPanelDX");
        var clickspotType = AccessTools.TypeByName("vatsys.Clickspot")
            ?? throw new TypeLoadException("Cannot find the vatSys type vatsys.Clickspot");

        var stripType = AccessTools.TypeByName("vatsys.Strip")
            ?? throw new TypeLoadException("Cannot find the vatSys type vatsys.Strip");
        _stripSourceTrack = AccessTools.Property(stripType, "SourceTrack")
            ?? throw new MissingMemberException("Cannot find the vatSys property vatsys.Strip.SourceTrack");

        _clickspotsField = RequireField(panelType, "clickspots");
        _depressedClickspotField = RequireField(panelType, "depressedClickspot");
        _clickspotAreaField = RequireField(clickspotType, "Area");
        _clickspotIdField = RequireField(clickspotType, "Id");
        _clickspotCustomStripItemField = RequireField(clickspotType, "CustomStripItem");
        _clickspotTypeMouseLeftField = RequireField(clickspotType, "TypeMouseLeft");
        _clickspotTypeMouseMiddleField = RequireField(clickspotType, "TypeMouseMiddle");
        _clickspotTypeMouseRightField = RequireField(clickspotType, "TypeMouseRight");

        _areaContains = AccessTools.Method(_clickspotAreaField.FieldType, "Contains", [typeof(float), typeof(float)])
            ?? throw new MissingMethodException($"Cannot find the method {_clickspotAreaField.FieldType}.Contains(float, float)");

        _clickEventArgsConstructor = AccessTools.Constructor(
                typeof(CustomLabelItemMouseClickEventArgs),
                [typeof(CustomLabelItemMouseButton), typeof(MMI.ClickspotTypes), typeof(CustomLabelItem), typeof(Track)])
            ?? throw new MissingMethodException("Cannot find the constructor of vatsys.Plugin.CustomLabelItemMouseClickEventArgs");

        var harmony = new Harmony(HarmonyId);
        try
        {
            harmony.Patch(
                AccessTools.Method("vatsys.Plugin.Plugins:GetCustomStripItem")
                    ?? throw new MissingMethodException("Cannot find the vatSys method vatsys.Plugin.Plugins.GetCustomStripItem"),
                postfix: new HarmonyMethod(typeof(StripItemClickPatch), nameof(GetCustomStripItemPostfix)));
            harmony.Patch(
                RequireMethod(panelType, "PaintStripItem"),
                prefix: new HarmonyMethod(typeof(StripItemClickPatch), nameof(PaintStripItemPrefix)),
                finalizer: new HarmonyMethod(typeof(StripItemClickPatch), nameof(PaintStripItemFinalizer)));
            harmony.Patch(
                RequireMethod(panelType, "OnMouseUp"),
                prefix: new HarmonyMethod(typeof(StripItemClickPatch), nameof(OnMouseUpPrefix)));
        }
        catch
        {
            harmony.UnpatchAll(HarmonyId);
            throw;
        }
    }

    public static void Remove()
    {
        new Harmony(HarmonyId).UnpatchAll(HarmonyId);
        _errorWindow = null;
    }

    static void GetCustomStripItemPostfix(CustomStripItem __result)
    {
        if (_paintingStripItem)
            _customItemBeingPainted = __result;
    }

    static void PaintStripItemPrefix(object __instance, out int __state)
    {
        __state = ((IList)_clickspotsField.GetValue(__instance)).Count;
        _customItemBeingPainted = null;
        _paintingStripItem = true;
    }

    // A finalizer runs also when PaintStripItem throws, so the flag is always cleared
    static Exception? PaintStripItemFinalizer(Exception? __exception, object __instance, object strip, int __state)
    {
        _paintingStripItem = false;
        var customItem = _customItemBeingPainted;
        _customItemBeingPainted = null;

        if (__exception is not null || customItem?.OnMouseClick is null)
            return __exception;

        try
        {
            // PaintStripItem adds at most one clickspot: the one for this item
            var clickspots = (IList)_clickspotsField.GetValue(__instance);
            if (clickspots.Count == __state + 1)
            {
                var clickspot = clickspots[__state];
                if (ReferenceEquals(_clickspotIdField.GetValue(clickspot), strip))
                    _clickspotCustomStripItemField.SetValue(clickspot, customItem);
            }
        }
        catch (Exception ex)
        {
            _errorWindow?.Show($"Cannot set up the click on a custom strip item: {ex.Message}");
        }

        return null;
    }

    static bool OnMouseUpPrefix(Control __instance, MouseEventArgs e)
    {
        try
        {
            CustomLabelItemMouseButton button;
            FieldInfo typeField;
            switch (e.Button)
            {
                case MouseButtons.Left:
                    button = CustomLabelItemMouseButton.Left;
                    typeField = _clickspotTypeMouseLeftField;
                    break;
                case MouseButtons.Middle:
                    button = CustomLabelItemMouseButton.Middle;
                    typeField = _clickspotTypeMouseMiddleField;
                    break;
                case MouseButtons.Right:
                    button = CustomLabelItemMouseButton.Right;
                    typeField = _clickspotTypeMouseRightField;
                    break;
                default:
                    return true;
            }

            // Find the clickspot the same way StripPanelDX.OnMouseUp does: the first one that contains the cursor
            object? clickspot = null;
            foreach (var candidate in (IList)_clickspotsField.GetValue(__instance))
            {
                var area = _clickspotAreaField.GetValue(candidate);
                if ((bool)_areaContains.Invoke(area, [(float)e.X, (float)e.Y]))
                {
                    clickspot = candidate;
                    break;
                }
            }

            if (clickspot is null)
                return true;

            var customItem = (CustomStripItem?)_clickspotCustomStripItemField.GetValue(clickspot);
            if (customItem?.OnMouseClick is null)
                return true;

            // The strip panel puts the vatsys.Strip in the clickspot Id
            var strip = _clickspotIdField.GetValue(clickspot);
            var track = strip is null ? null : (Track?)_stripSourceTrack.GetValue(strip);
            var clickspotType = (MMI.ClickspotTypes)typeField.GetValue(clickspot);
            var args = (CustomLabelItemMouseClickEventArgs)_clickEventArgsConstructor.Invoke(
                [button, clickspotType, null, track]);

            customItem.OnMouseClick(args);
            if (!args.Handled)
                return true;

            // The handler used the click. Do what StripPanelDX.OnMouseUp does before it handles a click.
            _depressedClickspotField.SetValue(__instance, Activator.CreateInstance(_depressedClickspotField.FieldType));
            __instance.Invalidate();
            return false;
        }
        catch (Exception ex)
        {
            _errorWindow?.Show($"Cannot handle the click on a custom strip item: {ex.Message}");
            return true;
        }
    }

    static FieldInfo RequireField(Type type, string name) =>
        AccessTools.Field(type, name)
        ?? throw new MissingFieldException($"Cannot find the vatSys field {type.FullName}.{name}");

    static MethodInfo RequireMethod(Type type, string name) =>
        AccessTools.Method(type, name)
        ?? throw new MissingMethodException($"Cannot find the vatSys method {type.FullName}.{name}");
}
