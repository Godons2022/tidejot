# 潮汐笺 · TideJot

<img src="assets/readme/cover.png" width="100%" alt="潮汐笺的黛绿线装封面与日出山水折页">

潮汐笺是一张放在 Windows 桌面上的便笺。手记记录待办，灵感收下临时想到的点子，藏页保存做完的事。记录保存在电脑上，解压即可使用。

**[下载 Windows 版](https://github.com/Godons2022/tidejot/releases/latest)**　·　[版本记录](https://github.com/Godons2022/tidejot/releases)　·　[反馈问题](https://github.com/Godons2022/tidejot/issues)

## 功能演示

### 手记与归档

写下一件事，按回车保存。按住整行可以上下排序，细线标出松手后的位置。行尾的日出、太阳和月亮分别代表晨、午、夜，也可以留空。在手记或灵感里向左拖动一行，归档盒会逐渐打开。拖到提示底色变深时松手，记录就会收入藏页。三秒内点一下原处的小盒子即可撤销。

<p>
  <img src="assets/readme/write-and-archive.gif" width="340" alt="写下一条待办，再向左拖动归档">
  <img src="assets/readme/archive.png" width="340" alt="藏页按归档日期排列记录，右侧保留创建日期，顶部可切换事情与灵感">
</p>

<details>
<summary>排序演示与时段图标</summary>

<p>
  <img src="assets/readme/reorder.gif" width="340" alt="按住第三条任务往上拖，在插入线处松手，任务排到第一行">
  <img src="assets/readme/periods.png" width="185" alt="时段选择面板中的留白、晨、午、夜四个选项">
</p>

</details>

### 灵感与翻页

按住一条记录向右拖，可以把待办移入灵感，也可以把灵感变成待办。行首会露出目标页的图案和名称。底色变深时松手，记录就排到另一页末尾；只拖一小段就松手，记录会回到原位。创建日期会保留，待办移回手记时也会恢复原来的时段。

在页面空白处向左拖，可以依次翻过手记、灵感和藏页。向右拖可翻回上一页。

<p>
  <img src="assets/readme/journal-to-ideas.gif" width="340" alt="从手记翻到灵感，记下一个念头，再返回手记">
  <img src="assets/readme/idea-to-journal.gif" width="340" alt="将一条灵感向右拖入手记，原记录出现在待办列表末尾">
</p>

### 重要日与农历

灵感页顶部可以记录生日、纪念日和截止日期。公历重要日显示公历日期。农历生日写作「二〇二六年冬月廿四」，同时显示对应的公历日期。选择「每年重复」，下一年也会按所选历法计算。鼠标移到卡片两侧可翻看其他日子。

<p>
  <img src="assets/readme/lunar.gif" width="340" alt="从公历切换到农历，在日历中选冬月廿四，开启每年重复并保存生日">
  <img src="assets/readme/inspiration.png" width="340" alt="灵感页顶部的重要日卡片，左侧是名称和日期，右侧是翻牌倒计时">
</p>

程序运行时，重要日当天会通过 Windows 通知提醒。同一个重要日当天只提醒一次。选用蛋糕插画的生日，到了当天会亮起烛火。

### 系统与天气

手记右上角可以同时看两项系统读数和当地气温。点一下读数，就能查看最近一分钟的走势，从 CPU、显卡、内存、磁盘、上传、下载和总网速中选择两项。天气默认按网络位置定位，也可以手动填写城市。

<p>
  <img src="assets/readme/system-weather.png" width="340" alt="手记页的占用率胶囊和天气图标">
  <img src="assets/readme/monitor-panel.png" width="262" alt="系统与天气面板中的趋势图、指标选择和城市设置">
</p>

### 外观与桌面模式

主窗口右上角的设置提供海湾、沙岸、暮霞、雾蓝四种主题，通知区域图标也会换色。行首可以选墨点、序号或留白。页面透明度可以在设置里调整，拖动窗口边缘可以调整大小，下次打开时会保留设置。

<p>
  <img src="assets/readme/appearance.gif" width="265" alt="实际设置面板依次切换四种主题、选用序号并调整页面透明度">
  <img src="assets/readme/minimal.png" width="340" alt="极简模式保留待办、时段图标和右上角恢复按钮">
</p>

极简模式会收起标题和输入框，窗口随待办数量调整高度。右上角的锁可以固定窗口位置和大小，单独拖动任务仍然可以排序。[查看完整设置截图](assets/readme/settings.png)

## 下载与使用

1. 在[发行页](https://github.com/Godons2022/tidejot/releases/latest)下载 Windows ZIP 压缩包。
2. 解压到有写入权限的文件夹，双击 `潮汐笺.exe`。
3. 在手记底部输入第一条待办。需要登录电脑时自动打开，可以在「更多选项」中启用「开机自启」。

| 操作 | 方式 |
| --- | --- |
| 唤到其他应用前方 / 放回桌面 | `Ctrl + Alt + J` |
| 通知区域图标 | 单击或双击潮汐笺图标唤出便笺，右键可置顶或取消置顶、切换极简模式、设置开机自启或退出 |
| 修改记录 | 双击一行，回车保存，Esc 取消 |
| 删除记录 | 编辑时清空文字并保存 |
| 手记与灵感互移 | 按住一行向右拖，或右键选择移入另一页 |
| 归档 / 从藏页放回 | 向左拖动一行、中键单击或右键选择「归档」。在藏页右键选择放回 |
| 撤销上一次记录操作 | `Ctrl + Z` |

## 数据与升级

记录、草稿和外观设置保存在程序旁的 `潮汐笺数据.json`，`.bak` 保存上一次写入前的副本。旧版「朝夕」和「潮汐录」用户可以退出程序，把新版 EXE 放入原文件夹，继续使用原有数据文件。换电脑时，退出后复制整个文件夹即可。

## 项目结构与构建

潮汐笺使用 C#、WPF 和 .NET Framework。Windows 桌面嵌入、全局快捷键与通知区域图标由原生窗口接口和 WinForms 提供。

| 文件 | 职责 |
| --- | --- |
| [Window.xaml](src/Window.xaml)、[Pages.cs](src/Pages.cs) | 窗口布局、三页导航与藏页 |
| [Rows.cs](src/Rows.cs)、[PageSwipe.cs](src/PageSwipe.cs) | 行内编辑、拖动排序与滑动翻页 |
| [OccasionDates.cs](src/OccasionDates.cs)、[LunarDates.cs](src/LunarDates.cs) | 重要日排序、公农历换算与年度重复 |
| [Desktop.cs](src/Desktop.cs)、[Store.cs](src/Store.cs) | 桌面窗口管理、本地数据读写 |

在 Windows PowerShell 中运行以下命令。脚本使用系统的 .NET Framework 编译器和 WPF 程序集，输出为 `bin\潮汐笺.exe`。

```powershell
.\build.ps1
.\tests\test-dates.ps1
```
