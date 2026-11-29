# NoFoodBurn
This mod is designed to enhance the cooking experience in Valheim by ensuring that food is never burned and turned into coal.
Also adds a sound notification when food is finished cooking. This mod works for any place where food needs to be cooked, including ovens, and modded cooking stations.
It is compatible with all food types, including modded ones.
___
# Configuration
The mod provides several configuration options to customize its behavior:

| Option | Description | Default Value |
|--------|-------------|---------------|
| `Stations.WoodenCookingStation` | Toggles anti-burn protection for wooden cooking stations. | `true` |
| `Stations.IronCookingStation` | Toggles anti-burn protection for iron cooking stations. | `true` |
| `Stations.StoneOven` | Toggles anti-burn protection for stone ovens. | `true` |
| `Stations.ModdedStations` | Toggles anti-burn protection for modded cooking stations. | `true` |
| `AudioNotification.EnableNotification` | Toggles sound notifications when food is finished cooking. | `true` |
| `AudioNotification.MaxPlayCount` | Sets the number of times the sound notification will play. | `3` |
| `AudioNotification.RepeatInterval` | Sets the delay in seconds between repeated sound notifications. | `10.0` |
| `AudioNotification.SoundPrefab` | Sets the name of the built-in Valheim sound effect to play. | `sfx_firework_explode` |

All options are read while the game is running, so changing or disabling one in the in-game configuration manager (F1 > Configuration manager) takes effect immediately, including for stations that are already cooking. No restart is needed.
___
# Install
###### Using a Mod Manager to search for the mod is recommended for automatic updates, but you can also install manually.
### Direct
1. Download the [latest](https://github.com/Wanheda407/NoFoodBurn/releases/latest) `NoFoodBurn.dll` from the releases section.
2. Place the file in your Valheim `BepInEx/plugins` folder.
### Mod Manager
###### Search for "NoFoodBurn" in your mod manager of choice or follow below to import as .zip
1. Download the [latest](https://github.com/Wanheda407/NoFoodBurn/releases/latest) `Release.zip` from the releases section.
2. Navigate to the import mod section of your mod manager and select the .zip file you downloaded.
	- Usually in settings somewhere.
		- r2modman: Settings > Profile > Import Local Mod

#### If you install the mod from the .dll or .zip you will need to update the mod manually when a new version is released. If you install the mod from a mod manager search, it will handle updates for you.
___
# Build from source
1. Clone the repository.
2. Open the solution in Visual Studio.
3. Change configuration to Release.
4. Build the solution.
5. Copy the resulting .dll from `NoFoodBurn\build\Release` to your Valheim `BepInEx/plugins` folder.

## Contributing
Any contributions to this project are welcome. If you would like to contribute, please leave an issue or fork the repository on Github and submit a pull request. 
