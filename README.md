# 开玩卡带 · 电子配套项目

**简体中文** · [English](README.en.md)

这是 **开玩卡带**的电子配套项目，提供 3D 打印 NFC 游戏卡带所需的 Windows 启动软件和读写器接入说明。打印卡带和接收器外壳，在卡带里埋入 NFC 薄贴片，把读写板装进接收器。软件里绑好游戏后，把卡带插入接收器，就会发出启动请求。

![多款 3D 打印游戏卡带实拍](assets/gallery/printed-cartridge-lineup.jpg)

## 下载

[下载 Windows 便携版 ZIP](https://github.com/Lawliet-ai/game-card-launcher/releases/latest/download/GameCardLauncher-Windows.zip) · [查看发布记录](https://github.com/Lawliet-ai/game-card-launcher/releases)

## 图集

<table>
<tr>
<td width="36%"><a href="assets/gallery/printed-cartridge-close-up.jpg"><img src="assets/gallery/printed-cartridge-close-up.jpg" alt="Apex Legends、PUBG 等卡带实拍特写"></a></td>
<td width="64%"><a href="assets/receiver-and-cartridge.jpg"><img src="assets/receiver-and-cartridge.jpg" alt="O 款接收器与三角洲行动卡带的定稿模型渲染"></a><br><a href="assets/gallery/thin-nfc-cartridge-designs.jpg"><img src="assets/gallery/thin-nfc-cartridge-designs.jpg" alt="潜水员戴夫、三角洲行动和英雄联盟的薄贴片卡带配色预览"></a></td>
</tr>
<tr>
<td>卡带特写 · 实拍</td>
<td>O 款接收器和三角洲行动卡带 · 定稿模型渲染<br>三款薄 NFC 贴片卡带 · 配色预览</td>
</tr>
</table>

![27 款游戏卡带设计总览](assets/gallery/27-cartridge-catalog.jpg)

## 视频

点击缩略图或标题下载 MP4。

| 接收器 | 卡带 |
| :---: | :---: |
| [<img src="assets/gallery/video-insert.jpg" width="160" alt="插卡启动概念片预览">](https://github.com/Lawliet-ai/game-card-launcher/releases/download/v0.1.0/o-dock-insert-concept.mp4) | [<img src="assets/gallery/video-showcase.jpg" width="160" alt="卡带实物剪辑预览">](https://github.com/Lawliet-ai/game-card-launcher/releases/download/v0.1.0/26-game-cartridges-showcase.mp4) |
| [O 款接收器插卡概念演示](https://github.com/Lawliet-ai/game-card-launcher/releases/download/v0.1.0/o-dock-insert-concept.mp4)<br>约 12 秒，片尾游戏画面为合成。 | [26 款卡带实物剪辑](https://github.com/Lawliet-ai/game-card-launcher/releases/download/v0.1.0/26-game-cartridges-showcase.mp4)<br>约 8 秒，实拍正面、侧边和背面，片尾为系列渲染。 |
| [<img src="assets/gallery/video-assembly.jpg" width="160" alt="接收器拆解动画预览">](https://github.com/Lawliet-ai/game-card-launcher/releases/download/v0.1.0/o-dock-exploded-assembly.mp4) | [<img src="assets/gallery/video-lineup.jpg" width="160" alt="26 款卡带桌面动画预览">](https://github.com/Lawliet-ai/game-card-launcher/releases/download/v0.1.0/26-cartridges-tabletop-animation.mp4) |
| [O 款接收器拆解与装配](https://github.com/Lawliet-ai/game-card-launcher/releases/download/v0.1.0/o-dock-exploded-assembly.mp4)<br>约 11 秒，展示上盖、读写板和底壳。 | [26 款卡带桌面陈列动画](https://github.com/Lawliet-ai/game-card-launcher/releases/download/v0.1.0/26-cartridges-tabletop-animation.mp4)<br>约 8 秒，展示整套卡带依次落位。 |

## 打印模型

- [开玩卡带合集（MakerWorld）](https://makerworld.com.cn/zh/models/3374221-kai-wan-qia-dai-ba-dian-nao-you-xi-zuo-cheng-shi-t#profileId-3993636)
- [开玩卡带 O 款 NFC 接收器（MakerWorld）](https://makerworld.com.cn/zh/models/3373919-kai-wan-qia-dai-nfc-you-xi-qia-dai-jie-shou-qi#profileId-3993202)

想做能启动游戏的卡带，请选择带 **NFC 挖槽和打印暂停**的盘。切片按模型说明设置，打印暂停后把薄贴片放进槽里、压平，再继续封口。卡带成品尺寸为 **63 × 93.5 × 2.4 mm**。

## 硬件清单

| 部件 | 规格 |
| --- | --- |
| 读写板 | **PN532 USB-C 串口读写板**。本机实测为 **NXP PN532 固件 1.6**，通过板上的 **CH340** 在 Windows 上出现为 COM 口。O 款外壳按约 **38.2 × 60.2 mm** 的板型设计，买板前核对尺寸和 USB-C 插口位置。 |
| 卡带里的 NFC 标签 | 复刻建议选 **NXP NTAG213，13.56 MHz，直径 25 mm 的圆形薄贴片**。买自带天线的整张贴片。标签槽直径 **25.5 mm**、深 **0.36 mm**，贴片撕掉离型纸后连同芯片凸点要能压平。 [NXP 标签规格](https://www.nxp.com/products/NTAG213_215_216) |
| USB 线 | 能传数据的 USB-C 线，用来把接收器接到 Windows 电脑。 |

<img src="assets/pn532-usb-c-board.jpg" width="280" alt="本机使用的 PN532 USB-C 串口读写板实拍，能看到 USB-C 接口、芯片与方形天线">

本软件使用 PN532 的 **UART / HSU 串口接口，115200 baud**，读取 **ISO/IEC 14443 Type A** 标签的 UID。附送的 **MIFARE Classic 1K 兼容测试卡**也实测可读，可先用它试绑。 [PN532 用户手册](https://www.nxp.com/docs/en/user-guide/141520.pdf)

## 使用

1. 把 `游戏卡带助手.exe` 放在固定位置，双击打开。Windows 10 / 11 自带运行所需的 .NET Framework 4.x。工具无需管理员权限。
2. 接上 PN532 USB 串口读写器。只有一个串口时，工具会自动选取。有多个串口时，从窗口底部选择读写器对应的 COM 口。如果设备管理器提示 CH340 缺少驱动，可使用设备厂商的驱动。
3. 点击「绑定新卡」，碰一下卡片。
4. 在「游戏陈列台」直接点选。助手每次打开绑定窗口都会读取 Steam、Epic Games 和 WeGame 游戏的本机安装记录。识别到的腾讯游戏出现在「已安装」里的「腾讯游戏 / WeGame」分组。其他平台的游戏级快捷方式可在「Windows 快捷方式」里选择，这一页会扫描桌面和开始菜单。
   如果陈列台里没有要找的游戏，选「手动添加」，选择游戏的快捷方式或启动程序。
   Steam 游戏优先使用本机缓存里的竖版封面。快捷方式或启动程序也可以配一张同名的 `.jpg`、`.png` 或 `.jpeg` 封面，放在同一目录即可。
5. 点击「保存绑定」。拿开卡片，等半秒左右再碰，游戏就会启动。绑错时，在列表中选中对应游戏，使用「修改绑定」。可以先用「测试启动」检查快捷方式。
6. 关闭窗口后，程序保留在系统托盘。勾选「登录 Windows 后自动启动」，下次登录会在托盘里启动。右键托盘图标可退出。

「测试启动」里的「启动请求已发送」表示 Windows 已接收启动请求。等游戏客户端打开后，就能确认这个入口可用。

《英雄联盟》使用腾讯的独立登录程序，按游戏提示登录。其他自动识别到的 WeGame 游戏通过随游戏安装的 WeGame 启动器发送请求。如果请求只打开了 WeGame，在游戏库里点击「启动」。

## 硬件与数据

- 绑定只保存在本地。无需格式化或写入卡片，也无需登录本工具或连接外部服务。
- 每张卡对应一个游戏。想换游戏，可以保留同一张卡，修改本地绑定。
- 绑定和简要启动记录位于 `%LOCALAPPDATA%\GameCardLauncher`。移动 EXE 后，打开工具并重新勾选自启。取消勾选后退出并删除 EXE 即可卸载程序。

## 从源码构建

在 Windows PowerShell 中进入源码目录，运行 `.\Build.ps1`，EXE 输出到 `dist`。构建使用 Windows 自带的 .NET Framework C# 编译器。无需安装 NuGet 包。

## 许可证

软件源码和本项目有权授权的原创素材采用 [0BSD 许可证](LICENSE)。可以免费或收费使用、修改、复制和再发行，包括商用。无需署名，也无需保留许可声明。

游戏封面、商标、游戏画面和其他第三方素材的权利归各自权利人所有。配套 3D 打印模型以 MakerWorld 作品页的许可为准。
