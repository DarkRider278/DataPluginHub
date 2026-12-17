# DataPluginHub

A modular, plugin-based .NET framework for retrieving, processing, and distributing data from various sources.

The hub is a WPF application (.NET 8) that loads plugins at runtime. Each plugin is a WPF user control with its own tab and persisted settings, and can be reached by name over a simple TCP protocol or from other plugins.

## Architecture

| Project | Purpose |
|---|---|
| `DataPluginHub` | Host application: plugin loading, TCP server, subscriptions, logging, settings persistence |
| `PluginInterface` | `IPlugin` and the `PluginBase` base class every plugin derives from |
| `InterfaceVizSMDistributor` | Shared interface so other plugins can send data through the Viz SM Distributor |
| `Plugin*` | The individual plugins (see below) |
| `PluginTemplate` | Minimal starting point for a new plugin |

How it works:

- **Discovery:** the hub scans the sub-folders of its own directory for DLLs that reference `PluginInterface`. Each plugin lives in its own folder and is loaded in its own assembly load context. Folders starting with `_` are ignored.
- **Identity:** every plugin has a unique, upper-case `PluginName` (at least 3 characters) used in the TCP protocol. If two plugins share a name, set another one in `<plugin>.dll.ini` (`PLUGINNAME==...`).
- **Settings:** controls tagged `Tag="s_<name>"` are saved to and restored from `setting.ini` in the plugin folder.
- **Communication:** TCP clients call `GETDATA` / `SETDATA` on a plugin or `SUBSCRIBE` to its published data. Plugins talk to each other via `GetPlugin(name)` or `OnInterDataTrigger(target, data)`.

## Plugins

### BlueRobin (belongs together)

| Plugin | Name | Role |
|---|---|---|
| `PluginBlueRobin` | `BLUEROBIN` | Sender: reads heart-rate data from a BlueRobin receiver device and publishes it over NetMQ (ZeroMQ publisher socket). |
| `PluginBlueRobinReciever` | `BLUEROBINREC` | Receiver: subscribes to that stream and passes the values on to Viz and to subscribed clients. |

Run the sender on the machine with the hardware and the receiver wherever the data is consumed.

### Election (belongs together)

| Plugin | Name | Role |
|---|---|---|
| `PluginElectionConfig` | `ELECTIONCONFIG` | Edits the shared party/candidate configuration (IDs, names, logos/photos, colors) and stores it in `basicSettingsInclColortable.xml`. |
| `PluginElectionFileWatcher` | `ELECTIONFILEWATCHER` | Watches incoming result files, computes results and percentages, and sends them to Viz via the Viz SM Distributor. |
| `PluginElectionDataConverter` | `DATACONVERTER` | Converts election result data into the downstream format (`SETDATA\|DATACONVERTER\|CONVERT`). |
| `PluginElectionDisplay` | `ELECTIONDISPLAY` | Shows the current results per region in a grid. Receives data from the converter through the hub's internal channel. |

### Other plugins

| Plugin | Name | Description |
|---|---|---|
| `PluginVizSMDistributor` | `VIZSMDISTRIBUTOR` | Sends shared-memory commands to Viz machines. Command: `POOL###KEY###VALUE` (pool 1-4, 0 = all). |
| `PluginGoalAlarm` | `GOALALARM` | Forwards `SETDATA\|GOALALARM\|<key>!<value>` to the Viz SM Distributor as `TA_<key>`. |
| `PluginQuotenDownloader` | `QUOTENDL` | Downloads odds via GraphQL and exports them as `quoten.txt`, with a "rapid update" mode within configured time spans. `GETDATA\|QUOTENDL\|ODDS`. |
| `PluginSoccerDataDownloader` | `SOCCERDATA` | Loads soccer match, team, player and standings data, exports XML/CSV/CP files, and shows VAR and game events from a RabbitMQ push service. |
| `PluginBBStatsDownloaderAUT` | `BBSTATDLAUT` | Downloads basketball statistics. `GETDATA` keys: `TEAMSTAT`, `LDPOINT`, `LDREBOUNDS`, `LDASSISTS`, `LDBLOCKS`, `STATA`, `STATB`. |
| `PluginAutoProjectArchive` | `AUTOPROJECTARCHIVE` | Zips project folders to a destination folder and uploads the archive to the cloud. Command line: `ARCHIVE`. |

Plugins rely on external systems (RabbitMQ, Viz, HTTP APIs, hardware) that are not part of this repository.


## Getting started

Requirements: Windows and the .NET 8 SDK or later.

```powershell
dotnet build DataPluginHub.sln -c Debug
```

Output goes to `bin80\` (Debug) or `binRelease80\` (Release). The hub is `DataPluginHub.exe`; each plugin builds into its own sub-folder. Plugin loading is logged to `log\DataProvider.log`.

## Command line

```
DataPluginHub [/LP pluginfolder] [/SERVERSTART] [/EXC pluginname para] [/CLOSE [msg]] [/PINFO]
```

| Option | Description |
|---|---|
| `/LP <folder>` | Only load the plugin from this folder (repeatable). |
| `/SERVERSTART` | Start the TCP server. |
| `/EXC <plugin> <para>` | Execute a plugin command at startup. Separate parameters with `###`. |
| `/CLOSE [msg]` | Close the hub after execution. |
| `/PINFO` | Print plugin information. |

## TCP protocol

The server listens on the configured port (default `21000`). Messages have the form `CMD|PLUGIN|PARA1|PARA2|...`.

| Command | Description |
|---|---|
| `GETDATA\|<plugin>\|...` | Returns the plugin's answer; unknown plugins return `ERROR\|GETDATA\|<plugin>\|Plugin not found`. |
| `SETDATA\|<plugin>\|<payload>` | Passes the payload to the plugin. |
| `SUBSCRIBE\|<plugin>` / `UNSUBSCRIBE\|<plugin>` | Start or stop receiving a plugin's published data. |
| `SETNAME\|<name>` | Name the client in the hub's client list. |
| `ECHO\|<text>` / `PING` | Echo the text or return the current time. |
| `EXIT` | Disconnect. |

The server has no authentication; use it only on a trusted network.

## Writing a plugin

1. Copy `PluginTemplate` and rename folder, project, namespace and class.
2. Derive from `PluginBase` and override what you need: `Init`, `Close`, `GetData`, `SetData`, `InternData`, `GetPluginInfo`, `GetSettings`, `SetSettings`.
3. Set a unique upper-case plugin name and a description.
4. Tag controls that should persist with `Tag="s_<name>"`.
5. Publish data with `OnDataTrigger`, message other plugins with `OnInterDataTrigger`, and log with the `LogMessage*` helpers.

## Tests

```powershell
dotnet test DataPluginHub.sln
```

- Every plugin has a project `Tests\<Plugin>.Tests` (xUnit) with smoke tests: plugin name, `GetPluginInfo`, settings round trip, tolerant `SetSettings`, and log events.
- Plugins with isolated logic (election `GKZData`, basketball data classes, rapid-time spans and odds, soccer export data) have additional unit tests.
- `Tests\PluginTestSupport` holds the shared base class and an STA helper.

Behavior that needs external systems (RabbitMQ, Viz, hardware) is not covered.

## Repository layout

```
DataPluginHub.sln
DataPluginHub/               host application
PluginInterface/             plugin base class and interfaces
InterfaceVizSMDistributor/   Viz distributor interface
Plugin*/ Plugin*/            plugins
Tests/                       test projects
```
