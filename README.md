<h1 align="center"><img src="assets/readme/cover.png" width="100%" alt="朝夕，一张放在 Windows 桌面上的便笺。黛绿色线装书封旁，摊着一幅日出的山水折页。"></h1>

以前总把要做的事发给微信里的自己。朝夕把这张便笺放回了桌面：要做的写进「手记」，突然想到的放进「灵感」。

**[下载 Windows 便携版](https://github.com/Godons2022/zhaoxi/releases/latest/download/Zhaoxi-Windows-Portable.zip)**　·　[版本记录](https://github.com/Godons2022/zhaoxi/releases)

解压到一个平时用的文件夹，双击 `朝夕.exe` 就能打开。

## 两页便笺

<p>
  <img src="assets/readme/write-and-archive.gif" width="385" alt="手记演示：写下「给小林寄一张明信片」，按回车记下，再把这一行往左拖进归档盒。">
  <img src="assets/readme/journal-to-ideas.gif" width="385" alt="翻页演示：在手记空白处向左拖，翻到灵感，记下「画一张窗台上的薄荷」，再点右上角的手记图标返回。">
</p>

**记一件事。** 在「手记」底下写一行，按回车。按住一行上下拖可以换顺序，双击可以改字。做完往左拖，小盒子打开后松手，这件事就收进了「藏页」。

**记一个念头。** 按住手记的空白处往左拖，就翻到了「灵感」。写完往右拖，或点右上角的小本子，就能回去接着做事。以后真想动手了，右键那条灵感，选「移入手记」。

灵感页顶还能放生日和纪念日。生日选蛋糕配图，到了当天，蜡烛就会亮起来。[看灵感页静态截图](assets/readme/inspiration.png)

## 桌面只留几行字

<img src="assets/readme/minimal.png" width="385" alt="极简模式下的七条任务、晨午夜图标和右上角的恢复按钮。">

在「更多选项」里选「极简模式」，标题和输入框就收起来了。行尾的日出、太阳和月亮，分别是早上、下午和晚上。想接着写，点右上角恢复。

平时便笺贴在桌面上。用别的软件时，按 **Ctrl + Alt + J** 把它叫到前面，再按一次就送回桌面。也可以点 Windows 右下角通知区域里的朝夕图标。

## 换电脑时

记录都在程序旁边的 `朝夕数据.json`。退出朝夕，带走整个文件夹就好。更新版本时，只需退出后替换 `朝夕.exe`。

<details>
<summary>自己编译</summary>

用 Windows PowerShell 在仓库目录运行：

```powershell
.\build.ps1
```

脚本使用本机的 .NET Framework C# 编译器和 WPF 程序集，生成 `朝夕便携版\朝夕.exe`。

</details>
