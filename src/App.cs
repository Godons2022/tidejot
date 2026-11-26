using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Security.Principal;
using System.Threading;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Forms = System.Windows.Forms;

namespace Zhaoxi
{
    internal static class Program
    {
        [STAThread]
        private static void Main(string[] args)
        {
            string identity=@"Local\Zhaoxi.DesktopNotebook."+WindowsIdentity.GetCurrent().User.Value;
            bool first;
            using (var wake=new EventWaitHandle(false,EventResetMode.AutoReset,identity+".Wake"))
            using (var single=new Mutex(false,identity+".Instance",out first))
            {
                if (!first)
                {
                    if (!args.Contains("--startup")) wake.Set();
                    return;
                }
                try
                {
                    Journal data = Store.Load();
                    var app = new Application();
                    var desk = new Notebook(data);
                    desk.RefreshLoginPath();
                    var listener = ThreadPool.RegisterWaitForSingleObject(wake, (s,t) =>
                        desk.Window.Dispatcher.BeginInvoke(new Action(desk.Summon)), null, -1, false);
                    try { app.Run(desk.Window); } finally { listener.Unregister(null); }
                }
                catch (Exception ex)
                {
                    PaperDialog.Show(null,"潮汐笺遇到了问题",ex.GetBaseException().Message+"\n已有记录和备份保留在程序所在文件夹。",false);
                }
            }
        }
    }

    internal sealed partial class Notebook
    {
        internal readonly Window Window;
        private readonly Journal book;
        private readonly TextBox input;
        private readonly StackPanel rows;
        private readonly DispatcherTimer draftTimer = new DispatcherTimer();
        private readonly DispatcherTimer clock = new DispatcherTimer();
        private readonly Dictionary<Note,Border> cards = new Dictionary<Note,Border>();

        private static readonly string[] Periods = { "", "晨", "午", "夜" };
        private static readonly string[] Inks = { "#807D72", "#547847", "#A37828", "#678DAA" };
        private Note selected, editing;
        private Action undoAction;
        private string undoLabel;
        private bool composing, shortcutActive, floating, dirty, failed;
        private IntPtr hwnd, previous;
        private Forms.NotifyIcon tray;
        private System.Drawing.Icon trayIcon;

