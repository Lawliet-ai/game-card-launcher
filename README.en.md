# PlayCart Companion

[简体中文](README.md) · **English**

**PlayCart Companion** provides the Windows launcher and NFC reader setup guide for the **PlayCart 3D-printed game cartridge kit**. Print the cartridges and reader enclosure, embed a thin NFC tag in each cartridge, and install the reader board in the enclosure. Once a game is bound, inserting its cartridge sends a launch request to Windows.

![A photograph of several 3D-printed game cartridges](assets/gallery/printed-cartridge-lineup.jpg)

## Download

[Download the portable Windows ZIP](https://github.com/Lawliet-ai/game-card-launcher/releases/latest/download/GameCardLauncher-Windows.zip) · [All releases](https://github.com/Lawliet-ai/game-card-launcher/releases)

The current Windows app interface is in Simplified Chinese. The guide below includes the button labels you'll see in the app.

## Gallery

<table>
<tr>
<td width="36%"><a href="assets/gallery/printed-cartridge-close-up.jpg"><img src="assets/gallery/printed-cartridge-close-up.jpg" alt="Close-up photo of printed cartridges featuring Apex Legends, PUBG and other games"></a></td>
<td width="64%"><a href="assets/receiver-and-cartridge.jpg"><img src="assets/receiver-and-cartridge.jpg" alt="Render of the finished O-series NFC reader enclosure and Delta Force cartridge"></a><br><a href="assets/gallery/thin-nfc-cartridge-designs.jpg"><img src="assets/gallery/thin-nfc-cartridge-designs.jpg" alt="Color preview of the Dave the Diver, Delta Force and League of Legends cartridges"></a></td>
</tr>
<tr>
<td>Close-up of the printed cartridges</td>
<td>O-series NFC reader enclosure with Delta Force cartridge · 3D render<br>Three cartridges for thin NFC tags · color preview</td>
</tr>
</table>

![An overview of 27 game cartridge designs](assets/gallery/27-cartridge-catalog.jpg)

## Videos

Click a thumbnail or title to download the MP4.

| Reader | Cartridges |
| :---: | :---: |
| [<img src="assets/gallery/video-insert.jpg" width="160" alt="Preview of the cartridge insertion concept">](https://github.com/Lawliet-ai/game-card-launcher/releases/download/v0.1.0/o-dock-insert-concept.mp4) | [<img src="assets/gallery/video-showcase.jpg" width="160" alt="Preview showing a real printed cartridge">](https://github.com/Lawliet-ai/game-card-launcher/releases/download/v0.1.0/26-game-cartridges-showcase.mp4) |
| [O-series cartridge insertion concept](https://github.com/Lawliet-ai/game-card-launcher/releases/download/v0.1.0/o-dock-insert-concept.mp4)<br>About 12 seconds. The game footage at the end is composited. | [26-cartridge photo showcase](https://github.com/Lawliet-ai/game-card-launcher/releases/download/v0.1.0/26-game-cartridges-showcase.mp4)<br>About 8 seconds. Photos show the fronts, edges and backs, followed by a render of the series. |
| [<img src="assets/gallery/video-assembly.jpg" width="160" alt="Preview of the NFC reader enclosure in exploded view">](https://github.com/Lawliet-ai/game-card-launcher/releases/download/v0.1.0/o-dock-exploded-assembly.mp4) | [<img src="assets/gallery/video-lineup.jpg" width="160" alt="Preview of the 26-cartridge tabletop animation">](https://github.com/Lawliet-ai/game-card-launcher/releases/download/v0.1.0/26-cartridges-tabletop-animation.mp4) |
| [O-series reader teardown and assembly](https://github.com/Lawliet-ai/game-card-launcher/releases/download/v0.1.0/o-dock-exploded-assembly.mp4)<br>About 11 seconds. Shows the lid, reader board and base. | [26-cartridge tabletop animation](https://github.com/Lawliet-ai/game-card-launcher/releases/download/v0.1.0/26-cartridges-tabletop-animation.mp4)<br>About 8 seconds. The full lineup falls into place. |

## 3D printing files

- [PlayCart cartridge collection on MakerWorld](https://makerworld.com.cn/zh/models/3374221-kai-wan-qia-dai-ba-dian-nao-you-xi-zuo-cheng-shi-t#profileId-3993636)
- [PlayCart O-series NFC reader enclosure on MakerWorld](https://makerworld.com.cn/zh/models/3373919-kai-wan-qia-dai-nfc-you-xi-qia-dai-jie-shou-qi#profileId-3993202)

For cartridges that launch games, choose a print plate with an **NFC recess and a print pause**. Follow the model's slicing instructions. When the print pauses, lay the thin NFC tag flat in the recess and resume to seal it. A finished cartridge measures **63 × 93.5 × 2.4 mm**.

## Hardware

| Part | Specification |
| --- | --- |
| NFC reader board | **PN532 USB-C serial reader board**. The tested unit uses **NXP PN532 firmware 1.6** and a **CH340** USB serial bridge that appears as a COM port in Windows. The O-series enclosure is sized for a board of approximately **38.2 × 60.2 mm**. Check the board dimensions and USB-C port position before buying. |
| NFC tag inside the cartridge | A **25 mm round, thin NXP NTAG213 inlay (13.56 MHz)** with a built-in antenna is recommended. The recess is **25.5 mm** in diameter and **0.36 mm** deep. After removing the liner, the tag and its chip bump must sit flush. [NXP tag specifications](https://www.nxp.com/products/NTAG213_215_216) |
| USB cable | A USB-C data cable to connect the reader to the Windows PC. |

<img src="assets/pn532-usb-c-board.jpg" width="280" alt="Photo of the PN532 USB-C reader board showing its connector, chip and square antenna">

The app reads the UID of **ISO/IEC 14443 Type A** tags over the PN532's **UART/HSU serial interface at 115200 baud**. A bundled **MIFARE Classic 1K-compatible test card** was also verified and can be used to try the binding flow. [PN532 user manual](https://www.nxp.com/docs/en/user-guide/141520.pdf)

## Getting started

1. Unzip the portable package to a permanent folder and double-click `游戏卡带助手.exe`. It runs on Windows 10 and 11 with the included .NET Framework 4.x and needs no administrator privileges.
2. Plug in the PN532 USB serial reader. The app selects the port automatically when there is only one. If there are several, choose the reader's COM port at the bottom of the window. If Device Manager reports a missing CH340 driver, install the driver from the device vendor.
3. Click **Bind a new card (绑定新卡)** and tap the card.
4. Pick a game from the **Game Shelf (游戏陈列台)**. Each time the bind window opens, the app reads local installation records for Steam, Epic Games and WeGame. Detected Tencent games are listed under **Tencent Games / WeGame (腾讯游戏 / WeGame)** in **Installed (已安装)**. The **Windows Shortcuts (Windows 快捷方式)** tab scans the desktop and Start menu for game shortcuts from other platforms. If a game is missing, choose **Add manually (手动添加)** and select its shortcut or launcher executable. Steam games use locally cached portrait covers when available. For a shortcut or executable, place a matching `.jpg`, `.png` or `.jpeg` beside it with the same base name.
5. Click **Save binding (保存绑定)**. Lift the card, wait about half a second, then tap it again to launch the game. To change a binding, select it and choose **Edit binding (修改绑定)**. Use **Test launch (测试启动)** to check a shortcut.
6. Closing the window leaves the app in the system tray. Enable **Start when I sign in to Windows (登录 Windows 后自动启动)** to launch it in the tray at sign-in. To quit, right-click its tray icon.

**Launch request sent (启动请求已发送)** means Windows accepted the request. The game client opening confirms the launch.

The Tencent edition of League of Legends uses Tencent's standalone sign-in program. Follow the game's sign-in prompts. Other auto-detected WeGame titles send requests through their bundled WeGame launchers. If the request opens only WeGame, click **Launch (启动)** in its game library.

## Local data

- Bindings are stored on your PC. The app reads cards without formatting or writing to them and requires no account or backend.
- Each card is bound to one game. You can reuse the same card by editing its local binding.
- Bindings and a brief activity log are in `%LOCALAPPDATA%/GameCardLauncher`. If you move the EXE, reopen it and re-enable startup. To uninstall, disable startup, quit the app and delete the EXE.

## Build from source

Open Windows PowerShell in the repository and run `.\Build.ps1`. The EXE is written to `dist`. The build uses the .NET Framework C# compiler included with Windows and has no NuGet dependencies.

## License

The source code and original project material we have the right to license are released under [0BSD](LICENSE). You can use, copy, modify and redistribute them for any purpose, including commercially, with or without a fee. Attribution and retaining the license notice are optional.

Game cover art, trademarks, gameplay footage and other third-party material remain the property of their respective rights holders. The 3D printing files are covered by the license listed on their MakerWorld pages.
