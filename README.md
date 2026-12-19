<img width="1483" height="389" alt="bof3ext_logo" src="https://github.com/user-attachments/assets/0214f150-608c-477e-963b-3e009b8176d6" />



# Breath of Fire 3 Extended

<br>

## What is this?

BoF3Ext is a replacement ddraw.dll for the Chinese PC port of Breath of Fire III. Its main goals are to fix bugs, translate the game into English, and make the PC port run on modern hardware and operating systems.

## What does it do?

As of the time of writing, BoF3Ext translates the majority of the game into English and fixes numerous bugs (like missing sprites in some menus, audio issues, missing visuals, etc.). It also allows basic texture replacement, which is currently being used to load HD textures for the main title screen, and replaces the default bitmap font with an external TrueType font that is rendered at the window's resolution and that allows us to display more text on screen and remove abbreviations in item, enemy, and spell names. Localisation is also supported, with current languages being US English, UK English, German, French, Spanish, and Italian, with modified versions (_ext variants) that make better use of the available screen space. Widescreen support should also be fully complete, but please report any issues you come across.

## What is planned for the future?

There are plans to implement a modding API, beyond simple file replacement. Nothing has been decided in regards to this, yet.

## Where can I download it?

You can either compile BoF3Ext yourself using Visual Studio 2022, or grab the latest stable from Releases.

## How do I install it?

If you are using a pre-built release of BoF3Ext, just extract the .7z archive directly into the folder where Breath of Fire III is installed.

If you choose to compile BoF3Ext yourself, you will need to copy over the compiled `ddraw.dll`, `bof3ext.dll`, `bof3ext.json`, and `loader.cfg` files to your Breath of Fire III installation folder. You should then download the resource files that contain all of the translated text from the [BoF3Ext_Resources repo](https://github.com/TheRealBiggs/bof3ext_resources) and place them in a folder titled `/NewData/` in your BoF3 installation folder.

## How do I uninstall it?

Delete `ddraw.dll` from your Breath of Fire III installation folder, or remove the `bof3ext.dll` entry in `loader.cfg`.

## What are all these files?

* `ddraw.dll` is a proxy DLL for the original DirectDraw library that is part of Microsoft's legacy DirectX runtime. By using a local DLL file with the same name, we can force bof3.exe to load our code, allowing us to inject hooks into the game. These hooks change how the code in the game works so that we can do things like loading text from external files. `ddraw.dll` itself does not apply any hooks and is simply a loader for other DLLs.
* `bof3ext.dll` is the main part of BoF3Ext and contains all of the code and hooks.
* `bof3ext.json` is the configuration file for BoF3Ext. With it, you can set the window size and render resolution scale, enable or disable the console in debug builds, and enable texture dumping if you plan to replace ingame textures.
* `loader.cfg` is a line-separated file that tells `ddraw.dll` which DLLs to load. By default, this file only includes `bof3ext.dll`, but other DLLs (like SpecialK) can be added to this list.
* `/NewData/` is a folder that contains all of the replacement data, including translated text, new HD textures for the title screen, and a new font.

## How can I help?

You can contribute to BoF3Ext in many ways!

* Tackle any of the current [issues](https://github.com/TheRealBiggs/bof3ext/issues).
* Contribute to the reverse-engineering effort that makes this work possible.
* Help with making HD versions of text-based UI elements in the [BoF3Ext_Resources repo](https://github.com/TheRealBiggs/bof3ext_resources).
* Help test development releases and report any issues you may find.
* Show your support by sharing a link to this repo with your friends, or by buying me a coffee on [ko-fi](https://ko-fi.com/therealbiggs)!
