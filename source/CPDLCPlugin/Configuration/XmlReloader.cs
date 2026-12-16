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

        // The strip panel calculates the item positions again only when it gets a new list of strips.
        // StripWindow.Process gives it a new list.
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
}
