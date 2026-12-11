# Configuration

The plugin is configured via `CPDLC.yaml` in the plugin directory. The keys are the same as the setting names on this page, for example `ServerEndpoint`. You can add comments to the file with `#`.

The plugin also adds items to the `Labels.xml` and `Strips.xml` files of the profile. See [Labels and Strips](#labels-and-strips).

For the FANS 1/A message elements, see the [message set reference](MESSAGE-SET.md).

## Connection Settings

### ServerEndpoint

URL of the CPDLC server WebSocket endpoint.

**Example:**
```yaml
ServerEndpoint: "http://localhost:5261/hubs/controller"
```

### AutoConnect

When `true`, the plugin connects to the CPDLC server when vatSys connects to VATSIM. It uses the first station in `Stations`. The plugin must be authenticated (see [Connecting to the CPDLC Server](README.md#connecting-to-the-cpdlc-server)). Default: `false`.

**Example:**
```yaml
AutoConnect: true
```

### Stations

List of station identifiers this controller position will use. The plugin will connect to the server using these callsigns.

**Example:**
```yaml
Stations: [YZZZ, YXXX]
```

## Logging

### LogLevel

Controls the verbosity of plugin logs. Valid values: `Verbose`, `Debug`, `Information`, `Warning`, `Error`.

**Example:**
```yaml
LogLevel: Verbose
```

## Message Display

### MaxCurrentMessages

Maximum number of current (active) messages to display per aircraft.

**Example:**
```yaml
MaxCurrentMessages: 50
```

### MaxArchivedMessages

Maximum number of archived messages to display per aircraft.

**Example:**
```yaml
MaxArchivedMessages: 50
```

### MaxDisplayMessageLength

Maximum character length for messages shown in the label items. Messages exceeding this length will be truncated with "...".

**Example:**
```yaml
MaxDisplayMessageLength: 40
```

### MaxExtendedMessageLength

Maximum character length for messages shown in the extended message view. Messages exceeding this length will be truncated with "...".

**Example:**
```yaml
MaxExtendedMessageLength: 80
```

## Next Data Authority

### AtsuCodes

Maps ATSU/CPDLC logon codes to the vatSys sector names they cover. The plugin uses this to determine the Next Data Authority (NDA) for each tracked aircraft by walking the FDR route and finding the first sector that belongs to a different ATSU.

Each entry has an `AtsuCode` (the code aircraft logon to) and a `Sectors` array of sector names from the vatSys `Sectors.xml` file.

When calculating the NDA, the plugin walks the sector hierarchy from most-specific to least-specific (subsector to parent to grandparent). For each level it collects ATSU code candidates, then selects the first candidate that is currently connected to the ACARS network. This allows FIRs that use individual Hoppie logon codes per controller position to be mapped at the subsector level.

**Example (FIR using a single logon code):**
```yaml
AtsuCodes:
  - AtsuCode: YBBB
    Sectors: [ARL, INL, KPL, TSN]
  - AtsuCode: YMMM
    Sectors: [GUN, BLA, IND]
```

**Example (FIR using per-position logon codes):**
```yaml
AtsuCodes:
  - AtsuCode: WIIF
    Sectors: [WIIF]
  - AtsuCode: WIIFSG
    Sectors: [WIIFSG, WIIFBD]
  - AtsuCode: WIIFMN
    Sectors: [WIIFMN, WIIFIS]
```

In the per-position example, an aircraft entering `WIIFBD` airspace will have `WIIFSG` set as its NDA if that controller is online, falling back to `WIIF` if not.

If a sector appears in more than one entry, the NDA calculation will produce an error for that aircraft. If a sector does not appear in any entry, it is treated as outside CPDLC coverage and skipped.

### NdaRecalculationIntervalMinutes

How often (in minutes) the plugin recalculates the NDA for all tracked aircraft in the background. The NDA is also recalculated on every FDR update, so this is a catch-all interval.

Default: `1`

**Example:**
```yaml
NdaRecalculationIntervalMinutes: 1
```

### ShowInstallationMenuItems

Controls whether the `Install label items` and `Uninstall label items` entries appear under the `CPDLC` menu. Set to `false` when shipping the plugin with pre-modified profiles to prevent controllers from accidentally reverting the changes.

Default: `true`

**Example:**
```yaml
ShowInstallationMenuItems: false
```

### ADSCTrackExtrapolationThreshold

The minimum time (in seconds) that an ADS-C track shows the reported position with the `ADSC` symbol. After this time, the next flight plan extrapolation moves the track along its route, and the track uses the `ADSCExtrapolated` symbol.

Default: `10`

**Example:**
```yaml
ADSCTrackExtrapolationThreshold: 10
```

## Flagged Downlinks

### FlaggedElementIds

The FANS 1/A downlink elements that are "flagged". See the [message set](MESSAGE-SET.md#downlink-elements) for the IDs. The Current Messages window shows `!` next to a downlink that has one of these elements. If the downlink also has a free text element, the window shows `P` in place of `!`.

Default: none

**Example:**
```yaml
FlaggedElementIds:
  - DM29  # CLIMBING TO [altitude]
  - DM30  # DESCENDING TO [altitude]
  - DM80  # DEVIATING [distance offset] [direction] OF ROUTE
```

## Uplink Messages

`UplinkMessages` sets the uplink elements that the controller can select in the editor. The plugin contains the full FANS 1/A uplink message set (UM0 to UM182), so the configuration only refers to the elements. The text, the parameters, the response type and the alert of each element come from the message set. You cannot change them. See the [message set](MESSAGE-SET.md) for all the elements.

### Element references

Each reference has:

- `Element`: The FANS 1/A uplink element, for example `UM20`.
- `DefaultParameters` (optional): Values for the parameters of the element. The key is the name of the parameter.

The name of a parameter is the name of its type, in camel case, for example `altitude`, `position` or `freeText`. If a type occurs more than one time in an element, the names have a number, for example `altitude1` and `altitude2`.

**Example:**
```yaml
- Element: UM169  # [free text]
  DefaultParameters:
    freeText: "REQUEST RECEIVED, RESPONSE WILL BE VIA VOICE"
```

#### Parameter Types

See [Parameter Types](MESSAGE-SET.md#parameter-types) for the parameter types and their names.

### QuickAccessMessages

The element references that show in the quick access panel.

**Example:**
```yaml
QuickAccessMessages:
  - Element: UM147  # REQUEST POSITION REPORT
  - Element: UM20   # CLIMB TO AND MAINTAIN [altitude]
```

### Groups

The message groups in the editor. Each group has:

- `Name`: Group label shown in the UI
- `Messages`: The element references in the group

**Example:**
```yaml
Groups:
  - Name: LEVEL
    Messages:
      - Element: UM19  # MAINTAIN [altitude]
      - Element: UM20  # CLIMB TO AND MAINTAIN [altitude]
      - Element: UM23  # DESCEND TO AND MAINTAIN [altitude]
```

## Complete Example

```yaml
ServerEndpoint: "http://localhost:5261/hubs/controller"
AutoConnect: false
Stations: [YZZZ, YXXX]
LogLevel: Verbose
MaxCurrentMessages: 50
MaxArchivedMessages: 50
MaxDisplayMessageLength: 40
MaxExtendedMessageLength: 80
FlaggedElementIds: [DM29, DM30, DM80]
AtsuCodes:
  - AtsuCode: YBBB
    Sectors: [ARL, INL, KPL, TSN]
  - AtsuCode: YMMM
    Sectors: [GUN, BLA, IND]
NdaRecalculationIntervalMinutes: 1
ADSCTrackExtrapolationThreshold: 10
UplinkMessages:
  QuickAccessMessages:
    - Element: UM20  # CLIMB TO AND MAINTAIN [altitude]
  Groups:
    - Name: LEVEL
      Messages:
        - Element: UM20  # CLIMB TO AND MAINTAIN [altitude]
```

## Labels and Strips

The plugin provides custom label and strip items. You can place these items anywhere in the `Labels.xml` and `Strips.xml` files of your profile.

See [Labels.xml.diff](../../Labels.xml.diff) and [Strips.xml.diff](../../Strips.xml.diff) for examples.

### Available Label Items

- `CPDLCPLUGIN_CPDLCSTATUS`: CPDLC connection status symbol (`.`, `-`, `+`)
- `CPDLCPLUGIN_CPDLCSTATUS_BG`: Background for CPDLC status (highlights when downlink awaiting response)
- `CPDLCPLUGIN_TEXTSTATUS`: Voice capability indicator (blank, `R`, `T`, `V`)
- `CPDLCPLUGIN_TEXTSTATUS_BG`: Background for voice capability (highlights when text message received)

> [!NOTE]
> vatSys requires separate items for foreground content and background color. The `_BG` items control background highlighting based on message state.

### Replacing Default Items

**Highly recommended:** Replace the default `LABEL_ITEM_CPDLC` and `CPDLCStatus` items with the plugin's items to avoid confusion.

vatSys uses the Eurocat CPDLC symbols (`.`, `-`, `+`) for voice capabilities on VATSIM. The plugin repurposes these symbols for their intended CPDLC function, and provides `CPDLCPLUGIN_TEXTSTATUS` as a replacement voice capability indicator.

#### Automatic

After launching vatSys with the plugin installed, use the `CPDLC > Install label items` menu option to add the custom label and strip items. Restart vatSys to apply the changes.

To revert, use `CPDLC > Uninstall label items`, which restores the original files from a backup.

If your `Labels.xml` or `Strips.xml` files have been customised, the automatic installer will fail. Apply the changes manually using the sections below.

> [!NOTE]
> When bundling the plugin in a vatSys profile, you can hide the install and uninstall menu items by setting [`ShowInstallationMenuItems`](#showinstallationmenuitems) to `false` in `CPDLC.yaml`.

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
