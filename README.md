<h1 align="center"><img src="assets/readme/cover.svg" width="900" alt="朝夕 · Windows 桌面便笺"></h1>

以前总把要做的事发给微信里的自己。等到想找的时候，还得翻聊天记录。朝夕就是为这件小事做的：在桌面上留一小块地方，想到什么就写下来。

**[下载 Windows 便携版](https://github.com/Godons2022/zhaoxi/releases/latest/download/Zhaoxi-Windows-Portable.zip)** · [版本记录](https://github.com/Godons2022/zhaoxi/releases)

解压到一个平时用的文件夹，双击 `朝夕.exe` 就能打开。在底下写一件事，按回车记下。

## 写下来，做完收起来

<img src="assets/readme/write-and-archive.gif" width="394" alt="在手记中写下「给小林寄一张明信片」，记下后把这一行向左拖进归档盒。">

按住一行上下拖，可以把要紧的事挪到前面。双击可以改字。想留到晚上再做，就点行尾的小图标，选一弯月亮。

做完了，按住那一行往左拖。小盒子打开后松手，这件事就收进了「藏页」。松手前往回拖可以取消，收错了也能在「更多选项」里撤销。

## 忙到一半，突然有个想法

点右上角的小灯泡，翻到「灵感」，先把想法放在这里。哪天真想动手了，右键那一条，选「移入手记」。

<img src="assets/readme/inspiration.png" width="394" alt="灵感页上有两条随手记下的想法，上方的小日历显示今天是小林的生日。">

页顶还能记生日、纪念日和出发的日子。生日选蛋糕配图，到了当天，蜡烛就会亮起来。

## 桌面只留几行字

<img src="assets/readme/minimal.png" width="394" alt="极简模式下的七条任务、晨午夜图标和右上角的恢复按钮。">

在「更多选项」里选「极简模式」，标题和输入框就收起来了。想接着写，点右上角恢复。

平时便笺贴在桌面上。写东西时想叫它出来，按 **Ctrl + Alt + J**，再按一次就送回桌面。也可以点 Windows 右下角通知区域里的朝夕图标。

## 换电脑时

便笺、灵感和重要日都存在程序旁边的 `朝夕数据.json`。退出朝夕，带走整个文件夹就好。更新版本时，退出后只替换 `朝夕.exe`。

<details>
<summary>自己编译</summary>

用 Windows PowerShell 在仓库目录运行：

```powershell
.\build.ps1
```

脚本使用本机的 .NET Framework C# 编译器和 WPF 程序集，生成 `朝夕便携版\朝夕.exe`。

</details>
