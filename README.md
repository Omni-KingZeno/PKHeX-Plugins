# PKHeX-Plugins-Zeno
[![License: MIT](https://img.shields.io/badge/License-MIT-yellow.svg)](https://opensource.org/licenses/MIT)
![GitHub Downloads (all assets, all releases)](https://img.shields.io/github/downloads/Omni-KingZeno/PKHeX-Plugins/total)

## Support Server
Please refer to the [Wiki](https://github.com/Omni-KingZeno/PKHeX-Plugins/wiki) first for usage information and help, as most queries are answered there. If you have looked and need additional help, you can join the dedicated Discord server for this mod!

[<img src="https://canary.discordapp.com/api/guilds/1581074858270523495/widget.png?style=banner2">](https://discord.gg/56cWRKEAX3)

## About  
This project uses `PKHeX.Core` and PKHeX's `IPlugin` interface to add enhancements to the PKHeX program, namely **Auto**mated **Mod**ifications to simplify creation of legal Pokémon.

This Fork is owned by [@Omni-KingZeno](https://github.com/Omni-KingZeno)<br>
The Original Fork is owned by [@santacrab2](https://github.com/santacrab2) (Discord: santacrab)<br>
The original project is owned by [@architdate](https://github.com/architdate) (Discord: thecommondude) and [@kwsch](https://github.com/kwsch) (Discord: kwsch).

## Installation and Usage
If you are trying to install the plugin, follow these instructions on the Wiki. The Wiki also documents other features of the program.
https://github.com/Omni-KingZeno/PKHeX-Plugins/wiki/Installing-PKHeX-Plugins

Prebuilt releases for this fork are automatically published from the `Zen` branch on [GitHub Releases](https://github.com/Omni-KingZeno/PKHeX-Plugins/releases).

## Fork Features & Enhancements
This fork builds on upstream `PKHeX-Plugins` with the following additions and fixes on the `Zen` branch:

### Simplified Batch Commands
- Write batch instructions using natural `Key: Value` syntax (spaces allowed in keys, e.g. `Relearn Moves:`).
- Built-in key aliases: `Height` (`HeightScalar`), `Weight` (`WeightScalar`), `Size` (`Scale`), `HyperTrained` (`HyperTrainFlags`), `Mark` (`RibbonMark`), and `Sweet` (`FormArgument`).
- Value shorthands: `All` (`$suggestAll`), `None` (`$suggestNone`), `Suggest` (`$suggest`), `Yes`/`No` (mapped to `1`/`0` for `HyperTrainFlags` and `true`/`false` otherwise), Alcremie sweet names (`strawberry`, `berry`, `love`, `star`, `clover`, `flower`, `ribbon`), and size/scalar labels (`XXXS`–`XXXL`, using SV-specific ranges for `Scale`).
- Exported set summaries include `Egg: Yes` when generating egg templates.

### Expanded Living Dex Suite
- **Generate Living Egg Dex**: Dedicated menu item (`Tools > Auto Legality Mod`) supporting both `IncludeForms` and `IncludeGenderVariants`.
- **`IncludeGenderVariants` setting**: Plugin Settings toggle for Living Dex, Transfer Living Dex, and Living Egg Dex covering all 98 species with non-form visual gender differences (including form-aware Hisuian Sneasel).
- **Transfer Living Dex improvements**: Validates destination `TransferVersion` before running and verifies generated form availability in both source and destination games.
- **Live Progress Bar & Cancellation (`ALMStatusBar`)**: Displays progress against the exact in-game (or transferable) species count with an atomic counter and supports canceling mid-generation via `CancellationToken` without spurious cancel prompts on completion.

### Legality, Generation & Quality-of-Life Improvements
- Ability availability validation during Showdown set legality analysis.
- Support for HOME-remapped SWSH met location filters (`~=Location=59994..60000`) during encounter filtering.
- `Pumpkaboo`/`Gourgeist` `Super`/`Jumbo` form preservation across Gen 6–9a, Gen 3/4 `PID-Nature` preservation, and Gen 2 gender/shiny preservation.
- Thread-safe `RegenSet` construction and `SetRaidShiny` loop guard (prevents hangs on `Shiny.Never`).
- Legends: Z-A (`Gen9a`) encounter-move and partial moveset handling (with pre-HOME ZA form restrictions removed).
- **`SimpleHexEditor`**: `Ctrl+Click` on **Update** writes bytes live without closing the dialog (guarded against null bot / zero address).
- **Automated Releases**: Pushes to `Zen` automatically build and publish/update GitHub Releases using `<Version>` in `Directory.Build.props`.

## Building  (Developers Only)
This project requires an IDE that supports compiling .NET based code, such as Visual Studio 2026, and the [.NET 10.0 SDK](https://dotnet.microsoft.com/en-us/download/dotnet/10.0).

**Regular Builds**  
Regular builds will usually succeed unless there are changes that are incompatible with the NuGet [PKHeX.Core](https://www.nuget.org/packages/PKHeX.Core) package dependency specified in the `.csproj` files of the projects. If building fails, use the bleeding edge method instead.

- Clone the PKHeX-Plugins repository using: `$ git clone -b Zen https://github.com/Omni-KingZeno/PKHeX-Plugins.git`.
- Right-click on the solution and click `Rebuild All`.
- These DLLs should be placed into a `plugins` directory where the PKHeX executable is.
   - The compiled DLL `AutoModPlugins.dll` for AutoLegality will be in the `AutoLegalityMod\bin\Release\net10.0-windows` directory.

**Bleeding Edge Builds**  
This fork's automated `Zen` builds: [GitHub Releases](https://github.com/Omni-KingZeno/PKHeX-Plugins/releases)  
Upstream `cherrytree` nightly build: [PKHeX-Plugins.zip](https://nightly.link/santacrab2/PKHeX-Plugins/workflows/build/cherrytree/PKHeX-Plugins.zip)

- Clone the PKHeX repository using: `$ git clone https://github.com/kwsch/PKHeX.git`.
- Clone the PKHeX-Plugins repository using: `$ git clone -b Zen https://github.com/Omni-KingZeno/PKHeX-Plugins.git`.
- Open the PKHeX solution, change your environment to `Release`, right-click on the `PKHeX.Core` project, and click `Rebuild` to build the project.
- Open the PKHeX-Plugins solution and right-click to `Restore NuGet Packages`.
- Next, replace the most recent NuGet packages with the newly-built `PKHeX.Core.dll` files.
   - Copy the `PKHeX.Core.dll` file located in `PKHeX.Core\bin\Release\net10.0` to the following folder with the most recent date:
       * `C:\Users\%USERNAME%\.nuget\packages\pkhex.core\YY.MM.DD\lib\net10.0`
- Right click the PKHeX-Plugins solution and `Rebuild All`. This should build the mod with the latest `PKHeX.Core` version so that it can be used with the latest commit of PKHeX.
- The compiled DLLs will be in the same location as with the regular builds. 

## Usage  
To use the plugins:
- Create a folder named `plugins` in the same directory as PKHeX.exe.
- Put the compiled plugins from this project in the `plugins` folder. If you downloaded the plugins from online, you will need to unblock them.
- Start PKHeX.exe.
- The plugins should be available for use in `Tools > Auto Legality Mod` drop-down menu.

## Contributing
To contribute to the repository, you can submit a pull request to the repository. Try to follow a format similar to the current codebase. All contributions are greatly appreciated! If you would like to discuss possible contributions without using GitHub, please contact us on the support server above. 

Please ensure you run the unit tests prior to submitting a pull request to the repository. 

## Credits
**Original Repository Owners**
- [architdate (thecommondude)](https://github.com/architdate)
- [kwsch (Kurt)](https://github.com/kwsch)
- [santacrab2 (santacrab)](https://github.com/santacrab2)

**Credit must be given where due...**
- [@kwsch](https://github.com/kwsch) for providing the IPlugin interface in PKHeX, which allows loading of this project's Plugin DLL files. Also for the support provided in the support server.
- [@architdate](https://github.com/architdate) for the creation of the original repository and maintaining it for many years.
- [@santacrab2](https://github.com/santacrab2) for maintaining a functional fork up to date with the latest PKHeX repository.
- [@berichan](https://github.com/berichan) for adding USB-Botbase support to LiveHeX.
- [@soopercool101](https://github.com/soopercool101) for many improvements to Smogon StrategyDex imports and various other fixes.
- [@Lusamine](https://github.com/Lusamine) for all the help with stress testing the code with wacky sets!
- [@ReignOfComputer](https://github.com/ReignOfComputer) for the sets found in [RoCs-PC](https://github.com/ReignOfComputer/RoCs-PC) which are used for unit testing.
- TORNADO for help with test cases.
- [@Rino6357](https://github.com/Rino6357) and [@crzyc](https://github.com/crzyc) for initial help with the Wiki.
- [@hp3721](https://github.com/hp3721) for help with adding localization based on PKHeX's implementation.
- [@Bappsack](https://github.com/Bappsack) for his help on Discord in voice chats!
- [@chenzw95](https://github.com/chenzw95) for help with integration.
- [@BernardoGiordano](https://github.com/BernardoGiordano) for many ideas on improving speed.
- [@olliz0r](https://github.com/olliz0r) for developing and maintaining `sys-botbase` as well which is necessary for LiveHeX to work.
- [@SteveCookTU](https://github.com/SteveCookTU) and [@olliz0r](https://github.com/olliz0r) for [LedyLib](https://github.com/olliz0r/Ledybot/tree/master/LedyLib) from which a lot of the NTR processing code is liberally referenced.
- [@fishguy6564](https://github.com/fishguy6564) for creating `USB-Botbase` (by extending sys-botbase).
- [FlatIcon](https://www.flaticon.com/) for their icons. Author credits (Those Icons, Pixel perfect).
- [Project Pokémon](https://github.com/projectpokemon/) for their Mystery Gift Event Gallery.
- And all the countless users who have helped improve this project with ideas and suggestions!
  
<div align="center">
  <img src="https://hitscounter.dev/api/hit?url=https%3A%2F%2Fgithub.com%2FOmni-KingZeno%2FPKHeX-Plugins&label=Views&icon=github&color=%236f42c1&message=&style=flat&tz=US%2FEastern">
</div>
