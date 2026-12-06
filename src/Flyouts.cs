using System;
using System.Linq;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Effects;
using System.Windows.Shapes;

namespace Zhaoxi
{
    internal sealed partial class Notebook
    {
        private Popup flyout;
        private Window traySettings;
        private static readonly string[] SkyIcons={"clear","dawn","sun","moon"};
        private static readonly string[] SkyNames={"无时段","晨","午","夜"};

        private static Path Icon(string name,double size,Brush ink)
        {
            string drawing;
            switch(name)
            {
                case "locked": drawing="M3,8 H15 V16 H3 Z M5.5,8 V5 A3.5,3.5 0 0 1 12.5,5 V8 M9,11 V13";break;
                case "unlocked": drawing="M3,8 H15 V16 H3 Z M6,8 V5 A3.5,3.5 0 0 1 12.5,3.5 M9,11 V13";break;
                case "power": drawing="M9,1 V8 M5,4 A6.5,6.5 0 1 0 13,4";break;
                case "trash": drawing="M2,5 H16 M6,5 V3 H12 V5 M4,6 L5,16 H13 L14,6 M7,8 V13 M11,8 V13";break;
                case "minimal": drawing="M3,7 V3 H7 M15,11 V15 H11 M7,15 H3 V11 M15,3 L9,9 M9,4.5 V9 H13.5";break;
                case "expand": drawing="M3,7 V3 H7 M10,3 H15 V8 M15,11 V15 H10 M7,15 H3 V11 M9,9 L15,3";break;
                case "journal": drawing="M4,2 H14 V16 H4 Q2,16 2,14 V4 Q2,2 4,2 Z M5,3 V14 M9,2 V8 L10.5,7 L12,8 V2";break;
                case "spark": drawing="M9,1 Q10,8 16,9 Q10,10 9,17 Q8,10 2,9 Q8,8 9,1 Z";break;
                case "calendar": drawing="M2,4 H16 V16 H2 Z M2,8 H16 M5,2 V6 M13,2 V6";break;
                case "next": drawing="M6,3 L12,9 L6,15";break;
                case "back": drawing="M12,3 L6,9 L12,15";break;
                case "plus": drawing="M9,2 V16 M2,9 H16";break;
                case "check": drawing="M3,9 L7,13 L15,4";break;
                case "restore": drawing="M7,3 L2,8 L7,12 M3,8 H11 C18,8 16,16 9,15";break;
                case "archive": drawing="M2,3 H16 V7 H2 Z M4,7 V15 H14 V7 M7,10 H11";break;
                case "pen": drawing="M3,11 L11,3 Q12,2 13,3 L15,5 Q16,6 15,7 L7,15 L2,16 Z M10,5 L14,9";break;
                case "exit": drawing="M8,2 H3 V16 H8 M7,9 H16 M12,5 L16,9 L12,13";break;
                case "pin": drawing="M5,2.5 Q5,1.5 6,1.5 H12 Q13,1.5 13,2.5 Q13,3.5 11.8,4 L11.8,7.2 Q11.8,8.1 13,9 L14,10 Q14.8,11.2 13.3,11.2 H4.7 Q3.2,11.2 4,10 L5,9 Q6.2,8.1 6.2,7.2 V4 Q5,3.5 5,2.5 Z M9,11.5 V16.8";break;
                case "dawn": drawing="M1,13 H17 M3,16 H15 M5,12 A4,4 0 0 1 13,12 M9,2 V4 M2,6 L4,8 M16,6 L14,8";break;
                case "sun": drawing="M5,9 A4,4 0 1 1 13,9 A4,4 0 1 1 5,9 M9,1 V3 M9,15 V17 M1,9 H3 M15,9 H17 M3,3 L4.5,4.5 M13.5,13.5 L15,15 M3,15 L4.5,13.5 M13.5,4.5 L15,3";break;
                case "moon": drawing="M9.2,2 C5.2,2.1 2,5.4 2,9.3 C2,13.3 5.3,16.5 9.4,16.5 C12.8,16.5 15.7,14.1 16.5,11 C14,12.4 10.8,11.8 9,9.7 C7.2,7.5 7.2,4.4 9.2,2 Z";break;
                case "clear": drawing="M3,15 L15,3";break;
                case "period": drawing="M2,9 A7,7 0 1 1 16,9 A7,7 0 1 1 2,9 M9,5 V9 L12,11";break;
                default: drawing="M2,8 H16";break;
            }
            return new Path {Data=Geometry.Parse(drawing),Stroke=ink,StrokeThickness=1.4,
                Stretch=Stretch.Uniform,Width=size,Height=size,StrokeLineJoin=PenLineJoin.Round,
                StrokeStartLineCap=PenLineCap.Round,StrokeEndLineCap=PenLineCap.Round,
                HorizontalAlignment=HorizontalAlignment.Center,VerticalAlignment=VerticalAlignment.Center};
        }
        private static Button ActionButton(string name,string icon,Action action)
        {
            var button=new Button {Content=Icon(icon,14,Paint("#716856")),Padding=new Thickness(6),
                HorizontalContentAlignment=HorizontalAlignment.Center,VerticalAlignment=VerticalAlignment.Center,ToolTip=name};
            AutomationProperties.SetName(button,name); button.Click+=(s,e)=>action();
            return button;
        }
        private static DoubleAnimation Ease(double from,double to,int milliseconds)
        {
            return new DoubleAnimation(from,to,TimeSpan.FromMilliseconds(milliseconds)){
                EasingFunction=new CubicEase{EasingMode=EasingMode.EaseOut},FillBehavior=FillBehavior.Stop};
        }
        private static void FadeTo(UIElement element,double to,int ms)
        {
            double from=element.Opacity;
            element.BeginAnimation(UIElement.OpacityProperty,null);element.Opacity=to;
            if (SystemParameters.ClientAreaAnimation && Math.Abs(from-to)>.01)
                element.BeginAnimation(UIElement.OpacityProperty,Ease(from,to,ms));
        }
        private static void Glide(TranslateTransform move,double from,double to)
        {
            move.BeginAnimation(TranslateTransform.YProperty,null);move.Y=to;
            if (SystemParameters.ClientAreaAnimation && Math.Abs(from-to)>.1)
                move.BeginAnimation(TranslateTransform.YProperty,Ease(from,to,155));
        }
        private static void Reveal(UIElement element)
        {
            if (SystemParameters.ClientAreaAnimation)
                element.BeginAnimation(UIElement.OpacityProperty,Ease(.30,1,160));
        }
        private void CloseFlyout()
        {
            if (flyout!=null) { var current=flyout;flyout=null;current.IsOpen=false; }
            if (traySettings!=null) { var current=traySettings;traySettings=null;current.Close(); }
        }
        private void ShowPanel(FrameworkElement anchor,FrameworkElement content,bool pointer,bool right,bool fromTray=false)
        {
            CloseFlyout();
            var shell=new Border {CornerRadius=new CornerRadius(13),BorderThickness=new Thickness(1),BorderBrush=Paint("#DAD2C3"),
                Background=Paint("#FCF9F2"),Padding=new Thickness(8),Child=content,Margin=new Thickness(8,6,8,10),
                
                RenderTransform=new TranslateTransform()};
            shell.SetResourceReference(Border.BackgroundProperty,"TidePaper");
            shell.SetResourceReference(Border.BorderBrushProperty,"TideLine");
            var host=new Grid {Background=Brushes.Transparent,RenderTransform=new TranslateTransform()};
            host.Children.Add(new Border {CornerRadius=shell.CornerRadius,Margin=shell.Margin,Background=shell.Background,
                IsHitTestVisible=false,Effect=new DropShadowEffect {BlurRadius=12,ShadowDepth=3,Opacity=.15,Color=Color.FromRgb(66,53,36)}});
            host.Children.Add(shell);
            host.Resources.MergedDictionaries.Add(Window.Resources);
            KeyboardNavigation.SetTabNavigation(host,KeyboardNavigationMode.Cycle);
            host.PreviewKeyDown+=(s,e)=>{
                if (e.Key==Key.Escape) {CloseFlyout();if(!fromTray)anchor.Focus();e.Handled=true;}
                else if (Keyboard.FocusedElement is TextBox || Keyboard.FocusedElement is Slider) return;
                else if (e.Key==Key.Down || e.Key==Key.Up || e.Key==Key.Left || e.Key==Key.Right)
                {
                    var focus=Keyboard.FocusedElement as UIElement;
                    if (focus!=null) focus.MoveFocus(new TraversalRequest(e.Key==Key.Down || e.Key==Key.Right ? FocusNavigationDirection.Next : FocusNavigationDirection.Previous));
                    e.Handled=true;
                }
            };
            if(fromTray) ShowTraySettings(host);
            else
            {
                var pop=new Popup {Child=host,PlacementTarget=anchor,StaysOpen=false,AllowsTransparency=true,Focusable=true,
                    Placement=pointer ? PlacementMode.MousePoint : PlacementMode.Custom};
                if (!pointer)
                    pop.CustomPopupPlacementCallback=(size,target,offset)=>{
                        double x=right ? target.Width-size.Width+7 : -8;
                        return new[]{new CustomPopupPlacement(new Point(x,target.Height-4),PopupPrimaryAxis.Horizontal),
                            new CustomPopupPlacement(new Point(x,-size.Height+5),PopupPrimaryAxis.Horizontal)};
                    };
                pop.Closed+=(s,e)=>{if (flyout==pop) flyout=null;};
                flyout=pop;pop.IsOpen=true;
            }
            Reveal(host);Glide((TranslateTransform)host.RenderTransform,-4,0);
            // Mouse users keep a neutral panel; keyboard users enter its first control.
            if (Keyboard.IsKeyDown(Key.Enter) || Keyboard.IsKeyDown(Key.Space) || Keyboard.IsKeyDown(Key.Apps))
                host.MoveFocus(new TraversalRequest(FocusNavigationDirection.First));
            else {host.Focusable=true;Keyboard.Focus(host);}
        }
        // A desktop child cannot own foreground activation for a tray popup.
        private void ShowTraySettings(Grid host)
        {
            var mouse=System.Windows.Forms.Cursor.Position;
            var area=System.Windows.Forms.Screen.FromPoint(mouse).WorkingArea;
            var units=PresentationSource.FromVisual(Window).CompositionTarget.TransformFromDevice;
            var pointer=units.Transform(new Point(mouse.X,mouse.Y));
            var topLeft=units.Transform(new Point(area.Left,area.Top));
            var bottomRight=units.Transform(new Point(area.Right,area.Bottom));
            host.Measure(new Size(double.PositiveInfinity,double.PositiveInfinity));
            var size=host.DesiredSize;
            var menu=new Window {Title="潮汐笺设置",Content=host,WindowStyle=WindowStyle.None,ResizeMode=ResizeMode.NoResize,
                WindowStartupLocation=WindowStartupLocation.Manual,SizeToContent=SizeToContent.WidthAndHeight,
                AllowsTransparency=true,Background=Brushes.Transparent,ShowInTaskbar=false,Topmost=true,
                Left=Math.Max(topLeft.X,Math.Min(pointer.X-6,bottomRight.X-size.Width)),
                Top=Math.Max(topLeft.Y,pointer.Y+size.Height<bottomRight.Y ? pointer.Y : Math.Min(pointer.Y,bottomRight.Y)-size.Height)};
            traySettings=menu;
            menu.Deactivated+=(s,e)=>{if(traySettings==menu)CloseFlyout();};
            menu.Closed+=(s,e)=>{if(traySettings==menu)traySettings=null;};
            menu.Show();menu.Activate();
        }
        private static TextBlock Label(string text,double size,Brush ink)
        {
            return new TextBlock {Text=text,FontSize=size,Foreground=ink,FontFamily=new FontFamily("Microsoft YaHei UI"),
                VerticalAlignment=VerticalAlignment.Center};
        }
        private Button MenuAction(string label,string icon,Action action,string trailing=null)
        {
            var line=new Grid();
            line.ColumnDefinitions.Add(new ColumnDefinition {Width=new GridLength(26)});
            line.ColumnDefinitions.Add(new ColumnDefinition());
            line.ColumnDefinitions.Add(new ColumnDefinition {Width=GridLength.Auto});
            line.Children.Add(icon=="pin" ? PinIcon(15) : Icon(icon,14,Paint("#79715F")));
            var text=Label(label,13,Paint("#39392F"));text.TextTrimming=TextTrimming.CharacterEllipsis;Grid.SetColumn(text,1);line.Children.Add(text);
            if (trailing!=null){var tail=Label(trailing,11,Paint("#847969"));Grid.SetColumn(tail,2);line.Children.Add(tail);}
            var button=new Button {Content=line,Height=33,Padding=new Thickness(5,0,9,0),HorizontalContentAlignment=HorizontalAlignment.Stretch};
            AutomationProperties.SetName(button,label);
            button.Click+=(s,e)=>{CloseFlyout();action();};return button;
        }
        private static Border Rule()
        {return new Border {Height=1,Background=Paint("#E2DACE"),Margin=new Thickness(5,5,5,5)};}
        private static void Section(StackPanel panel,string heading)
        {
            var t=Label(heading,11,Paint("#796F5F"));t.Margin=new Thickness(6,7,0,5);panel.Children.Add(t);
        }
        private void Options(StackPanel panel,string[] labels,int active,Action<int> choose,bool swatches=false)
        {
            var group=new UniformGrid {Rows=1};
            var track=new Border {CornerRadius=new CornerRadius(8),Padding=new Thickness(3),Child=group,Margin=new Thickness(3,0,3,3)};
            track.SetResourceReference(Border.BackgroundProperty,"TideSurface");
            Action mark=()=>{
                for(int i=0;i<group.Children.Count;i++)
                {
                    var b=(Button)group.Children[i];b.Background=i==active ? Brushes.White : Brushes.Transparent;
                    b.FontWeight=i==active ? FontWeights.SemiBold : FontWeights.Normal;
                    AutomationProperties.SetItemStatus(b,i==active ? "已选" : "");
                }
            };
            for(int i=0;i<labels.Length;i++)
            {
                int index=i;var option=new Button {Content=labels[i],Height=30,FontSize=12,Padding=new Thickness(1),
                    HorizontalContentAlignment=HorizontalAlignment.Center};
                if(swatches)
                {
                    var face=new StackPanel{Orientation=Orientation.Horizontal,VerticalAlignment=VerticalAlignment.Center};
                    face.Children.Add(TrayPreview(i));
                    face.Children.Add(Label(labels[i],11,Paint("#373936")));option.Content=face;
                }
                else
                {
                    option.Content=i==2 ? (FrameworkElement)Icon("clear",10,Paint("#8B8A80")) : RowMarker(i==1,false,0);
                    option.ToolTip=labels[i];
                }
                AutomationProperties.SetName(option,labels[i]);
                option.Click+=(s,e)=>{if(active!=index){active=index;choose(index);mark();}};group.Children.Add(option);
            }
            mark();panel.Children.Add(track);
        }
        private void ShowTrayMenu()
        {
            var panel=new StackPanel {Width=156};
            panel.Children.Add(MenuAction(PinLabel,"pin",SwitchMode));
            panel.Children.Add(MenuAction(book.Minimal ? "恢复基础模式" : "极简模式",book.Minimal ? "expand" : "minimal",()=>SetMinimal(!book.Minimal)));
            AddLoginOption(panel);
            panel.Children.Add(Rule());
            panel.Children.Add(MenuAction("退出潮汐笺","exit",()=>Window.Close()));
            ShowPanel(Btn("More"),panel,true,true,true);
        }
        private void More()
        {
            var panel=new StackPanel {Width=244};
            panel.Children.Add(ProductCard());
            if (undoAction!=null) panel.Children.Add(MenuAction(undoLabel,"restore",UndoLastChange,"Ctrl Z"));
            panel.Children.Add(Rule());
            Section(panel,"主题色");Options(panel,Themes.Select(t=>t.Name).ToArray(),Array.IndexOf(Themes,Palette),index=>{
                book.Theme=index;ApplyTheme();paintedSheet=null;Render();Changed();
            },true);
            Section(panel,"行首样式");Options(panel,new[]{"墨点","序号","无标记"},book.NoMarker ? 2 : book.Numbers ? 1 : 0,index=>{
                book.NoMarker=index==2;book.Numbers=index==1;Render();Changed();
            });
            AddTransparency(panel);
            panel.Children.Add(MenuAction("系统与天气","sun",()=>MonitorSettings(Btn("More"))));
            panel.Children.Add(Rule());
            AddLoginOption(panel);
            panel.Children.Add(MenuAction("退出潮汐笺","exit",()=>Window.Close()));
            ShowPanel(Btn("More"),panel,false,true);
        }
        private void RowMenu(Note note,FrameworkElement anchor,bool pointer)
        {
            var panel=new StackPanel {Width=144};
            if (!note.Done) panel.Children.Add(MenuAction("编辑","pen",()=>BeginEdit(note),"F2"));
            if (!note.Done || note.Idea) panel.Children.Add(MenuAction(note.Idea ? "移入手记" : "移入灵感",note.Idea ? "journal" : "spark",()=>TransferNote(note)));
            panel.Children.Add(MenuAction(note.Done ? (note.Idea ? "放回灵感" : "放回手记") : "归档",note.Done ? "restore" : "archive",()=>Mark(note), note.Done ? null : "中键"));
            panel.Children.Add(MenuAction("删除","trash",()=>DeleteNote(note)));
            ShowPanel(anchor,panel,pointer,false);
        }
        private void PeriodMenu(Note note,Button stamp)
        {
            var strip=new StackPanel {Orientation=Orientation.Horizontal};
            for (int i=0;i<Periods.Length;i++)
            {
                int slot=i;var ink=Paint(Inks[i]);bool chosen=Periods[i]==(note.Period ?? "");
                var content=new StackPanel {HorizontalAlignment=HorizontalAlignment.Center};
                content.Children.Add(Icon(SkyIcons[i],16,ink));
                var label=Label(i==0 ? "无" : Periods[i],13,ink);
                label.Margin=new Thickness(0,4,0,0);label.FontFamily=Serif;label.FontWeight=FontWeights.SemiBold;
                label.HorizontalAlignment=HorizontalAlignment.Center;content.Children.Add(label);
                var button=new Button {Content=content,Padding=new Thickness(2),Width=40,Height=47,Margin=new Thickness(1,0,1,0),
                    Background=chosen ? Paint(new[]{"#EAE5DA","#E3EDDE","#F5E9CE","#E0EFF7"}[i]) : Brushes.Transparent};
                AutomationProperties.SetName(button,SkyNames[i]);
                button.Click+=(s,e)=>{ CloseFlyout();note.Period=Periods[slot];Changed();SetStamp(note,stamp);if (slot!=0) Reveal(stamp); };
                strip.Children.Add(button);
            }
            ShowPanel(stamp,strip,false,true);
        }
        private void AttachTextMenu(TextBox box)
        {
            ContextMenuService.SetIsEnabled(box,false);
            Action<bool> open=pointer=>{
                var panel=new StackPanel {Width=140};
                string[] names={"剪切","复制","粘贴","全选"};
                string[] icons={"pen","archive","restore","check"};
                Action[] actions={box.Cut,box.Copy,box.Paste,box.SelectAll};
                for (int i=0;i<names.Length;i++)
                {
                    int index=i;
                    var button=MenuAction(names[i],icons[i],()=>{box.Focus();actions[index]();});
                    if (i<2) button.IsEnabled=box.SelectionLength>0;panel.Children.Add(button);
                }
                ShowPanel(box,panel,pointer,false);
            };
            box.PreviewMouseRightButtonUp+=(s,e)=>{open(true);e.Handled=true;};
            box.PreviewKeyDown+=(s,e)=>{if (e.Key==Key.Apps || (e.Key==Key.F10 && Keyboard.Modifiers==ModifierKeys.Shift)) {open(false);e.Handled=true;}};
        }
        private void NoticeDetails()
        {
            var button=Btn("HelpState");
            var label=Label(Convert.ToString(button.ToolTip),13,Paint("#814D37"));label.MaxWidth=245;
            label.TextWrapping=TextWrapping.Wrap;label.Margin=new Thickness(6);
            ShowPanel(button,label,false,true);
        }
    }
}
