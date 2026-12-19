using System.Collections;
using System.Windows.Forms;
using HarmonyLib;
using vatsys;

namespace CPDLCPlugin.Configuration;

/// <summary>
/// Loads Labels.xml and Strips.xml again while vatSys runs.
/// vatSys loads these files only one time, before it loads the plugins.
/// Call this method on the UI thread.
/// </summary>
public static class XmlReloader
{
    public static void Reload()
    {
        ReloadLabels();
        ReloadStripLayouts();
    }

    static void ReloadLabels()
    {
        var labelsType = AccessTools.TypeByName("vatsys.Labels")
            ?? throw new TypeLoadException("Cannot find the vatSys type vatsys.Labels");
        var containersField = AccessTools.Field(labelsType, "LabelContainers")
            ?? throw new MissingFieldException("Cannot find the vatSys field vatsys.Labels.LabelContainers");
        var loadLabels = AccessTools.Method(labelsType, "LoadLabels")
            ?? throw new MissingMethodException("Cannot find the vatSys method vatsys.Labels.LoadLabels");

        var oldContainers = (IList)containersField.GetValue(null);

        // LoadLabels adds to the list and does not clear it, so we need to empty it ourselves.
        containersField.SetValue(null, Activator.CreateInstance(oldContainers.GetType()));
        try
        {
            loadLabels.Invoke(null, null);
        }
        catch
        {
            containersField.SetValue(null, oldContainers);
            throw;
        }
    }

    static void ReloadStripLayouts()
    {
        var instanceField = AccessTools.Field(typeof(StripLayouts), "instance")
            ?? throw new MissingFieldException("Cannot find the vatSys field vatsys.StripLayouts.instance");

        // StripLayouts.Load() replaces the instance field, but the strip panels keep references to the old layouts.
        // Load the new layouts, then put the old instance back and copy the new layouts into it.
        var oldInstance = instanceField.GetValue(null);
        instanceField.SetValue(null, null);

        StripLayouts reloaded;
        try
        {
            StripLayouts.Load();
            reloaded = (StripLayouts)instanceField.GetValue(null);
        }
        finally
        {
            instanceField.SetValue(null, oldInstance);
        }

        foreach (var layout in reloaded.Layouts)
        {
            var existing = StripLayouts.GetLayout(layout.Name);
            if (existing is null)
                continue;

            existing.ArrowType = layout.ArrowType;

            // Set the colours before the sections, because the sections setter uses the colours
            existing.Colours = layout.Colours;
            existing.StripLayoutSections = layout.StripLayoutSections;
        }

        RefreshStripPanels();

        // StripWindow.Process gives each panel its strips again, which calculates the panel height again
        // from the new item positions.
        var stripWindowType = AccessTools.TypeByName("vatsys.StripWindow")
            ?? throw new TypeLoadException("Cannot find the vatSys type vatsys.StripWindow");
        var process = AccessTools.Method(stripWindowType, "Process")
            ?? throw new MissingMethodException("Cannot find the vatSys method vatsys.StripWindow.Process");

        var stripWindows = Application.OpenForms
            .Cast<Form>()
            .Where(stripWindowType.IsInstanceOfType)
            .ToList();

        foreach (var stripWindow in stripWindows)
        {
            process.Invoke(stripWindow, null);
        }
    }

    /// <summary>
    /// StripPanelDX keeps the position of each strip item in a dictionary keyed by the item's Id, and draws the
    /// static part of each layout to a cached bitmap. It builds both only when it creates its Direct2D device
    /// resources. The new sections and items have new Ids, so the panel finds no positions for them and draws
    /// blank strips. Calculate the positions again now, and remove the device resources so that the next paint
    /// draws the bitmap again.
    /// </summary>
    static void RefreshStripPanels()
    {
        var panelType = AccessTools.TypeByName("vatsys.StripPanelDX")
            ?? throw new TypeLoadException("Cannot find the vatSys type vatsys.StripPanelDX");
        var doLayouts = AccessTools.Method(panelType, "DoLayouts")
            ?? throw new MissingMethodException("Cannot find the vatSys method vatsys.StripPanelDX.DoLayouts");
        var destroyDeviceResources = AccessTools.Method(panelType, "DestroyDeviceResources")
            ?? throw new MissingMethodException("Cannot find the vatSys method vatsys.StripPanelDX.DestroyDeviceResources");
        var dcField = AccessTools.Field(panelType, "dc")
            ?? throw new MissingFieldException("Cannot find the vatSys field vatsys.StripPanelDX.dc");
        var bitTargetField = AccessTools.Field(panelType, "bitTarget")
            ?? throw new MissingFieldException("Cannot find the vatSys field vatsys.StripPanelDX.bitTarget");

        var panels = Application.OpenForms
            .Cast<Form>()
            .SelectMany(form => FindControls(form, panelType))
            .ToList();

        foreach (var panel in panels)
        {
            doLayouts.Invoke(panel, null);

            // DestroyDeviceResources does not dispose the bitmap target or set dc to null.
            // CreateDeviceResources runs again (and draws the bitmap again) only when dc is null.
            destroyDeviceResources.Invoke(panel, null);
            (bitTargetField.GetValue(panel) as IDisposable)?.Dispose();
            bitTargetField.SetValue(panel, null);
            dcField.SetValue(panel, null);

            panel.Invalidate();
        }
    }

    static IEnumerable<Control> FindControls(Control control, Type type)
    {
        foreach (Control child in control.Controls)
        {
            if (type.IsInstanceOfType(child))
                yield return child;

            foreach (var nested in FindControls(child, type))
                yield return nested;
        }
    }
}
