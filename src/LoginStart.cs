using System;
using System.Reflection;
using System.Windows.Controls;
using Microsoft.Win32;

namespace Zhaoxi
{
    internal sealed partial class Notebook
    {
        private const string LoginRunKey=@"Software\Microsoft\Windows\CurrentVersion\Run";
        private const string LoginEntry="Zhaoxi.DesktopNotebook";
        private static string LoginCommand
        { get { return "\"" + Assembly.GetExecutingAssembly().Location + "\" --startup"; } }

        private static string RegisteredLaunch()
        {
            using (var key=Registry.CurrentUser.OpenSubKey(LoginRunKey))
                return key==null ? null : key.GetValue(LoginEntry) as string;
        }
        private static void SetLoginStart(bool enabled)
        {
            using (var key=Registry.CurrentUser.CreateSubKey(LoginRunKey))
            {
                if (enabled) key.SetValue(LoginEntry,LoginCommand,RegistryValueKind.String);
                else key.DeleteValue(LoginEntry,false);
            }
        }
        internal void RefreshLoginPath()
        {
            try
            {
                string old=RegisteredLaunch();
                if (old!=null && !String.Equals(old,LoginCommand,StringComparison.OrdinalIgnoreCase))
                    SetLoginStart(true);
            }
            catch (Exception ex) { Say("无法更新自启路径 · "+ex.Message); }
        }
        private void AddLoginOption(StackPanel panel)
        {
            try
            {
                bool enabled=RegisteredLaunch()!=null;
                panel.Children.Add(MenuAction("开机自启","power",delegate {
                    try { SetLoginStart(!enabled); }
                    catch (Exception ex) { Say("无法更改自启设置 · "+ex.Message); }
                },enabled ? "开" : "关"));
            }
            catch (Exception ex) { Say("无法读取自启设置 · "+ex.Message); }
        }
    }
}
