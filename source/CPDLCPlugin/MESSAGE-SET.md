# Message Set

The plugin and the server use the FANS 1/A message set, as RTCA DO-258A defines it. This page lists all the uplink and downlink message elements.

Use the ID of an element in the [configuration](CONFIGURATION.md#uplink-messages), for example `UM20` or `DM29`.

Each element has:

- **ID**: The FANS 1/A identifier. `UM` is an uplink element, and `DM` is a downlink element.
- **Text**: The text of the element. A parameter shows in brackets, for example `[altitude]`.
- **Response**: The response that the element needs (see [Response Types](https://github.com/YuKitsune/CPDLCPlugin/blob/main/source/CPDLCPlugin/README.md#response-types)).
- **Alert**: The alert that the receiver gets: `H` (high), `M` (medium), `L` (low) or `N` (none).
- **Parameters**: The name and the [type](#parameter-types) of each parameter, in the same sequence as the text. Use the name in `DefaultParameters`.

## Parameter Types

The name of a parameter is the name of its type, in camel case. If a type occurs more than one time in an element, the names have a number, for example `altitude1` and `altitude2`.

| Type | Description |
|---|---|
| `altitude` | A flight level, or an altitude in feet or metres. |
| `time` | A UTC time in hours and minutes. |
| `position` | A fix, a navaid, an airport, a latitude and longitude, or a place-bearing-distance. |
| `speed` | An indicated airspeed, a ground speed, or a Mach number. |
| `distanceOffset` | A lateral offset distance, in nautical miles or kilometres. |
| `distance` | A distance, in nautical miles or kilometres. |
| `direction` | LEFT, RIGHT, EITHER SIDE, NORTH, SOUTH, EAST, WEST, NORTH EAST, NORTH WEST, SOUTH EAST or SOUTH WEST. |
| `degrees` | A magnetic or true heading or track, in degrees. |
| `legType` | The length of a holding leg, as a distance or a time. |
| `routeClearance` | A route clearance. |
| `procedureName` | The name of an arrival, an approach or a departure procedure. |
| `icaoUnitName` | The name of an ATS unit and its function, for example "BRISBANE CENTER". |
| `frequency` | An HF, VHF, UHF or SATCOM frequency. |
| `beaconCode` | A four-digit SSR code. |
| `altimeter` | An altimeter setting, in hectopascals or inches of mercury. |
| `atisCode` | An ATIS letter. |
| `errorInformation` | An error code. |
| `icaoFacilityDesignation` | A four-letter ICAO facility designator, for example "YBBB". |
| `tp4Table` | The TP4 table (labels A or B). |
| `freeText` | Free text. |
| `verticalRate` | A vertical rate, in feet or metres per minute. |
| `toFrom` | TO or FROM. |
| `predepartureClearance` | A pre-departure clearance. |
| `positionReport` | A position report. |
| `remainingFuel` | The fuel that remains, as a time in hours and minutes. |
| `remainingSouls` | The number of persons on board. |
| `versionNumber` | The CPDLC version number. |

## Uplink Elements

UM178 is not in the message set, because DO-258A deleted it.

| ID | Text | Response | Alert | Parameters |
|---|---|:-:|:-:|---|
| UM0 | `UNABLE` | NE | M |  |
| UM1 | `STANDBY` | NE | M |  |
| UM2 | `REQUEST DEFERRED` | NE | M |  |
| UM3 | `ROGER` | NE | M |  |
| UM4 | `AFFIRM` | NE | M |  |
| UM5 | `NEGATIVE` | NE | M |  |
| UM6 | `EXPECT [altitude]` | R | M | `altitude` (altitude) |
| UM7 | `EXPECT CLIMB AT [time]` | R | M | `time` (time) |
| UM8 | `EXPECT CLIMB AT [position]` | R | M | `position` (position) |
| UM9 | `EXPECT DESCENT AT [time]` | R | M | `time` (time) |
| UM10 | `EXPECT DESCENT AT [position]` | R | M | `position` (position) |
| UM11 | `EXPECT CRUISE CLIMB AT [time]` | R | M | `time` (time) |
| UM12 | `EXPECT CRUISE CLIMB AT [position]` | R | M | `position` (position) |
| UM13 | `AT [time] EXPECT CLIMB TO [altitude]` | R | M | `time` (time)<br/>`altitude` (altitude) |
| UM14 | `AT [position] EXPECT CLIMB TO [altitude]` | R | M | `position` (position)<br/>`altitude` (altitude) |
| UM15 | `AT [time] EXPECT DESCENT TO [altitude]` | R | M | `time` (time)<br/>`altitude` (altitude) |
| UM16 | `AT [position] EXPECT DESCENT TO [altitude]` | R | M | `position` (position)<br/>`altitude` (altitude) |
| UM17 | `AT [time] EXPECT CRUISE CLIMB TO [altitude]` | R | M | `time` (time)<br/>`altitude` (altitude) |
| UM18 | `AT [position] EXPECT CRUISE CLIMB TO [altitude]` | R | M | `position` (position)<br/>`altitude` (altitude) |
| UM19 | `MAINTAIN [altitude]` | WU | M | `altitude` (altitude) |
| UM20 | `CLIMB TO AND MAINTAIN [altitude]` | WU | M | `altitude` (altitude) |
| UM21 | `AT [time] CLIMB TO AND MAINTAIN [altitude]` | WU | M | `time` (time)<br/>`altitude` (altitude) |
| UM22 | `AT [position] CLIMB TO AND MAINTAIN [altitude]` | WU | M | `position` (position)<br/>`altitude` (altitude) |
| UM23 | `DESCEND TO AND MAINTAIN [altitude]` | WU | M | `altitude` (altitude) |
| UM24 | `AT [time] DESCEND TO AND MAINTAIN [altitude]` | WU | M | `time` (time)<br/>`altitude` (altitude) |
| UM25 | `AT [position] DESCEND TO AND MAINTAIN [altitude]` | WU | M | `position` (position)<br/>`altitude` (altitude) |
| UM26 | `CLIMB TO REACH [altitude] BY [time]` | WU | M | `altitude` (altitude)<br/>`time` (time) |
| UM27 | `CLIMB TO REACH [altitude] BY [position]` | WU | M | `altitude` (altitude)<br/>`position` (position) |
| UM28 | `DESCEND TO REACH [altitude] BY [time]` | WU | M | `altitude` (altitude)<br/>`time` (time) |
| UM29 | `DESCEND TO REACH [altitude] BY [position]` | WU | M | `altitude` (altitude)<br/>`position` (position) |
| UM30 | `MAINTAIN BLOCK [altitude] TO [altitude]` | WU | M | `altitude1` (altitude)<br/>`altitude2` (altitude) |
| UM31 | `CLIMB TO AND MAINTAIN BLOCK [altitude] TO [altitude]` | WU | M | `altitude1` (altitude)<br/>`altitude2` (altitude) |
| UM32 | `DESCEND TO AND MAINTAIN BLOCK [altitude] TO [altitude]` | WU | M | `altitude1` (altitude)<br/>`altitude2` (altitude) |
| UM33 | `CRUISE [altitude]` | WU | M | `altitude` (altitude) |
| UM34 | `CRUISE CLIMB TO [altitude]` | WU | M | `altitude` (altitude) |
| UM35 | `CRUISE CLIMB ABOVE [altitude]` | WU | M | `altitude` (altitude) |
| UM36 | `EXPEDITE CLIMB TO [altitude]` | WU | M | `altitude` (altitude) |
| UM37 | `EXPEDITE DESCENT TO [altitude]` | WU | M | `altitude` (altitude) |
| UM38 | `IMMEDIATELY CLIMB TO [altitude]` | WU | H | `altitude` (altitude) |
| UM39 | `IMMEDIATELY DESCEND TO [altitude]` | WU | H | `altitude` (altitude) |
| UM40 | `IMMEDIATELY STOP CLIMB AT [altitude]` | WU | H | `altitude` (altitude) |
| UM41 | `IMMEDIATELY STOP DESCENT AT [altitude]` | WU | H | `altitude` (altitude) |
| UM42 | `EXPECT TO CROSS [position] AT [altitude]` | R | M | `position` (position)<br/>`altitude` (altitude) |
| UM43 | `EXPECT TO CROSS [position] AT OR ABOVE [altitude]` | R | M | `position` (position)<br/>`altitude` (altitude) |
| UM44 | `EXPECT TO CROSS [position] AT OR BELOW [altitude]` | R | M | `position` (position)<br/>`altitude` (altitude) |
| UM45 | `EXPECT TO CROSS [position] AT AND MAINTAIN [altitude]` | R | M | `position` (position)<br/>`altitude` (altitude) |
| UM46 | `CROSS [position] AT [altitude]` | WU | M | `position` (position)<br/>`altitude` (altitude) |
| UM47 | `CROSS [position] AT OR ABOVE [altitude]` | WU | M | `position` (position)<br/>`altitude` (altitude) |
| UM48 | `CROSS [position] AT OR BELOW [altitude]` | WU | M | `position` (position)<br/>`altitude` (altitude) |
| UM49 | `CROSS [position] AT AND MAINTAIN [altitude]` | WU | M | `position` (position)<br/>`altitude` (altitude) |
| UM50 | `CROSS [position] BETWEEN [altitude] AND [altitude]` | WU | M | `position` (position)<br/>`altitude1` (altitude)<br/>`altitude2` (altitude) |
| UM51 | `CROSS [position] AT [time]` | WU | M | `position` (position)<br/>`time` (time) |
| UM52 | `CROSS [position] AT OR BEFORE [time]` | WU | M | `position` (position)<br/>`time` (time) |
| UM53 | `CROSS [position] AT OR AFTER [time]` | WU | M | `position` (position)<br/>`time` (time) |
| UM54 | `CROSS [position] BETWEEN [time] AND [time]` | WU | M | `position` (position)<br/>`time1` (time)<br/>`time2` (time) |
| UM55 | `CROSS [position] AT [speed]` | WU | M | `position` (position)<br/>`speed` (speed) |
| UM56 | `CROSS [position] AT OR LESS THAN [speed]` | WU | M | `position` (position)<br/>`speed` (speed) |
| UM57 | `CROSS [position] AT OR GREATER THAN [speed]` | WU | M | `position` (position)<br/>`speed` (speed) |
| UM58 | `CROSS [position] AT [time] AT [altitude]` | WU | M | `position` (position)<br/>`time` (time)<br/>`altitude` (altitude) |
| UM59 | `CROSS [position] AT OR BEFORE [time] AT [altitude]` | WU | M | `position` (position)<br/>`time` (time)<br/>`altitude` (altitude) |
| UM60 | `CROSS [position] AT OR AFTER [time] AT [altitude]` | WU | M | `position` (position)<br/>`time` (time)<br/>`altitude` (altitude) |
| UM61 | `CROSS [position] AT AND MAINTAIN [altitude] AT [speed]` | WU | M | `position` (position)<br/>`altitude` (altitude)<br/>`speed` (speed) |
| UM62 | `AT [time] CROSS [position] AT AND MAINTAIN [altitude]` | WU | M | `time` (time)<br/>`position` (position)<br/>`altitude` (altitude) |
| UM63 | `AT [time] CROSS [position] AT AND MAINTAIN [altitude] AT [speed]` | WU | M | `time` (time)<br/>`position` (position)<br/>`altitude` (altitude)<br/>`speed` (speed) |
| UM64 | `OFFSET [distance offset] [direction] OF ROUTE` | WU | M | `distanceOffset` (distanceOffset)<br/>`direction` (direction) |
| UM65 | `AT [position] OFFSET [distance offset] [direction] OF ROUTE` | WU | M | `position` (position)<br/>`distanceOffset` (distanceOffset)<br/>`direction` (direction) |
| UM66 | `AT [time] OFFSET [distance offset] [direction] OF ROUTE` | WU | M | `time` (time)<br/>`distanceOffset` (distanceOffset)<br/>`direction` (direction) |
| UM67 | `PROCEED BACK ON ROUTE` | WU | M |  |
| UM68 | `REJOIN ROUTE BY [position]` | WU | M | `position` (position) |
| UM69 | `REJOIN ROUTE BY [time]` | WU | M | `time` (time) |
| UM70 | `EXPECT BACK ON ROUTE BY [position]` | R | M | `position` (position) |
| UM71 | `EXPECT BACK ON ROUTE BY [time]` | R | M | `time` (time) |
| UM72 | `RESUME OWN NAVIGATION` | WU | M |  |
| UM73 | `[predeparture clearance]` | WU | M | `predepartureClearance` (predepartureClearance) |
| UM74 | `PROCEED DIRECT TO [position]` | WU | M | `position` (position) |
| UM75 | `WHEN ABLE PROCEED DIRECT TO [position]` | WU | M | `position` (position) |
| UM76 | `AT [time] PROCEED DIRECT TO [position]` | WU | M | `time` (time)<br/>`position` (position) |
| UM77 | `AT [position] PROCEED DIRECT TO [position]` | WU | M | `position1` (position)<br/>`position2` (position) |
| UM78 | `AT [altitude] PROCEED DIRECT TO [position]` | WU | M | `altitude` (altitude)<br/>`position` (position) |
| UM79 | `CLEARED TO [position] VIA [route clearance]` | WU | M | `position` (position)<br/>`routeClearance` (routeClearance) |
| UM80 | `CLEARED [route clearance]` | WU | M | `routeClearance` (routeClearance) |
| UM81 | `CLEARED [procedure name]` | WU | M | `procedureName` (procedureName) |
| UM82 | `CLEARED TO DEVIATE UP TO [distance offset] [direction] OF ROUTE` | WU | M | `distanceOffset` (distanceOffset)<br/>`direction` (direction) |
| UM83 | `AT [position] CLEARED [route clearance]` | WU | M | `position` (position)<br/>`routeClearance` (routeClearance) |
| UM84 | `AT [position] CLEARED [procedure name]` | WU | M | `position` (position)<br/>`procedureName` (procedureName) |
| UM85 | `EXPECT [route clearance]` | R | M | `routeClearance` (routeClearance) |
| UM86 | `AT [position] EXPECT [route clearance]` | R | M | `position` (position)<br/>`routeClearance` (routeClearance) |
| UM87 | `EXPECT DIRECT TO [position]` | R | M | `position` (position) |
| UM88 | `AT [position] EXPECT DIRECT TO [position]` | R | M | `position1` (position)<br/>`position2` (position) |
| UM89 | `AT [time] EXPECT DIRECT TO [position]` | R | M | `time` (time)<br/>`position` (position) |
| UM90 | `AT [altitude] EXPECT DIRECT TO [position]` | R | M | `altitude` (altitude)<br/>`position` (position) |
| UM91 | `HOLD AT [position] MAINTAIN [altitude] INBOUND TRACK [degrees] [direction] TURNS [leg type]` | WU | M | `position` (position)<br/>`altitude` (altitude)<br/>`degrees` (degrees)<br/>`direction` (direction)<br/>`legType` (legType) |
| UM92 | `HOLD AT [position] AS PUBLISHED MAINTAIN [altitude]` | WU | M | `position` (position)<br/>`altitude` (altitude) |
| UM93 | `EXPECT FURTHER CLEARANCE AT [time]` | R | M | `time` (time) |
| UM94 | `TURN [direction] HEADING [degrees]` | WU | M | `direction` (direction)<br/>`degrees` (degrees) |
| UM95 | `TURN [direction] GROUND TRACK [degrees]` | WU | M | `direction` (direction)<br/>`degrees` (degrees) |
| UM96 | `FLY PRESENT HEADING` | WU | M |  |
| UM97 | `AT [position] FLY HEADING [degrees]` | WU | M | `position` (position)<br/>`degrees` (degrees) |
| UM98 | `IMMEDIATELY TURN [direction] HEADING [degrees]` | WU | H | `direction` (direction)<br/>`degrees` (degrees) |
| UM99 | `EXPECT [procedure name]` | R | M | `procedureName` (procedureName) |
| UM100 | `AT [time] EXPECT [speed]` | R | M | `time` (time)<br/>`speed` (speed) |
| UM101 | `AT [position] EXPECT [speed]` | R | M | `position` (position)<br/>`speed` (speed) |
| UM102 | `AT [altitude] EXPECT [speed]` | R | M | `altitude` (altitude)<br/>`speed` (speed) |
| UM103 | `AT [time] EXPECT [speed] TO [speed]` | R | M | `time` (time)<br/>`speed1` (speed)<br/>`speed2` (speed) |
| UM104 | `AT [position] EXPECT [speed] TO [speed]` | R | M | `position` (position)<br/>`speed1` (speed)<br/>`speed2` (speed) |
| UM105 | `AT [altitude] EXPECT [speed] TO [speed]` | R | M | `altitude` (altitude)<br/>`speed1` (speed)<br/>`speed2` (speed) |
| UM106 | `MAINTAIN [speed]` | WU | M | `speed` (speed) |
| UM107 | `MAINTAIN PRESENT SPEED` | WU | M |  |
| UM108 | `MAINTAIN [speed] OR GREATER` | WU | M | `speed` (speed) |
| UM109 | `MAINTAIN [speed] OR LESS` | WU | M | `speed` (speed) |
| UM110 | `MAINTAIN [speed] TO [speed]` | WU | M | `speed1` (speed)<br/>`speed2` (speed) |
| UM111 | `INCREASE SPEED TO [speed]` | WU | M | `speed` (speed) |
| UM112 | `INCREASE SPEED TO [speed] OR GREATER` | WU | M | `speed` (speed) |
| UM113 | `REDUCE SPEED TO [speed]` | WU | M | `speed` (speed) |
| UM114 | `REDUCE SPEED TO [speed] OR LESS` | WU | M | `speed` (speed) |
| UM115 | `DO NOT EXCEED [speed]` | WU | M | `speed` (speed) |
| UM116 | `RESUME NORMAL SPEED` | WU | M |  |
| UM117 | `CONTACT [icao unit name] [frequency]` | WU | M | `icaoUnitName` (icaoUnitName)<br/>`frequency` (frequency) |
| UM118 | `AT [position] CONTACT [icao unit name] [frequency]` | WU | M | `position` (position)<br/>`icaoUnitName` (icaoUnitName)<br/>`frequency` (frequency) |
| UM119 | `AT [time] CONTACT [icao unit name] [frequency]` | WU | M | `time` (time)<br/>`icaoUnitName` (icaoUnitName)<br/>`frequency` (frequency) |
| UM120 | `MONITOR [icao unit name] [frequency]` | WU | M | `icaoUnitName` (icaoUnitName)<br/>`frequency` (frequency) |
| UM121 | `AT [position] MONITOR [icao unit name] [frequency]` | WU | M | `position` (position)<br/>`icaoUnitName` (icaoUnitName)<br/>`frequency` (frequency) |
| UM122 | `AT [time] MONITOR [icao unit name] [frequency]` | WU | M | `time` (time)<br/>`icaoUnitName` (icaoUnitName)<br/>`frequency` (frequency) |
| UM123 | `SQUAWK [beacon code]` | WU | M | `beaconCode` (beaconCode) |
| UM124 | `STOP SQUAWK` | WU | M |  |
| UM125 | `SQUAWK ALTITUDE` | WU | M |  |
| UM126 | `STOP ALTITUDE SQUAWK` | WU | M |  |
| UM127 | `REPORT BACK ON ROUTE` | R | M |  |
| UM128 | `REPORT LEAVING [altitude]` | R | M | `altitude` (altitude) |
| UM129 | `REPORT LEVEL [altitude]` | R | M | `altitude` (altitude) |
| UM130 | `REPORT PASSING [position]` | R | M | `position` (position) |
| UM131 | `REPORT REMAINING FUEL AND SOULS ON BOARD` | NE | H |  |
| UM132 | `CONFIRM POSITION` | NE | M |  |
| UM133 | `CONFIRM ALTITUDE` | NE | M |  |
| UM134 | `CONFIRM SPEED` | NE | M |  |
| UM135 | `CONFIRM ASSIGNED ALTITUDE` | NE | M |  |
| UM136 | `CONFIRM ASSIGNED SPEED` | NE | M |  |
| UM137 | `CONFIRM ASSIGNED ROUTE` | NE | M |  |
| UM138 | `CONFIRM TIME OVER REPORTED WAYPOINT` | NE | M |  |
| UM139 | `CONFIRM REPORTED WAYPOINT` | NE | M |  |
| UM140 | `CONFIRM NEXT WAYPOINT` | NE | M |  |
| UM141 | `CONFIRM NEXT WAYPOINT ETA` | NE | M |  |
| UM142 | `CONFIRM ENSUING WAYPOINT` | NE | M |  |
| UM143 | `CONFIRM REQUEST` | NE | M |  |
| UM144 | `CONFIRM SQUAWK` | NE | M |  |
| UM145 | `CONFIRM HEADING` | NE | M |  |
| UM146 | `CONFIRM GROUND TRACK` | NE | M |  |
| UM147 | `REQUEST POSITION REPORT` | NE | M |  |
| UM148 | `WHEN CAN YOU ACCEPT [altitude]` | NE | M | `altitude` (altitude) |
| UM149 | `CAN YOU ACCEPT [altitude] AT [position]` | AN | M | `altitude` (altitude)<br/>`position` (position) |
| UM150 | `CAN YOU ACCEPT [altitude] AT [time]` | AN | M | `altitude` (altitude)<br/>`time` (time) |
| UM151 | `WHEN CAN YOU ACCEPT [speed]` | NE | M | `speed` (speed) |
| UM152 | `WHEN CAN YOU ACCEPT [distance offset] [direction] OFFSET` | NE | M | `distanceOffset` (distanceOffset)<br/>`direction` (direction) |
| UM153 | `ALTIMETER [altimeter]` | R | M | `altimeter` (altimeter) |
| UM154 | `RADAR SERVICES TERMINATED` | R | M |  |
| UM155 | `RADAR CONTACT [position]` | R | M | `position` (position) |
| UM156 | `RADAR CONTACT LOST` | R | M |  |
| UM157 | `CHECK STUCK MICROPHONE [frequency]` | R | H | `frequency` (frequency) |
| UM158 | `ATIS [atis code]` | R | M | `atisCode` (atisCode) |
| UM159 | `ERROR [error information]` | NE | N | `errorInformation` (errorInformation) |
| UM160 | `NEXT DATA AUTHORITY [icao facility designation]` | NE | M | `icaoFacilityDesignation` (icaoFacilityDesignation) |
| UM161 | `END SERVICE` | NE | M |  |
| UM162 | `SERVICE UNAVAILABLE` | NE | M |  |
| UM163 | `[icao facility designation] [tp4 table]` | NE | M | `icaoFacilityDesignation` (icaoFacilityDesignation)<br/>`tp4Table` (tp4Table) |
| UM164 | `WHEN READY` | NE | M |  |
| UM165 | `THEN` | NE | M |  |
| UM166 | `DUE TO TRAFFIC` | NE | N |  |
| UM167 | `DUE TO AIRSPACE RESTRICTION` | NE | N |  |
| UM168 | `DISREGARD` | R | M |  |
| UM169 | `[free text]` | R | M | `freeText` (freeText) |
| UM170 | `[free text]` | R | H | `freeText` (freeText) |
| UM171 | `CLIMB AT [vertical rate] MINIMUM` | WU | M | `verticalRate` (verticalRate) |
| UM172 | `CLIMB AT [vertical rate] MAXIMUM` | WU | M | `verticalRate` (verticalRate) |
| UM173 | `DESCEND AT [vertical rate] MINIMUM` | WU | M | `verticalRate` (verticalRate) |
| UM174 | `DESCEND AT [vertical rate] MAXIMUM` | WU | M | `verticalRate` (verticalRate) |
| UM175 | `REPORT REACHING [altitude]` | R | M | `altitude` (altitude) |
| UM176 | `MAINTAIN OWN SEPARATION AND VMC` | WU | M |  |
| UM177 | `AT PILOTS DISCRETION` | NE | M |  |
| UM179 | `SQUAWK IDENT` | WU | M |  |
| UM180 | `REPORT REACHING BLOCK [altitude] TO [altitude]` | R | M | `altitude1` (altitude)<br/>`altitude2` (altitude) |
| UM181 | `REPORT DISTANCE [to/from] [position]` | NE | M | `toFrom` (toFrom)<br/>`position` (position) |
| UM182 | `CONFIRM ATIS CODE` | NE | M |  |

## Downlink Elements

| ID | Text | Response | Alert | Parameters |
|---|---|:-:|:-:|---|
| DM0 | `WILCO` | N | M |  |
| DM1 | `UNABLE` | N | M |  |
| DM2 | `STANDBY` | N | M |  |
| DM3 | `ROGER` | N | M |  |
| DM4 | `AFFIRM` | N | M |  |
| DM5 | `NEGATIVE` | N | M |  |
| DM6 | `REQUEST [altitude]` | Y | M | `altitude` (altitude) |
| DM7 | `REQUEST BLOCK [altitude] TO [altitude]` | Y | M | `altitude1` (altitude)<br/>`altitude2` (altitude) |
| DM8 | `REQUEST CRUISE CLIMB TO [altitude]` | Y | M | `altitude` (altitude) |
| DM9 | `REQUEST CLIMB TO [altitude]` | Y | M | `altitude` (altitude) |
| DM10 | `REQUEST DESCENT TO [altitude]` | Y | M | `altitude` (altitude) |
| DM11 | `AT [position] REQUEST CLIMB TO [altitude]` | Y | M | `position` (position)<br/>`altitude` (altitude) |
| DM12 | `AT [position] REQUEST DESCENT TO [altitude]` | Y | M | `position` (position)<br/>`altitude` (altitude) |
| DM13 | `AT [time] REQUEST CLIMB TO [altitude]` | Y | M | `time` (time)<br/>`altitude` (altitude) |
| DM14 | `AT [time] REQUEST DESCENT TO [altitude]` | Y | M | `time` (time)<br/>`altitude` (altitude) |
| DM15 | `REQUEST OFFSET [distance offset] [direction] OF ROUTE` | Y | M | `distanceOffset` (distanceOffset)<br/>`direction` (direction) |
| DM16 | `AT [position] REQUEST OFFSET [distance offset] [direction] OF ROUTE` | Y | M | `position` (position)<br/>`distanceOffset` (distanceOffset)<br/>`direction` (direction) |
| DM17 | `AT [time] REQUEST OFFSET [distance offset] [direction] OF ROUTE` | Y | M | `time` (time)<br/>`distanceOffset` (distanceOffset)<br/>`direction` (direction) |
| DM18 | `REQUEST [speed]` | Y | M | `speed` (speed) |
| DM19 | `REQUEST [speed] TO [speed]` | Y | M | `speed1` (speed)<br/>`speed2` (speed) |
| DM20 | `REQUEST VOICE CONTACT` | Y | M |  |
| DM21 | `REQUEST VOICE CONTACT [frequency]` | Y | M | `frequency` (frequency) |
| DM22 | `REQUEST DIRECT TO [position]` | Y | M | `position` (position) |
| DM23 | `REQUEST [procedure name]` | Y | M | `procedureName` (procedureName) |
| DM24 | `REQUEST [route clearance]` | Y | M | `routeClearance` (routeClearance) |
| DM25 | `REQUEST CLEARANCE` | Y | M |  |
| DM26 | `REQUEST WEATHER DEVIATION TO [position] VIA [route clearance]` | Y | M | `position` (position)<br/>`routeClearance` (routeClearance) |
| DM27 | `REQUEST WEATHER DEVIATION UP TO [distance offset] [direction] OF ROUTE` | Y | M | `distanceOffset` (distanceOffset)<br/>`direction` (direction) |
| DM28 | `LEAVING [altitude]` | N | M | `altitude` (altitude) |
| DM29 | `CLIMBING TO [altitude]` | N | M | `altitude` (altitude) |
| DM30 | `DESCENDING TO [altitude]` | N | M | `altitude` (altitude) |
| DM31 | `PASSING [position]` | N | M | `position` (position) |
| DM32 | `PRESENT ALTITUDE [altitude]` | N | M | `altitude` (altitude) |
| DM33 | `PRESENT POSITION [position]` | N | M | `position` (position) |
| DM34 | `PRESENT SPEED [speed]` | N | M | `speed` (speed) |
| DM35 | `PRESENT HEADING [degrees]` | N | M | `degrees` (degrees) |
| DM36 | `PRESENT GROUND TRACK [degrees]` | N | M | `degrees` (degrees) |
| DM37 | `LEVEL [altitude]` | N | M | `altitude` (altitude) |
| DM38 | `ASSIGNED ALTITUDE [altitude]` | N | M | `altitude` (altitude) |
| DM39 | `ASSIGNED SPEED [speed]` | N | M | `speed` (speed) |
| DM40 | `ASSIGNED ROUTE [route clearance]` | N | M | `routeClearance` (routeClearance) |
| DM41 | `BACK ON ROUTE` | N | M |  |
| DM42 | `NEXT WAYPOINT [position]` | N | M | `position` (position) |
| DM43 | `NEXT WAYPOINT ETA [time]` | N | M | `time` (time) |
| DM44 | `ENSUING WAYPOINT [position]` | N | M | `position` (position) |
| DM45 | `REPORTED WAYPOINT [position]` | N | M | `position` (position) |
| DM46 | `REPORTED WAYPOINT [time]` | N | M | `time` (time) |
| DM47 | `SQUAWKING [beacon code]` | N | M | `beaconCode` (beaconCode) |
| DM48 | `POSITION REPORT [position report]` | N | M | `positionReport` (positionReport) |
| DM49 | `WHEN CAN WE EXPECT [speed]` | Y | M | `speed` (speed) |
| DM50 | `WHEN CAN WE EXPECT [speed] TO [speed]` | Y | M | `speed1` (speed)<br/>`speed2` (speed) |
| DM51 | `WHEN CAN WE EXPECT BACK ON ROUTE` | Y | M |  |
| DM52 | `WHEN CAN WE EXPECT LOWER ALTITUDE` | Y | M |  |
| DM53 | `WHEN CAN WE EXPECT HIGHER ALTITUDE` | Y | M |  |
| DM54 | `WHEN CAN WE EXPECT CRUISE CLIMB TO [altitude]` | Y | M | `altitude` (altitude) |
| DM55 | `PAN PAN PAN` | N | H |  |
| DM56 | `MAYDAY MAYDAY MAYDAY` | N | H |  |
| DM57 | `[remaining fuel] OF FUEL REMAINING AND [remaining souls] SOULS ON BOARD` | N | H | `remainingFuel` (remainingFuel)<br/>`remainingSouls` (remainingSouls) |
| DM58 | `CANCEL EMERGENCY` | N | H |  |
| DM59 | `DIVERTING TO [position] VIA [route clearance]` | N | M | `position` (position)<br/>`routeClearance` (routeClearance) |
| DM60 | `OFFSETTING [distance offset] [direction] OF ROUTE` | N | M | `distanceOffset` (distanceOffset)<br/>`direction` (direction) |
| DM61 | `DESCENDING TO [altitude]` | N | M | `altitude` (altitude) |
| DM62 | `ERROR [error information]` | N | N | `errorInformation` (errorInformation) |
| DM63 | `NOT CURRENT DATA AUTHORITY` | N | M |  |
| DM64 | `[icao facility designation]` | N | M | `icaoFacilityDesignation` (icaoFacilityDesignation) |
| DM65 | `DUE TO WEATHER` | N | N |  |
| DM66 | `DUE TO AIRCRAFT PERFORMANCE` | N | N |  |
| DM67 | `[free text]` | N | M | `freeText` (freeText) |
| DM68 | `[free text]` | Y | H | `freeText` (freeText) |
| DM69 | `REQUEST VMC DESCENT` | Y | M |  |
| DM70 | `REQUEST HEADING [degrees]` | Y | M | `degrees` (degrees) |
| DM71 | `REQUEST GROUND TRACK [degrees]` | Y | M | `degrees` (degrees) |
| DM72 | `REACHING [altitude]` | N | M | `altitude` (altitude) |
| DM73 | `[version number]` | N | M | `versionNumber` (versionNumber) |
| DM74 | `MAINTAIN OWN SEPARATION AND VMC` | N | M |  |
| DM75 | `AT PILOTS DISCRETION` | N | M |  |
| DM76 | `REACHING BLOCK [altitude] TO [altitude]` | N | M | `altitude1` (altitude)<br/>`altitude2` (altitude) |
| DM77 | `ASSIGNED BLOCK [altitude] TO [altitude]` | N | M | `altitude1` (altitude)<br/>`altitude2` (altitude) |
| DM78 | `AT [time] [distance] [to/from] [position]` | N | M | `time` (time)<br/>`distance` (distance)<br/>`toFrom` (toFrom)<br/>`position` (position) |
| DM79 | `ATIS [atis code]` | N | M | `atisCode` (atisCode) |
| DM80 | `DEVIATING [distance offset] [direction] OF ROUTE` | N | M | `distanceOffset` (distanceOffset)<br/>`direction` (direction) |
