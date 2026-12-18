# WolfMap

**A Wolfenstein 3D resource and map viewer**

WolfMap is a WPF application written in C# that allows you to explore the original game resources from **Wolfenstein 3D Shareware Version 1.0 (May 5, 1992)**.

The application reads the original game data files directly and lets you examine maps and game resources.

## Screenshot

![WolfMap Main Window](Screenshots/WolfMap_MainWindow.png)

## Features

- Browse the original Wolfenstein 3D maps.
- View wall textures.
- Explore sprites and other graphics.
- Browse game sounds.
- Select and display different game levels.
- Read original game data directly from the WL1 files.

## Requirements

- Windows
- Visual Studio (to build the source project).
- 7-Zip (required for automatic game data installation).

[Download 7-Zip](https://www.7-zip.org/)

## Game Data Files

WolfMap requires the following original Wolfenstein 3D Shareware Version 1.0 files:

| File | MD5 |
|---|---|
| `VSWAP.WL1` | `50AEBC9EDC2DE0C0A4622A7A59AE2097` |
| `MAPHEAD.WL1` | `ED41668F5F1AF0C9BCF0464961B9E4CD` |
| `MAPTEMP.WL1` | `75668C68D30CE3B5D3C3BE8354201A7A` |

These checksums identify the original files dated May 5, 1992.

### Download and Install

1. Click **Download v1.0** in WolfMap to open the download page.
2. Download the Wolfenstein 3D Shareware Version 1.0 ZIP archive.
3. Click **Install ZIP** in WolfMap.
4. Select the downloaded ZIP file.
5. WolfMap uses 7-Zip to extract the required files.
6. The three files are checked against their original MD5 checksums.
7. If all checks succeed, the files are installed automatically.

The resulting folder structure is:

```text
WolfMap.exe
Wolf3DData/
    VSWAP.WL1
    MAPHEAD.WL1
    MAPTEMP.WL1
```

Download source:

[Wolfenstein 3D – DOS Games Archive](https://www.dosgamesarchive.com/download/wolfenstein-3d/)

**Note:** The download source is an external archive and is not an official id Software download site.

**Important:** After the installation has completed successfully, close and restart WolfMaps. The program needs to be restarted to detect and load the newly installed data files.

## License and Copyright

WolfMap source code is released under the MIT License.

Wolfenstein 3D and its original game data, graphics, sounds and other assets are the property of their respective copyright holders, including id Software.

The original game data files are not included in this repository. Users must obtain their own copy of the original shareware files.

WolfMap is an independent project and is not affiliated with or endorsed by id Software.