        private T Get<T>(string name) where T : FrameworkElement { return (T)Window.FindName(name); }
        private Button Btn(string name) { return Get<Button>(name); }
        private static Brush Paint(string color) { return (Brush)new BrushConverter().ConvertFromString(color); }
        private static Stream Asset(string name) { return Assembly.GetExecutingAssembly().GetManifestResourceStream(name); }
        internal Notebook(Journal journal)
        {
            book = journal;
            using (Stream xaml = Asset("Window.xaml")) Window = (Window)XamlReader.Load(xaml);
            if (book.WindowWidth>0) Window.Width=Math.Max(360,Math.Min(480,book.WindowWidth));
            if (book.WindowHeight>0) Window.Height=Math.Max(350,Math.Min(650,book.WindowHeight));
            using (Stream art = Asset("hills.png"))
            {
                var image = new BitmapImage();
                image.BeginInit(); image.CacheOption = BitmapCacheOption.OnLoad; image.StreamSource = art; image.EndInit();
                image.Freeze();
                Get<Image>("Hills").Source = image;
            }
            rows = Get<StackPanel>("Rows");
            input = Get<TextBox>("Input");
            input.Text = book.Draft ?? "";
            draftTimer.Interval = TimeSpan.FromMilliseconds(350);
            draftTimer.Tick += delegate { draftTimer.Stop(); Persist(); };
            input.TextChanged += delegate
            {
                RefreshHint();
                if (!changingPage && !archive && CurrentDraft != input.Text)
                {
                    CurrentDraft = input.Text;
                    dirty = true;
                    draftTimer.Stop(); draftTimer.Start();
                }
            };
            WireEntryKeys(input,e=>{if(e.Key==Key.Enter){Submit();e.Handled=true;}},value=>composing=value);
            var formLayer=Get<Grid>("FormLayer");
            formLayer.MouseLeftButtonDown+=(s,e)=>{if(e.OriginalSource==formLayer){CloseDateEditor();e.Handled=true;}};
            formLayer.KeyDown+=(s,e)=>{if(e.Key==Key.Escape && !(e.OriginalSource is TextBox)){CloseDateEditor();e.Handled=true;}};
            Btn("Send").Click += delegate { Submit(); };
            Btn("Pin").Click += delegate { SwitchMode(); };
            Btn("Lock").Click += delegate { book.Locked=!book.Locked; UpdateLock(); Changed(); };
            UpdateLock();
            Btn("More").Click += delegate { More(); };
            AttachTextMenu(input);
            Btn("HelpState").Click += delegate { NoticeDetails(); };
            Window.PreviewMouseDown += (s,e) => {
                if (editing!=null && editor!=null && !editor.IsMouseOver) EndEdit(true);
            };
            Window.PreviewKeyDown += OnKey;
            Window.SourceInitialized += Ready;
            Window.Closing += (s,e) =>
            {
                EndEdit(true);
                if (dirty && !Persist())
                    e.Cancel = !PaperDialog.Show(Window,"记录尚未保存","文件夹暂时无法写入。可以返回便笺，处理后再保存。",true);
            };
            Window.Closed += delegate
            {
                CloseFlyout(); clock.Stop(); draftTimer.Stop();
                DismissArchiveUndo();
                Microsoft.Win32.SystemEvents.SessionSwitch-=SessionChanged;
                Microsoft.Win32.SystemEvents.PowerModeChanged-=PowerChanged;
                Desktop.UnregisterHotKey(hwnd, Desktop.HotKeyId);
                if (tray != null) { tray.Visible=false; tray.Dispose(); }
                if (trayIcon != null) trayIcon.Dispose();
            };
            WireMovement(); WirePages(); WireMinimalMode(); ApplyTheme();
            clock.Interval = TimeSpan.FromSeconds(20);
            clock.Tick += delegate { UpdateDate(); if (visibleDay!=DateTime.Today) { visibleDay=DateTime.Today; if (ideas) PageChrome(); } NotifyToday(); };
            clock.Start(); UpdateDate(); RefreshHint(); Render();
        }

        private void Ready(object sender, EventArgs e)
        {
            hwnd = new WindowInteropHelper(Window).Handle;
            HwndSource.FromHwnd(hwnd).AddHook(OnMessage);
            shortcutActive=Desktop.RegisterHotKey(hwnd,Desktop.HotKeyId,0x4003,'J');
            if (!shortcutActive) Say("Ctrl + Alt + J 已被占用。点通知区域的潮汐笺图标可以唤出。");
            CreateTray();
            Microsoft.Win32.SystemEvents.SessionSwitch+=SessionChanged;
            Microsoft.Win32.SystemEvents.PowerModeChanged+=PowerChanged;
            Window.Dispatcher.BeginInvoke(DispatcherPriority.Loaded, new Action(delegate
            {
                Desktop.Rect r;
                Desktop.GetWindowRect(hwnd, out r);
                int w = r.Right-r.Left, h = r.Bottom-r.Top;
                var screen = book.Positioned ? Forms.Screen.FromPoint(new System.Drawing.Point(book.X+w/2,book.Y+h/2)) : Forms.Screen.PrimaryScreen;
                var work = screen.WorkingArea;
                int x = book.Positioned ? book.X : work.Right-w-24;
                int y = book.Positioned ? book.Y : work.Top+32;
                x=Math.Max(work.Left,Math.Min(x,work.Right-w));
                y=Math.Max(work.Top,Math.Min(y,work.Bottom-h));
                Desktop.Place(hwnd,false,x,y); Desktop.Round(hwnd); ApplyTransparency();UpdatePin();NotifyToday();
            }));
        }

