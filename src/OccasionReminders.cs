using System;
using System.Linq;
using Microsoft.Win32;
using Forms = System.Windows.Forms;

namespace Zhaoxi
{
    internal sealed partial class Notebook
    {
        private bool sessionLocked;
        private void SessionChanged(object sender,SessionSwitchEventArgs args)
        {
            Window.Dispatcher.BeginInvoke(new Action(()=>{
                if(args.Reason==SessionSwitchReason.SessionLock)sessionLocked=true;
                if(args.Reason==SessionSwitchReason.SessionUnlock){sessionLocked=false;NotifyToday();}
                UpdateMonitorLayout();
            }));
        }
        private void PowerChanged(object sender,PowerModeChangedEventArgs args)
        {
            if(args.Mode==PowerModes.Resume)Window.Dispatcher.BeginInvoke(new Action(NotifyToday));
        }
        private void NotifyToday()
        {
            if(tray==null || !tray.Visible || sessionLocked)return;
            RemindDue(DateTime.Today,(title,body)=>tray.ShowBalloonTip(8000,title,body,Forms.ToolTipIcon.Info));
        }
        private void RemindDue(DateTime today,Action<string,string> notify)
        {
            string key=OccasionDates.Key(today);
            var due=book.Occasions.Where(o=>o!=null && !String.IsNullOrWhiteSpace(o.Title) &&
                o.LastReminderDay!=key && OccasionDates.NextDate(o,today)==today).ToList();
            if(due.Count==0)return;
            string message=String.Join("、",due.Take(3).Select(o=>o.Title));
            if(message.Length>170)message=message.Substring(0,169)+"…";
            if(due.Count>3)message+=" 等 "+due.Count+" 个重要日";
            notify("潮汐笺 · 今天的重要日",message);
            foreach(var item in due)item.LastReminderDay=key;
            Changed();
        }
    }
}
