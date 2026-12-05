# CPDLC Plugin

> [!WARNING]
> **Flight Simulation Only**
>
> This software is intended for **flight simulation use only** on networks such as VATSIM. It must not be used for real-world aviation or air traffic control operations. No warranty is provided; all content is offered "as is" without liability.

The CPDLC Plugin enables Controller-Pilot Data Link Communications for [vatSys](https://virtualairtrafficsystem.com) on the VATSIM network.

This guide is for controllers. It explains how to install the plugin, how CPDLC works, and how to use the plugin.
For AIS teams, the [configuration reference](https://github.com/YuKitsune/CPDLCPlugin/blob/main/source/CPDLCPlugin/CONFIGURATION.md) and the [message set reference](https://github.com/YuKitsune/CPDLCPlugin/blob/main/source/CPDLCPlugin/MESSAGE-SET.md) explain how to configure the plugin.

## Overview

The system consists of two components:

**[CPDLC Server](https://github.com/YuKitsune/CPDLCPlugin/blob/main/source/CPDLCServer/README.md)** connects to ACARS networks (like Hoppie's) and manages ATSU connections.
Multiple controllers can share a single ATSU connection, with messages automatically routed to the appropriate controller.

**vatSys Plugin** provides the controller interface within vatSys for sending and receiving CPDLC messages with aircraft.
It also shows ADS-C position reports on the ASD, and lets controllers change the ADS-C contract with an aircraft.

![Architecture Diagram](docs/diagram.png)

### Getting Started

1. Follow the [Installation](#installation) steps to set up the plugin
2. Review [CPDLC Concepts](#cpdlc-concepts) to understand how CPDLC works
3. Read [Connecting to the CPDLC Server](#connecting-to-the-cpdlc-server) and the sections after it to learn how to use the interface

## Installation

### Prerequisites

Before installing the CPDLC Plugin, ensure you have the following:

- [vatSys](https://virtualairtrafficsystem.com/) (version 1.4.20 or later)
- .NET Framework 4.7.2 or later

### Installing the Plugin

1. Download the plugin from the home page of your CPDLC server, or download the [latest release from GitHub](https://github.com/YuKitsune/CPDLCPlugin/releases).
2. Extract the `CPDLCPlugin.zip` file into your vatSys plugins directory (`Documents\vatSys Files\Profiles\<Profile Name>\Plugins\CPDLCPlugin`).
3. Run the `unblock-dlls.bat` helper script (included in the `CPDLCPlugin.zip` file) to unblock all the `.dll` files.

### Verifying Installation

1. Open vatSys.
2. If you see the `CPDLC` menu item in the vatSys menu bar, the installation was successful.

> [!TIP]
> If you do not see the `CPDLC` menu item after restarting vatSys, refer to the [Troubleshooting](#troubleshooting) section.

### Configuring Labels and Strips

The plugin provides custom label and strip items. You can place these items anywhere in your profile's `Labels.xml` and `Strips.xml` files.

See [Labels.xml.diff](https://github.com/YuKitsune/CPDLCPlugin/blob/main/Labels.xml.diff) and [Strips.xml.diff](https://github.com/YuKitsune/CPDLCPlugin/blob/main/Strips.xml.diff) for examples.

#### Available Label Items

- `CPDLCPLUGIN_CPDLCSTATUS`: CPDLC connection status symbol (`.`, `-`, `+`)
- `CPDLCPLUGIN_CPDLCSTATUS_BG`: Background for CPDLC status (highlights when downlink awaiting response)
- `CPDLCPLUGIN_TEXTSTATUS`: Voice capability indicator (blank, `R`, `T`, `V`)
- `CPDLCPLUGIN_TEXTSTATUS_BG`: Background for voice capability (highlights when text message received)

> [!NOTE]
> vatSys requires separate items for foreground content and background color. The `_BG` items control background highlighting based on message state.

#### Replacing Default Items

**Highly recommended:** Replace the default `LABEL_ITEM_CPDLC` and `CPDLCStatus` items with the plugin's items to avoid confusion.

vatSys uses the Eurocat CPDLC symbols (`.`, `-`, `+`) for voice capabilities on VATSIM. The plugin repurposes these symbols for their intended CPDLC function, and provides `CPDLCPLUGIN_TEXTSTATUS` as a replacement voice capability indicator.

##### Automatic

After launching vatSys with the plugin installed, use the `CPDLC > Install label & strip items` menu option to add the custom label and strip items. Restart vatSys to apply the changes.

To revert, use `CPDLC > Uninstall label & strip items`, which restores the original files from a backup.

If your `Labels.xml` or `Strips.xml` files have been customised, the automatic installer will fail. Apply the changes manually using the sections below.

> [!NOTE]
> When bundling the plugin in a vatSys profile, you can hide the install and uninstall menu items by setting [`ShowInstallationMenuItems`](https://github.com/YuKitsune/CPDLCPlugin/blob/main/source/CPDLCPlugin/CONFIGURATION.md#showinstallationmenuitems) to `false` in `CPDLC.yaml`.

##### Manual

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

## CPDLC Concepts

Controller-Pilot Data Link Communications (CPDLC) is a method of communication between air traffic controllers and pilots using data link rather than voice. This section provides an overview of CPDLC concepts relevant to controllers using the CPDLC Plugin on the VATSIM network.

### ATS Units and Aircraft

An Air Traffic Service Unit (ATSU) is a ground station connected to an ACARS network.
Aircraft connect to ATSUs via an intermediate network (such as ACARS) to exchange CPDLC messages with controllers.

### Connection Establishment

Before CPDLC messages can be exchanged, a connection must be established between the aircraft and ground station.

#### Logon Process

Aircraft establish CPDLC connections by sending a logon request to an ATSU:

```mermaid
sequenceDiagram
    participant Pilot
    participant ATSU

    Pilot->>ATSU: REQUEST LOGON
    ATSU->>Pilot: LOGON ACCEPTED
    Note over ATSU,Pilot: Connection established (NDA state)
```

The ground station responds with `LOGON ACCEPTED` to confirm the connection. The aircraft initially connects as Next Data Authority (NDA) and is promoted to Current Data Authority (CDA) upon sending the first downlink message.

#### Initiation Methods

Connections can be initiated by:

- **Pilot-initiated:** Aircraft sends `REQUEST LOGON` when entering ATSU airspace
- **Controller-initiated:** Ground station sends `CONNECTION REQUESTED` to prompt the pilot to logon

In both cases, the server automatically accepts valid logon requests.

#### Connection Reset

If an aircraft that is already connected sends `REQUEST LOGON` again, the new logon replaces the existing connection.
Hoppie's network identifies an aircraft only by its callsign, so the new logon can be from a different pilot with the same callsign.

When the server resets a connection:

- It closes all open dialogues of the previous connection, and adds the message `CPDLC CONNECTION RESET` to each dialogue
- The aircraft connects as Next Data Authority (NDA) again
- It cancels the ADS-C contract of the previous connection, then requests a new contract

### Data Authority

Data authority determines which ground station is responsible for communicating with an aircraft.

#### Current Data Authority

The Current Data Authority (CDA) is the ground station currently responsible for the flight. CPDLC dialogues between the pilot and controller take place through the CDA.

Aircraft may reject uplink messages from stations that are not their Current Data Authority.

#### Next Data Authority

The Next Data Authority (NDA) is the ground station designated to take over communications. This typically occurs when an aircraft connects to the next ATSU preemptively before a handoff.

New connections from aircraft always start as Next Data Authority. An aircraft in NDA state is promoted to CDA upon receipt of the first downlink message.

### Uplink and Downlink Messages

CPDLC messages are categorised by their direction:

- **Uplink messages** are sent from the ground station to the aircraft (controller to pilot)
- **Downlink messages** are sent from the aircraft to the ground station (pilot to controller)

Uplink and downlink messages have different properties, particularly around response requirements.

### Message Composition

CPDLC messages are typically standardised templates with elements for the pilot or controller to populate.
For example, a climb clearance template might include a placeholder for the flight level.

Multiple messages can be joined together and sent as a single uplink.
This is useful when issuing related instructions together.

Free-text messages allow for manual text entry when no template from the message set is appropriate.

### Response Types

Each message template specifies a response type that determines how the recipient should respond.

#### Uplink Message Response Types

| Response Type | Description |
| :-----------: | ----------- |
| `WU` | Pilot responds with WILCO or UNABLE |
| `AN` | Pilot responds with AFFIRM or NEGATIVE |
| `R` | Pilot responds with ROGER |
| `NE` | No response expected |

#### Downlink Message Response Types

| Response Type | Description |
| :-----------: | ----------- |
| `Y` | ATC must respond to the message |
| `N` | ATC is not required to respond |

#### Concatenated Message Response Types

When multiple uplink messages are joined together, the response type for the entire message is determined by priority:

1. `WU` (highest priority)
2. `AN`
3. `R`
4. `NE` (lowest priority)

For example:

| Message | Individual Response Type |
| :-----: | :----------------------: |
| `CLIMB TO FL370` | `WU` |
| `REPORT PASSING FL350` | `R` |
| **Concatenated Message** | **`WU`** |

Because `WU` has the highest priority, the pilot will be prompted to respond with WILCO or UNABLE for the entire concatenated message.

### Dialogues

Dialogues represent a conversation between aircraft and ground stations. A dialogue can be:

- A single message that is immediately closed; or
- A series of related messages linked through Message Reference Numbers (MRN)

#### Dialogue State

- A dialogue is **open** if any message within it is open
- A dialogue is **closed** when all messages within it are closed

Messages that do not require a response (`NE` for uplinks, `N` for downlinks) are closed automatically.
Some messages are exempt from closing dialogues, such as `STANDBY` and `REQUEST DEFERRED`.

#### Example: Climb Request

```mermaid
sequenceDiagram
    participant Pilot
    participant ATSU

    Pilot->>ATSU: REQUEST CLIMB TO FL370
    ATSU->>Pilot: CLIMB TO FL370
    Pilot->>ATSU: WILCO
```

| Step | Message | Response Type | Uplink State | Downlink State | Dialogue State |
| :--: | ------- | :-----------: | :----------: | :------------: | :------------: |
| 1 | Pilot: REQUEST CLIMB TO FL370 | `Y` | | Open | Open |
| 2 | ATC: CLIMB TO FL370 | `WU` | Open | Closed | Open |
| 3 | Pilot: WILCO | `N` | Closed | Closed | Closed |

#### Example: Climb Request with STANDBY

```mermaid
sequenceDiagram
    participant Pilot
    participant ATSU

    Pilot->>ATSU: REQUEST CLIMB TO FL370
    ATSU->>Pilot: STANDBY
    ATSU->>Pilot: CLIMB TO FL370
    Pilot->>ATSU: WILCO
```

| Step | Message | Response Type | Uplink State | Downlink State | Dialogue State |
| :--: | ------- | :-----------: | :----------: | :------------: | :------------: |
| 1 | Pilot: REQUEST CLIMB TO FL370 | `Y` | | Open | Open |
| 2 | ATC: STANDBY | `NE` | | Open | Open |
| 3 | ATC: CLIMB TO FL370 | `WU` | Open | Closed | Open |
| 4 | Pilot: WILCO | `N` | Closed | Closed | Closed |

Note that STANDBY does not close the pilot's request.
The dialogue remains open until the controller issues a clearance and the pilot responds.

### Authority Transfer

When transferring an aircraft to another ATSU, the system automatically sends a `NEXT DATA AUTHORITY` uplink message well before the FIR boundary.
This instructs the pilot to establish a connection with the next ATSU and terminate the connection with the current one.

```mermaid
sequenceDiagram
    participant YBBB
    participant Pilot
    participant YMMM

    YBBB->>Pilot: NEXT DATA AUTHORITY YMMM
    Pilot->>YMMM: REQUEST LOGON
    YMMM->>Pilot: LOGON ACCEPTED
    YBBB-->>Pilot: (messages can still be exchanged)
    Pilot-->>YBBB:
    YBBB->>Pilot: END SERVICE
    Pilot->>YMMM: CURRENT DATA AUTHORITY
    YMMM-->>Pilot: (service continues with YMMM)
    Pilot-->>YMMM:
```

### Connection Termination

Connection termination occurs when a CPDLC session between an aircraft and ATSU ends.
The `END SERVICE` uplink message signals to the pilot that the ATSU is ending the CPDLC session.

> [!NOTE]
> In certain aircraft, reception of the `END SERVICE` (`LOGOFF` for Hoppie's) will cause the aircraft to automatically terminate the CPDLC connection.

#### Termination Timing

Connection termination is deferred until the dialogue containing the `END SERVICE` message closes.
This allows controllers to include frequency change instructions, or any additional messages with the termination message.

**Self-closing END SERVICE:**
- When `END SERVICE` is sent alone, no response is required
- The message closes immediately
- The connection terminates immediately

**END SERVICE with additional message elements:**
- When `END SERVICE` includes other elements that require a response (e.g., "END SERVICE. CONTACT MELBOURNE ON 123.45")
- The message remains open until the pilot responds
- The dialogue remains open until all messages are closed
- The connection terminates only after the pilot responds and the dialogue closes

#### Example: END SERVICE with Frequency Change

```mermaid
sequenceDiagram
    participant Pilot
    participant YBBB

    YBBB->>Pilot: END SERVICE. CONTACT MELBOURNE ON 123.450
    Note over YBBB,Pilot: Connection remains active
    Pilot->>YBBB: WILCO
    Note over YBBB,Pilot: Dialogue closes, connection terminates
```

### ADS-C

Automatic Dependent Surveillance - Contract (ADS-C) lets a ground station get position reports from an aircraft by data link.
Controllers use ADS-C to see aircraft that are outside radar coverage, such as aircraft over the ocean.

The aircraft sends reports automatically. The pilot does not have to do anything.
Each report has the position, the altitude, and the time of the report.

> [!NOTE]
> **VATSIM accommodation**
>
> ADS-C and CPDLC are separate systems. In real operations, an aircraft can have an ADS-C contract with a ground station without a CPDLC connection.
> The aircraft makes ADS-C contracts after an AFN logon, and an ATSU usually keeps its ADS-C contract after it transfers the CPDLC connection to the next ATSU, until the aircraft is clear of its airspace.
>
> Hoppie's network has no AFN logon, so the CPDLC connection is the only signal that an aircraft is online.
> Thus this plugin connects ADS-C to CPDLC. The server requests an ADS-C contract when an aircraft logs on with CPDLC, and cancels the contract when the CPDLC connection ends or is reset.

#### Contracts

The ground station requests a **contract** with the aircraft. The contract tells the aircraft when to send reports.
The plugin uses these types of contract:

- **Periodic contract:** The aircraft sends a report at a fixed interval, for example, each 10 minutes
- **Demand contract:** The aircraft sends one report immediately

An aircraft has only one periodic contract with each ground station. A new periodic request replaces the previous one.

> [!NOTE]
> Event contracts are not supported.

#### Default and Selected Contracts

Each ATSU has a **default reporting interval**.
When an aircraft logs on with CPDLC, the server automatically requests a periodic contract with the default reporting interval. This is the **default contract**.

A controller can select a different reporting interval for an aircraft, for example, a shorter interval near a conflict. This is the **selected contract**.
The selected contract stays until a controller goes back to the default contract.

```mermaid
sequenceDiagram
    participant Pilot
    participant ATSU

    Pilot->>ATSU: REQUEST LOGON
    ATSU->>Pilot: LOGON ACCEPTED
    ATSU->>Pilot: Periodic contract (default interval)
    Pilot->>ATSU: Report
    Note over ATSU,Pilot: Default contract accepted
    ATSU->>Pilot: Periodic contract (selected interval)
    Pilot->>ATSU: Report
    Note over ATSU,Pilot: Selected contract accepted
    Note over ATSU,Pilot: Controller selects DEF
    ATSU->>Pilot: Periodic contract (default interval)
```

When the CPDLC connection ends, the server cancels the contract.

#### Contract State

Each request has one of these states:

| State | Description |
| :---: | ----------- |
| Sent | The request was sent to the aircraft. The aircraft has not answered. |
| Accepted | The aircraft sent a report after the request. |
| Rejected | The aircraft rejected the request. |

The aircraft does not acknowledge a request. The first report after a request accepts that request.

If the aircraft rejects a selected contract, the server requests the default contract again.
If the aircraft rejects the default contract, the server does not request it again.

### CPDLC on VATSIM

VATSIM does not have an official CPDLC solution, though one is in development. In the meantime, CPDLC for flight simulation networks typically uses Hoppie's ACARS network.

#### Hoppie's ACARS Network

Hoppie's network does not prescribe a standard protocol or message format for CPDLC.
ATC client and aircraft addon developers must agree on message formats.
This can lead to incompatibilities between different implementations.

Stations connected to Hoppie's network poll for messages at regular intervals.
Messages are not received instantly by the recipient.
It may take up to one minute for a message to reach the pilot, and another minute for a response to return.

This delay also applies to ADS-C. A report can arrive up to one minute after its report time, and a demand report can take up to two minutes to arrive.
For this reason, the shortest reporting interval is one minute.

#### Aggregation Server

Hoppie's network does not allow multiple controllers to use a single ATSU callsign. The aggregation server solves this problem by acting as a relay between controllers and the ACARS network, allowing multiple controllers to share a single ATSU connection.

## Connecting to the CPDLC Server

To connect, open the CPDLC menu and select Setup. Verify the server URL and station ID, then click Connect.

The first time, you must authenticate with the server. Click Authenticate, then follow the steps in the browser. The authentication stays valid for 30 days. To remove it, click Log out.

The plugin does not connect to the server on the sweatbox. To connect automatically when you connect to VATSIM, set [`AutoConnect`](https://github.com/YuKitsune/CPDLCPlugin/blob/main/source/CPDLCPlugin/CONFIGURATION.md#autoconnect) in the configuration.

The station you select is your primary ATSU. Once connected, you can send and receive messages for any ATSU managed by that server. This allows controllers to extend their jurisdiction across FIR boundaries (e.g., Brisbane Centre extending to Melbourne Centre) when both ATSUs share a server.

## Track Label Item

![Screenshot of CPDLC track label items](docs/cpdlc_label_items.png)

The CPDLC track label item shows the connection status of each aircraft.

The connection status is denoted by the following symbols:

- (blank): Aircraft is not CPDLC capable
- `.`: Aircraft is connected to the ACARS network and available for logon
- `-`: Aircraft has logged on, we are the Next Data Authority
- `+`: Aircraft has logged on, we are the Current Data Authority

The background of the item will change when a downlink message has been received and is awaiting response.
The colour of the symbol will change when an `UNABLE` response has been received.

Left-clicking the label item opens the CPDLC Editor.
If there are open downlink messages, the most recent one is automatically selected.

If the aircraft is not already logged on, left-clicking sends a `CONNECTION REQUESTED` message to initiate a controller-initiated logon.

## Current Messages Window

![Screenshot of the Current Messages Window](docs/current_messages_window.png)

The Current Messages Window shows open CPDLC dialogues for aircraft in your jurisdiction.
It opens automatically when there are open dialogues and closes when all dialogues are resolved.

A dialogue is considered within your jurisdiction if any of the following conditions are met:

- You are currently tracking the aircraft
- You have sent at least one uplink message in the dialogue
- The aircraft is not tracked by anyone and is in an Announced state
- You were the last owner and the aircraft is no longer tracked by anyone

### Reading Messages

Messages are colour-coded to indicate their state. The specific colours may vary between vatSys profiles. Refer to local procedures for your specific colour coding.

Unacknowledged messages appear with inverted colours. Left-click a message to acknowledge it (mark as read).

**Message indicators:**

- `*`: Message is truncated. Right-click to expand.
- `P`: Message contains free-text.
- `!`: Message is urgent.

Once a dialogue is closed and acknowledged, all messages within the dialogue are moved to the [History Window](#history-window).

### Responding to Messages

Left-click the callsign to open the action menu. The available options depend on the message state.

For downlink messages (pilot requests), each menu item sends the corresponding uplink response to the pilot.
For example, selecting `STANDBY` sends the `STANDBY` message.

Additional actions:

- `MANUAL ACK`: Closes the message without a pilot response
- `RE-ISSUE`: Re-transmits a failed message
- `HISTORY`: Moves the dialogue to history

> [!TIP]
> **Message ordering**
>
> Messages are grouped by dialogue, not strictly by time. This means messages from different dialogues may appear out of chronological order, even though they are correctly ordered within each dialogue.
>
> ```
> 01:30: QFA1     REQUEST CLIMB TO FL370
> 01:31: QFA1     STANDBY
> 01:35: QFA1     CLIMB TO FL370
> 01:36: QFA1     WILCO
> 01:32: VOZ2     REQUEST WEATHER DEVIATION UP TO 20 NM LEFT OF ROUTE
> 01:33: VOZ2     CLEARED TO DEVIATE UP TO 20 NM LEFT OF ROUTE
> 01:33: VOZ2     WILCO
> ```

## Editor Window

The Editor Window is used to compose uplink messages and respond to downlink requests from pilots. The window operates in two different modes depending on whether you are composing a new message or responding to a pilot request.

![Screenshot of the Editor Window](docs/editor_diagram.png)

### Window Layout

The editor window is divided into several sections:

- **Downlink Messages Area**: Displays any received downlink messages from the pilot that require a response
- **Category or Quick Actions Panel**: Shows message category buttons or quick-action response buttons depending on context
- **Message Templates Area**: Lists available message templates from the selected category
- **Message Construction Area**: Where uplink messages are constructed
- **Action Buttons**: Provides Escape, Suspend, Restore, and Send buttons

### Downlink Messages Area

This area shows any received downlink messages from the pilot that are awaiting a response. The most recent downlink message is selected automatically when the window opens.

**Interacting with downlink messages:**
- Left-click a message to select it (which displays quick action buttons) or click again to deselect it (which shows message categories)
- Right-click a message to expand it if it has been truncated

### Message Categories

When no downlink is selected, message category buttons are displayed in a grid. Click a category button to view the message templates available in that category.

When no category is selected, the editor displays frequently used messages that are always available for quick access.

### Quick Actions

![Screenshot of the Editor Window with quick actions](docs/editor_with_quick_actions.png)

When a downlink message is selected, quick-action buttons are displayed instead of message categories. These buttons are organized into three sections:

**Delay Response:**
- **Standby**: Sends a STANDBY message to acknowledge the request while you coordinate
- **Deferred**: Sends a REQUEST DEFERRED message to defer the pilot's request

**To Editor:**
- **Edit**: Dismisses the quick actions and displays message categories so you can compose a custom response

**Unable Due To:**
- **Traffic**: Sends UNABLE DUE TO TRAFFIC in response to the request
- **Airspace**: Sends UNABLE DUE TO AIRSPACE RESTRICTION in response to the request

### Building Uplink Messages

To build an uplink message, click a message template in the message templates area. The template will be added to the message construction area.

If you have a message element selected in the construction area, clicking a template will replace that element. Otherwise, the template will be appended to the end of the list. You can combine up to 5 message elements in a single uplink.

Message templates may contain editable parameters enclosed in brackets (for example, `[level]` or `[freq]`). Some templates have default values that are pre-filled for common scenarios.

**Working with message elements:**
- **Left-click the line number**: Select or deselect that message element
- **Right-click the line number**: Insert a new blank element above the clicked element
- **Middle-click the line number**: Clear the element's content, or remove it entirely if it's already blank

**Editing template parameters:**
- Left-click a parameter (such as `[level]`) to begin editing it
- Middle-click a parameter to clear its value
- Press Enter to save your changes, or Escape to cancel editing

When the uplink is sent, multiple message elements are automatically joined together with `. ` as a separator.

### Action Buttons

**Escape**: Clears all message elements from the message construction area.

**Suspend**: Saves the current message for later use. You can only have one suspended message per aircraft at a time. You cannot suspend messages when quick actions are displayed or when responding to a downlink.

**Restore**: Loads a previously suspended message back into the message construction area.

**Send**: Transmits the uplink message to the aircraft. If you are responding to a downlink message, the dialogue will be closed. The editor window will close automatically if there are no remaining downlinks that require a response.

## History Window

![Screenshot of the History Window](docs/history_window.png)

The History Window shows previously completed dialogues. Use it to review past conversations with an aircraft.

Enter a callsign in the ACID input to display that aircraft's message history. Only one aircraft can be viewed at a time.

Messages are displayed the same way as in the Current Messages Window. Messages prefixed with `M` were manually acknowledged by the controller.

## Using ADS-C

The plugin shows ADS-C position reports on the ASD, and lets you change the ADS-C contract with an aircraft.
Refer to [ADS-C](#ads-c) for an explanation of contracts.

You do not have to do anything to start ADS-C. When an aircraft logs on with CPDLC, the server automatically requests the default contract.

### ADS-C Tracks

![Screenshot of an ADS-C track on the ASD, next to the same track after extrapolation. Show the ADSC symbol and the ADSCExtrapolated symbol.](docs/adsc_tracks.png)

When a report arrives, the flight plan track of the aircraft moves to the reported position, and shows the `ADSC` symbol.
The reported altitude becomes the pilot reported level (PRL) of the flight plan.

After a short time, the track moves along the flight plan route from the reported position, and shows the `ADSCExtrapolated` symbol.
The plugin uses the route estimates of the flight plan to calculate the speed of the track.

The vatSys profile sets how the symbols look, so the exact symbols may vary.
By default, the `ADSC` symbol is a filled triangle, and the `ADSCExtrapolated` is a hollow triangle.

A radar track always has priority. When the flight plan is coupled to a radar track, the plugin does not move the track.

### ADS Contract Window

![Screenshot of the ADS Contract window with an aircraft loaded.](docs/adsc_window.png)

The ADS Contract Window shows the ADS-C contract that your ATSU has with an aircraft. You can use it to select a different reporting interval, or to request a demand report.

To open the window, select a track, then open the CPDLC menu and select ADS Contract. The window shows the contract for the selected track.

To show a different aircraft, click the ACID button, type the callsign, then press Enter.

The window shows:

- **Current Period:** The reporting interval of the latest periodic contract, in minutes
- **Last Report:** The time of the latest report from the aircraft
- **Default Period:** The default reporting interval of your ATSU, in minutes
- **Selected Period:** The reporting interval that a controller selected, in minutes. `DEF` shows that the default period is selected.
- **Source:** The source of the latest report. `Hoppie` is a report from the aircraft through ACARS. `VATSIM` is a server-generated report using VATSIM data when there is no report from ACARS.

A symbol next to each contract shows the state of the request:

- `→`: The request was sent. The aircraft has not answered.
- `✓`: The aircraft accepted the request.
- `×`: The aircraft rejected the request.

#### Selecting a Reporting Interval

1. Click the Selected Period button. A list of periods opens.
2. Click a period in the list, or type a period (in minutes) in the box at the bottom of the list, then press Enter.

The server sends the request to the aircraft immediately.
The selected contract stays until a controller changes it.

To go back to the default contract, click `DEF` in the list.

#### Requesting a Demand Report

Click Demand Contract to request one report from the aircraft immediately.
A demand report does not change the periodic contract.

> [!TIP]
> Because of the delays on Hoppie's network, a demand report can take up to two minutes to arrive.

## Voice Capability Indicators

![Screenshot of voice capability label items](docs/text_label_items.png)

vatSys uses the real-world CPDLC track label symbols (`.`, `-`, `+`) to indicate voice capabilities.
With this plugin introducing CPDLC functionality, those symbols are now used for their intended purpose.
The plugin provides a replacement label item for voice capability to avoid confusion.

The replacement label shows the aircraft's voice capability:

- (blank): Aircraft is fully voice-capable
- `R`: Aircraft is receive-only
- `T`: Aircraft is text-only
- `V`: Aircraft is voice-capable (only displayed when a text message has been received)

The background colour will change to indicate that a text message has been received.

Left-clicking on the label item will open the text message editor.

## Automatic Actions

The plugin handles certain actions automatically without controller input.

**Logon:** Pilot logon requests are automatically accepted by the server.

**Next Data Authority:** Automatically calculates next data authority from aircraft route and online ATC. Transmits `NEXT DATA AUTHORITY` uplink prior to airspace entry. Errors display in vatSys error window if CPDLC logon code conflicts occur or cannot be found.

## Ending CPDLC Service

When handing off an aircraft or ending CPDLC service, controllers must manually send `END SERVICE` messages using the CPDLC editor.

### END SERVICE Behavior

The `END SERVICE` uplink terminates the CPDLC connection after the dialogue closes:

- **Standalone END SERVICE:** Connection terminates immediately since the message requires no response
- **With frequency instructions:** Connection remains active until the pilot responds (e.g., "END SERVICE. CONTACT MELBOURNE ON 123.45" or "END SERVICE. MONITOR SYDNEY ON 118.60" waits for WILCO before terminating)

This ensures pilots can acknowledge frequency change instructions before losing CPDLC connectivity. The aircraft will disappear from the Current Messages window once the connection terminates.

## Limitations

The plugin does not fully simulate all aspects of real-world CPDLC.

**ADS-C:** Only periodic and demand contracts are supported. Event contracts are not supported.

**Equipment codes:** Aircraft equipment codes are ignored. The `.` symbol indicates the aircraft is connected to an ACARS network, regardless of their filed equipment.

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

### Dialogues are not closing

This usually happens when you send a response without having the original downlink message selected. The response starts a new dialogue instead of closing the existing one.

Use `MANUAL ACK` on the original downlink message to close it.
