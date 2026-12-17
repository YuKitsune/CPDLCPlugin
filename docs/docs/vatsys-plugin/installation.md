---
sidebar_position: 1
---

# Installation

## Prerequisites

Before installing the CPDLC Plugin, ensure you have the following:

- [vatSys](https://virtualairtrafficsystem.com/) (version 1.4.20 or later)
- .NET Framework 4.7.2 or later

Each release contains the CPDLC Plugin as an extension and as a plugin. Install only one of them. If you install both, vatSys runs the CPDLC Plugin two times.

## Installing as an extension

The [vatSys Extension Host](https://github.com/YuKitsune/vatSysToolbox/tree/main/source/VatSysExtensionHost) loads the extension. It can update the extension while vatSys runs.

1. Install the vatSys Extension Host.
2. Download `dev.eoinmotherway.cpdlc-<version>.vsext` from the [latest release on GitHub](https://github.com/YuKitsune/CPDLCPlugin/releases).
3. Put the file into your vatSys plugins directory (`Documents\vatSys Files\Profiles\<Profile Name>\Plugins`).

## Installing as a plugin

1. Download `CPDLCPlugin.<version>.zip` from the [latest release on GitHub](https://github.com/YuKitsune/CPDLCPlugin/releases).
2. Extract the zip file into your vatSys plugins directory (`Documents\vatSys Files\Profiles\<Profile Name>\Plugins\CPDLCPlugin`).
3. Run the `unblock-dlls.bat` helper script (included in the zip file) to unblock all the `.dll` files.

The extension and the zip do not include the configuration. Download the sample configuration (`CPDLC.yaml`) from the same release, and put it in the vatSys profile. See [Configuration](./configuration.md).

## Verifying Installation

1. Open vatSys.
2. If you see the `CPDLC` menu item in the vatSys menu bar, the installation was successful.

:::tip
If you do not see the `CPDLC` menu item after restarting vatSys, refer to the [Troubleshooting](#troubleshooting) section below.
:::

## Configuring Labels and Strips

The plugin provides custom label and strip items. You can place these items anywhere in your profile's `Labels.xml` and `Strips.xml` files.

See [Labels.xml.diff](https://github.com/YuKitsune/CPDLCPlugin/blob/main/Labels.xml.diff) and [Strips.xml.diff](https://github.com/YuKitsune/CPDLCPlugin/blob/main/Strips.xml.diff) for examples.

### Available Label Items

- `CPDLCPLUGIN_CPDLCSTATUS`: CPDLC connection status symbol (`.`, `-`, `+`)
- `CPDLCPLUGIN_CPDLCSTATUS_BG`: Background for CPDLC status (highlights when downlink awaiting response)
- `CPDLCPLUGIN_TEXTSTATUS`: Voice capability indicator (blank, `R`, `T`, `V`)
- `CPDLCPLUGIN_TEXTSTATUS_BG`: Background for voice capability (highlights when text message received)

:::note
vatSys requires separate items for foreground content and background color. The `_BG` items control background highlighting based on message state.
:::

### Replacing Default Items

**Highly recommended:** Replace the default `LABEL_ITEM_CPDLC` and `CPDLCStatus` items with the plugin's items to avoid confusion.

vatSys uses the Eurocat CPDLC symbols (`.`, `-`, `+`) for voice capabilities on VATSIM. The plugin repurposes these symbols for their intended CPDLC function, and provides `CPDLCPLUGIN_TEXTSTATUS` as a replacement voice capability indicator.

#### Automatic

After launching vatSys with the plugin installed, use the `CPDLC > Install label & strip items` menu option to add the custom label and strip items. Restart vatSys to apply the changes.

To revert, use `CPDLC > Uninstall label & strip items`, which restores the original files from a backup.

If your `Labels.xml` or `Strips.xml` files have been customised, the automatic installer will fail. Apply the changes manually using the sections below.

:::note
When bundling the plugin in a vatSys profile, you can hide the install and uninstall menu items by setting `ShowInstallationMenuItems` to `false` in `CPDLC.yaml`.
:::

#### Manual

**Labels.xml:** Replace `LABEL_ITEM_CPDLC` with:

```xml
<!-- CPDLC Plugin: CPDLC Status -->
<Item Type="CPDLCPLUGIN_CPDLCSTATUS" />
<Item Type="CPDLCPLUGIN_CPDLCSTATUS_BG" BackgroundColour="Custom" />

<!-- CPDLC Plugin: Text Status -->
<Item Type="CPDLCPLUGIN_TEXTSTATUS" />
<Item Type="CPDLCPLUGIN_TEXTSTATUS_BG" BackgroundColour="Custom" />
```

**Strips.xml:** Replace `CPDLCStatus` with:

```xml
<!-- CPDLC Plugin: CPDLC Status -->
<StripItem Type="CPDLCPLUGIN_CPDLCSTATUS" MinLength="1" />

<!-- CPDLC Plugin: Text Status -->
<StripItem Type="CPDLCPLUGIN_TEXTSTATUS" />
```

## Troubleshooting

### CPDLC menu item not appearing

If the CPDLC menu item does not appear, it's likely that the `.dll` files for the plugin have been blocked by Windows.
This is a security feature in Windows that blocks files downloaded from the internet to protect your computer from potentially harmful software.

1. Locate the `unblock-dlls.bat` file (included in the `CPDLCPlugin.zip` file).
2. Ensure the file is located in the same folder as the `.dll` files, or in one of the folders above it.
3. Run the script by double-clicking it. You will be shown a list of all the `.dll` files the script will unblock. Press `Y` to continue, or `N` to exit.
4. Restart vatSys once the script has completed.

This script will search for any `.dll` files in the current folder or sub-folders and ensure they are unblocked.

### DPI Awareness

If you are using a high-resolution display (4K monitor, high-DPI laptop screen, etc.) and experience graphical issues after launching vatSys, you may need to run the `dpiawarefix.bat` script.

1. Locate the `dpiawarefix.bat` file (included in the `CPDLCPlugin.zip` file).
2. Run the script by double-clicking it.
3. Restart vatSys.

This script adjusts Windows DPI settings for vatSys, making it compatible with high-resolution displays.
