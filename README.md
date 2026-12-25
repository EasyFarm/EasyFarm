### EasyFarm
General purpose farming tool for Final Fantasy XI. 

![EasyFarm GUI](https://cloud.githubusercontent.com/assets/5349608/18617645/662f66d8-7da2-11e6-8039-af1f54a52dcb.png)

#### EasyFarm is Free Software
[![GPLv3](http://www.gnu.org/graphics/gplv3-127x51.png)](https://www.gnu.org/philosophy/free-sw.html)

EasyFarm is free software produced under the GPLv3 license with the goal of producing a first class automation software for Final Fantasy XI that is freely accessible to everyone. 

#### Powered by FFXI.Memory
EasyFarm reads the game through FFXI.Memory, a managed library with the same API shape as the EliteMMO API it replaces. No EliteMMO binaries are needed any more.

#### Project Status
Development has slowed, and mostly happens on the weekends.

#### Features
* Advanced Mob Filtering 
* Aggro Detection
* Self Healing
* Persistent Settings
* Customizable Player Actions
* (planned) New Farming Modes (FoV, GoV, Dynamis) 
* (planned) Trust / Adventuring NPCs
* (planned) Detection Avoidance
* (planned) Inventory Control 

#### Requirements
* Windows and the retail Final Fantasy XI client
* Windower 4 (Ashita is not supported)
* [.NET 10 Desktop Runtime](https://dotnet.microsoft.com/download/dotnet/10.0), **x86** version, even on 64-bit Windows
* Administrator rights, needed to read the game's memory

#### Chat Addon
Actions with a chat trigger, and recovering from "Unable to see" messages, need the EasyFarm addon. Everything else works without it.

Copy the `addons/EasyFarm` folder next to `EasyFarm.exe` into `Windower4/addons`. EasyFarm loads the addon when you select a character.

#### Upgrading From 1.x
Existing `.eup` settings and `.ewl` routes still load. Copy them next to the new `EasyFarm.exe`.

#### Tutorials
Visit the [tutorials](https://github.com/EasyFarm/EasyFarm/wiki) page for more information on setting up the program. 

#### Support
There's a few ways you can ask questions about the program or make suggestions to improve it. No option is preferred over the others so feel free to shoot me an email directly if you'd like! ^^;
* [EliteMMO Forums](http://www.elitemmonetwork.com/forums/viewtopic.php?f=10&t=394&sid=8152260e9de28e6e0a8319cae7701bd0)
* [Github Issues](https://github.com/EasyFarm/EasyFarm/issues)

#### Want to contribute?
Anyone can contribute to the project. Do your best to test the code, and I'll add in your contribution! Contributions to the tutorial section are highly welcomed! 

I'm not strict when it comes to program design or automated testing; code quality and test coverage can be improved over time. I welcome anyone to contribute to the project no matter what level of experience.

#### Repository Layout
* `src/EasyFarm/` - the WPF application
* `src/MemoryAPI/` - the game access used by the application, on top of FFXI.Memory
* `tests/EasyFarm.Tests/` - automated tests
* `WindowerAddon/` - the chat addon for Windower
* [CHANGELOG.md](CHANGELOG.md) and [TODO.md](TODO.md) - what changed and what is planned

#### Building The Project
Install the .NET 10 SDK and clone FFXI.Memory next to this repository:

```
repos/
  EasyFarm/
  FFXI.Memory/
```

Then, from the EasyFarm folder:

```
dotnet build EasyFarm.slnx
dotnet test EasyFarm.slnx
```

The tests do not need the game.

#### Special Thanks!

* The FFEVO Team for producing the previous memory reading api this program could not operate without.

* Atom0s and EliteMMO for producing the EliteMMO API, which powered this program for years. 

* The Windower Team for producing the Windower client and resource files which make using the program a whole lot easier. 

* The DarkStar project for providing invaluable insight into the underlying workings of the game. 

* And of course the community which has made all this possible through their suggestions and feedback (and the occasional thank you) which makes working on this program a joy! 

#### FAQ

##### Does the program detect aggro?
* Yes and no. The program detects monsters in a aggressive state but cannot distinguish between aggressive and linking behaviors. 

##### My character will not stop running. What should I do?
1. Select your character with the Select Character button
1. Navigate to the Routes tab. 
1. Click the Reset Character button. 

##### Why is the program not targeting mobs correctly or not at all?
* Try turning off the in-game auto target feature.

##### Why does the view switch to first person?
* EasyFarm steers in first person, where the character runs in the direction it faces. It stays in first person when it stops; press numpad 5 to switch back.

##### Why are there no targets in my battlefield?
* In some instanced wave battlefields the game does not expose monsters the way it does elsewhere, and EasyFarm cannot recognize them.