        private void CreateTray()
        {
            tray = new Forms.NotifyIcon { Text="潮汐笺 · 桌面便笺" };
            UpdateTrayArt();
            tray.MouseClick += (s,e) =>
            {
                if (e.Button==Forms.MouseButtons.Left) Summon();
                else if (e.Button==Forms.MouseButtons.Right) More(true);
            };
            tray.Visible=true;
        }

        private IntPtr OnMessage(IntPtr h, int msg, IntPtr w, IntPtr l, ref bool handled)
        {
            if (book.Locked && ((msg==0x0112 && (w.ToInt64() & 0xfff0)==0xf010) || (msg==0x00a1 && w.ToInt64()==2)))
            { handled=true; return IntPtr.Zero; }
            if (msg==Desktop.HotKeyMessage && w.ToInt32()==Desktop.HotKeyId) { SwitchMode(); handled=true; }
            return IntPtr.Zero;
        }

        internal void Summon()
        {
            if (!floating) SwitchMode();
            else { Desktop.SetForegroundWindow(hwnd); Window.Activate(); FocusPage(); }
        }
        private void FocusPage()
        {
            if (Get<Grid>("FormLayer").IsVisible)
            {
                if (!Get<Grid>("FormLayer").IsKeyboardFocusWithin && occasionNameField!=null) occasionNameField.Focus();
                return;
            }
            if (book.Minimal) { Btn("RestoreMode").Focus(); return; }
            if (archive) { Btn("More").Focus(); return; }
            input.Focus(); Keyboard.Focus(input); input.CaretIndex=input.Text.Length;
        }
        private void SwitchMode()
        {
            if (hwnd==IntPtr.Zero) return;
            Desktop.Rect r;
            Desktop.GetWindowRect(hwnd,out r);
            CloseFlyout(); EndEdit(true);
            if (!floating) previous=Desktop.GetForegroundWindow();
            floating=!floating;
            Desktop.Place(hwnd,floating,r.Left,r.Top);
            Desktop.Round(hwnd);
            ApplyTransparency();
            if (floating)
            {
                Desktop.SetForegroundWindow(hwnd); Window.Activate();
                Window.Dispatcher.BeginInvoke(DispatcherPriority.Input,new Action(FocusPage));
            }
            else if (previous!=hwnd && Desktop.IsWindow(previous)) Desktop.SetForegroundWindow(previous);
            UpdatePin();
        }

