### 1.2.1 - 12/01/2026
- Fixed the sound notification not retrying when the sound prefab or its audio clip was not available yet, so it now plays once the prefab can be resolved
- Fixed a failed sound prefab lookup being cached for the rest of the session, so a prefab that becomes available later still plays
- Fixed a slot read error skipping the remaining slots for that check
- Reduced memory allocations while checking cooking stations for finished food

### 1.2.0 - 11/29/2026
- Added sound notifications when food is finished cooking
- Added new config options for sound notifications
	- Number of times to play the sound
	- Time between sound notifications
	- Sound file to play when food is finished cooking
- Added basic error logging for sound notifications
	- Prefab not found
	- Prefab has no sound file associated
- Config options are read while the game runs, so every option can be changed or disabled from the config manager without restarting the game

### 1.1.1 - 10/28/2026
- Upgrade BepInEx requirement to 5.4.2360

### 1.1.0 - 10/25/2026
- Added support for modded cooking stations
- Added configuration options

### 1.0.1 - 10/24/2026
- Nothing

### 1.0.0 - 10/24/2026
- Initial release of the project
- Prevents food from burning regardless of where it is cooked