        private void UpdateLock()
        {
            var button=Btn("Lock");button.Content=Icon(book.Locked ? "locked" : "unlocked",14,Paint(book.Locked ? "#A77748" : "#817B6F"));
            button.ToolTip=book.Locked ? "解锁窗口位置" : "锁定窗口位置";
            AutomationProperties.SetName(button,(string)button.ToolTip);
            UpdateResizeHandles();
        }
        private void UpdatePin()
        {
            var path=Get<System.Windows.Shapes.Path>("PinPath");
            path.Fill=floating ? Paint("#CF895D") : Brushes.Transparent;
            path.Stroke=Paint(floating ? "#A86947" : "#65665B");
            Btn("Pin").ToolTip=(floating ? "回到桌面" : "置于应用上方") + (shortcutActive ? "（Ctrl + Alt + J）" : "");
        }
        private void UpdateDate()
        {
            Get<TextBlock>("DateLine").Text=DateTime.Now.ToString("M 月 d 日　dddd",CultureInfo.GetCultureInfo("zh-CN"));
        }
        private void Say(string message)
        {
            var button=Btn("HelpState");
            button.ToolTip=message;
            button.Visibility=Visibility.Visible;
        }
        private void ClearNotice() { Btn("HelpState").Visibility=Visibility.Collapsed; }
        private bool Persist()
        {
            if (!dirty) return true;
            try { Store.Save(book); dirty=false; if (failed) ClearNotice(); failed=false; return true; }
            catch (Exception ex) { failed=true; Say("保存失败，请检查文件夹写入权限 · "+ex.Message); return false; }
        }
        private void Changed() { dirty=true; Persist(); }
        private void RefreshHint()
        {
            Get<TextBlock>("Hint").Visibility=input.Text.Length==0 ? Visibility.Visible : Visibility.Hidden;
        }
        private void Submit()
        {
            if (book.Minimal || archive) return;
            string value=input.Text.Trim();
            if (value.Length==0) { input.Focus(); return; }
            EndEdit(true);
            var note=new Note {Text=value,Idea=ideas,Created=StampNow()};
            book.Notes.Add(note); selected=null;
            input.Clear(); Changed(); Render(); Get<ScrollViewer>("Scroll").ScrollToEnd();
            Reveal(cards[note]); input.Focus();
        }
        private void Mark(Note note)
        {
            if (note==null) return;
            if (!book.Notes.Contains(note)) return;
            bool done=note.Done;string archived=note.Archived;
            Point? origin=null;
            Border row;
            if (!done && cards.TryGetValue(note,out row))
                origin=row.TranslatePoint(new Point(row.ActualWidth-37,(row.ActualHeight-29)/2),Get<Canvas>("ArchiveMotion"));
            RememberUndo("撤销上次归档操作",()=>SetArchived(note,done,archived));
            SetArchived(note,!done,done ? null : StampNow());
            if(origin.HasValue)ShowArchiveUndo(origin.Value);
        }
        private void RememberUndo(string label,Action action)
        {
            DismissArchiveUndo();undoLabel=label;undoAction=action;
        }
        private void UndoLastChange()
        {
            DismissArchiveUndo();var action=undoAction;undoAction=null;undoLabel=null;
            if (action!=null) action();
        }
        private void SetArchived(Note note,bool done,string date)
        {
            EndEdit(true);
            var oldPositions=cards.ToDictionary(pair=>pair.Key,pair=>LayoutInformation.GetLayoutSlot(pair.Value).Top);
            note.Done=done; note.Archived=date;
            selected=null; Changed(); Render(); rows.UpdateLayout();
            foreach (var pair in cards)
            {
                double oldTop;
                if (oldPositions.TryGetValue(pair.Key,out oldTop))
                    Glide((TranslateTransform)pair.Value.RenderTransform,oldTop-LayoutInformation.GetLayoutSlot(pair.Value).Top,0);
                else Reveal(pair.Value);
            }
        }
        private void OnKey(object sender, KeyEventArgs e)
        {
            if (Get<Grid>("FormLayer").IsVisible || book.Minimal || (editor!=null && editor.IsKeyboardFocusWithin)) return;
            var key=e.Key==Key.System ? e.SystemKey : e.Key;
            if (Keyboard.Modifiers==ModifierKeys.Alt && (key==Key.Right || key==Key.Left))
            { Navigate(AdjacentPage(key==Key.Right ? 1 : -1)); e.Handled=true; return; }
            if (key==Key.Z && Keyboard.Modifiers==ModifierKeys.Control && undoAction!=null &&
                (!input.IsKeyboardFocusWithin || (undoLabel=="撤销删除" && input.Text.Length==0)))
            { UndoLastChange(); e.Handled=true; return; }
            if (!input.IsKeyboardFocusWithin && Keyboard.Modifiers==ModifierKeys.Alt && (key==Key.Up || key==Key.Down) && selected!=null)
            { Nudge(key==Key.Up ? -1 : 1); e.Handled=true; }
            else if (key==Key.Escape && !composing)
            {
                if (pageSwipeStart.HasValue) FinishPageSwipe(true);
                else if (dragCandidate!=null) CancelDrag();
                else if (editing!=null) EndEdit(false);
                else if (archive) Navigate(returnSheet);
                else selected=null;
                e.Handled=true;
            }
            else if (key==Key.F2 && selected!=null) { BeginEdit(selected); e.Handled=true; }
        }
    }
}
