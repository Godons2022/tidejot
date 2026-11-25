using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Media.Animation;
using System.IO;

namespace Zhaoxi
{
    internal sealed partial class Notebook
    {
        private static string DateKey(DateTime date) {return date.ToString("yyyy-MM-dd",CultureInfo.InvariantCulture);}
        private static bool ReadDay(string text,out DateTime date)
        {
            return DateTime.TryParseExact((text ?? "").Trim(),new[]{"yyyy-M-d","yyyy/M/d","yyyy.M.d"},
                CultureInfo.InvariantCulture,DateTimeStyles.None,out date);
        }
        internal static DateTime NextDate(Occasion occasion,DateTime today)
        {
            DateTime first;
            if (!ReadDay(occasion.Day,out first)) return DateTime.MaxValue.Date;
            if (!occasion.Annual || first>=today) return first;
            int year=today.Year;
            var next=new DateTime(year,first.Month,Math.Min(first.Day,DateTime.DaysInMonth(year,first.Month)));
            if (next<today && year<9999)
                next=new DateTime(year+1,first.Month,Math.Min(first.Day,DateTime.DaysInMonth(year+1,first.Month)));
            return next;
        }
        private List<Occasion> OrderedDates()
        {
            DateTime today=DateTime.Today;
            return book.Occasions.Where(o=>o!=null && !String.IsNullOrWhiteSpace(o.Title) && NextDate(o,today)!=DateTime.MaxValue.Date)
                .OrderBy(o=>NextDate(o,today)<today).ThenBy(o=>Math.Abs((NextDate(o,today)-today).Days)).ToList();
        }
        private static string DaysLeft(int days)
        {return days==0 ? "今天" : (days>0 ? days+" 天后" : (-days)+" 天前");}
        private static readonly string[] ArtNames={"cake","poppy","sail","book"};
        private static readonly string[] ArtLabels={"生日蛋糕","虞美人","远帆","书卷"};
        private readonly Dictionary<string,BitmapImage> illustrations=new Dictionary<string,BitmapImage>();

        private static string ArtFor(Occasion entry)
        {
            if (entry==null) return "book";
            if (Array.IndexOf(ArtNames,entry.Artwork)>=0) return entry.Artwork;
            string text=entry.Title ?? "";
            if (new[]{"生日","生辰","寿辰","birthday"}.Any(k=>text.IndexOf(k,StringComparison.OrdinalIgnoreCase)>=0)) return "cake";
            if (new[]{"旅行","旅游","出发","出行","旅程","出游","度假","航班","出差"}.Any(text.Contains)) return "sail";
            if (entry.Annual || new[]{"纪念","周年","婚礼","结婚","相识"}.Any(text.Contains)) return "poppy";
            return "book";
        }
        private Image Illustration(string art,double width,double height)
        {
            BitmapImage source;
            if (!illustrations.TryGetValue(art,out source))
            {
                using (Stream stream=Asset(art+".png"))
                {
                    source=new BitmapImage();source.BeginInit();source.CacheOption=BitmapCacheOption.OnLoad;
                    source.StreamSource=stream;source.EndInit();source.Freeze();
                }
                illustrations.Add(art,source);
            }
            return new Image{Source=source,Width=width,Height=height,Stretch=Stretch.Uniform,
                IsHitTestVisible=false,SnapsToDevicePixels=true};
        }
        private ObjectAnimationUsingKeyFrames birthdayLoop;
        private Image OccasionIllustration(Occasion entry,string art,DateTime today)
        {
            if (entry==null || art!="cake" || NextDate(entry,today)!=today)
                return Illustration(art,54,53);

            if (birthdayLoop==null)
            {
                var loop=new ObjectAnimationUsingKeyFrames {RepeatBehavior=RepeatBehavior.Forever};
                using (Stream stream=Asset("birthday.gif"))
                {
                    var decoder=new GifBitmapDecoder(stream,BitmapCreateOptions.PreservePixelFormat,BitmapCacheOption.OnLoad);
                    foreach (var frame in decoder.Frames)
                    {
                        frame.Freeze();
                        var start=TimeSpan.FromMilliseconds(80*loop.KeyFrames.Count);
                        loop.KeyFrames.Add(new DiscreteObjectKeyFrame(frame,KeyTime.FromTimeSpan(start)));
                    }
                }
                loop.Duration=TimeSpan.FromMilliseconds(80*loop.KeyFrames.Count);
                loop.Freeze();birthdayLoop=loop;
            }
            var image=new Image {Name="BirthdayCandle",Width=54,Height=53,Stretch=Stretch.Uniform,
                IsHitTestVisible=false,Source=(ImageSource)birthdayLoop.KeyFrames[0].Value};
            AutomationProperties.SetName(image,"点着蜡烛的生日蛋糕");
            Action playback=()=>{
                bool play=image.IsLoaded && image.IsVisible && SystemParameters.ClientAreaAnimation;
                if (play!=image.HasAnimatedProperties)
                    image.BeginAnimation(Image.SourceProperty,play ? birthdayLoop : null);
            };
            image.Loaded+=(s,e)=>playback();
            image.IsVisibleChanged+=(s,e)=>playback();
            image.Unloaded+=(s,e)=>image.BeginAnimation(Image.SourceProperty,null);
            return image;
        }
        private Occasion browsedOccasion;

        private FrameworkElement OccasionHeader()
        {
            var dates=OrderedDates();
            int index=Math.Max(0,dates.IndexOf(browsedOccasion));
            var entry=dates.Count==0 ? null : dates[index];
            var card=new Border {CornerRadius=new CornerRadius(10),BorderThickness=new Thickness(1),
                BorderBrush=Paint("#E0D8CA"),Margin=new Thickness(0,4,0,5)};
            var layout=new DockPanel();
            var main=new Button {Padding=new Thickness(11,0,4,0),HorizontalContentAlignment=HorizontalAlignment.Stretch,
                ToolTip=entry==null ? "添加重要日" : "管理重要日"};
            AutomationProperties.SetName(main,"管理重要日");
            main.Click+=(s,e)=>{if (entry==null) DateEditor(main,null);else DateList(main);};
            Action<string> show=oldDigits=>{
                string art=ArtFor(entry);
                card.Background=Paint(art=="sail" ? "#ECF1ED" : art=="poppy" ? "#F6EEE8" : "#F5EFE4");
                main.Content=OccasionFace(entry,art,oldDigits);
            };
            if (dates.Count>1)
            {
                var next=ActionButton("下一个重要日","next",()=>{
                    int old=(NextDate(entry,DateTime.Today)-DateTime.Today).Days;
                    index=(index+1)%dates.Count;entry=dates[index];
                    browsedOccasion=index==0 ? null : entry;show(Math.Abs(old).ToString("D2"));
                });
                next.Width=24;next.Height=40;next.Padding=new Thickness(6,10,6,10);
                next.Margin=new Thickness(0,0,2,0);
                DockPanel.SetDock(next,Dock.Right);layout.Children.Add(next);
            }
            layout.Children.Add(main);card.Child=layout;show(null);return card;
        }
        private FrameworkElement OccasionFace(Occasion entry,string art,string oldDigits)
        {
            var face=new Grid {Margin=new Thickness(0,1,3,1)};
            face.ColumnDefinitions.Add(new ColumnDefinition());
            face.ColumnDefinitions.Add(new ColumnDefinition {Width=new GridLength(58)});
            face.ColumnDefinitions.Add(new ColumnDefinition {Width=GridLength.Auto});
            var lines=new StackPanel {VerticalAlignment=VerticalAlignment.Center};
            var title=Label(entry==null ? "添加重要日" : entry.Title,19,Paint("#473A2B"));
            title.FontFamily=Serif;title.FontWeight=FontWeights.SemiBold;title.TextTrimming=TextTrimming.CharacterEllipsis;
            title.ToolTip=entry==null ? null : entry.Title;
            lines.Children.Add(title);face.Children.Add(lines);
            var painting=OccasionIllustration(entry,art,DateTime.Today);painting.Opacity=.92;
            Grid.SetColumn(painting,1);face.Children.Add(painting);
            FrameworkElement counter;
            if (entry==null) counter=Icon("plus",17,Paint("#907049"));
            else
            {
                DateTime target=NextDate(entry,DateTime.Today);
                var date=Label(target.ToString("yyyy年MM月dd日",CultureInfo.InvariantCulture),11.5,Paint("#736B5B"));
                date.Margin=new Thickness(0,4,0,0);lines.Children.Add(date);
                counter=FlipCounter((target-DateTime.Today).Days,oldDigits);
            }
            Grid.SetColumn(counter,2);face.Children.Add(counter);return face;
        }
        private void DateList(FrameworkElement anchor)
        {
            var panel=new StackPanel {Width=230};
            var list=new StackPanel();
            foreach (Occasion item in OrderedDates())
            {
                Occasion current=item;
                list.Children.Add(MenuAction(current.Title,"calendar",()=>DateEditor(anchor,current),DaysLeft((NextDate(current,DateTime.Today)-DateTime.Today).Days)));
            }
            panel.Children.Add(new ScrollViewer {Content=list,MaxHeight=196,VerticalScrollBarVisibility=ScrollBarVisibility.Auto});
            panel.Children.Add(Rule());panel.Children.Add(MenuAction("添加重要日","plus",()=>DateEditor(anchor,null)));
            ShowPanel(anchor,panel,false,true);
        }
        private TextBox DateField(string label,string value)
        {
            var field=new TextBox{Text=value,FontSize=14,Padding=new Thickness(7,5,7,5),Background=Paint("#F1EBDF"),
                BorderThickness=new Thickness(0),Foreground=Paint("#38362D"),CaretBrush=Paint("#926949")};
            AutomationProperties.SetName(field,label);
            return field;
        }
        private void DateEditor(FrameworkElement anchor,Occasion existing)
        {
            var form=new StackPanel{Width=240,Margin=new Thickness(3)};
            string artwork=existing==null ? null : existing.Artwork;
            Section(form,"重要日");var name=DateField("重要日名称",existing==null ? "" : existing.Title);form.Children.Add(name);
            Section(form,"日期");var dateLine=new DockPanel();
            var field=DateField("日期",existing==null ? DateKey(DateTime.Today) : existing.Day);
            var calendar=new StackPanel{Visibility=Visibility.Collapsed};
            DateTime month;
            if (!ReadDay(field.Text,out month)) month=DateTime.Today;
            var choose=ActionButton("选择日期","calendar",()=>{
                DateTime entered;if (ReadDay(field.Text,out entered)) month=entered;
                calendar.Visibility=calendar.IsVisible ? Visibility.Collapsed : Visibility.Visible;
                if (calendar.Visibility==Visibility.Visible) DrawMonth(calendar,month,field);
            });
            DockPanel.SetDock(choose,Dock.Right);dateLine.Children.Add(choose);dateLine.Children.Add(field);form.Children.Add(dateLine);form.Children.Add(calendar);
            bool annual=existing!=null && existing.Annual;
            var cycle=new Button {FontSize=12,HorizontalAlignment=HorizontalAlignment.Left,Margin=new Thickness(0,6,0,0),Padding=new Thickness(9,3,9,3),
                ToolTip="生日等每年重复的日期"};
            Action period=()=>{cycle.Content=annual ? "↻  每年重复" : "↻  仅此一次";cycle.Background=annual ? Paint("#E5EBD9") : Brushes.Transparent;};
            period();AutomationProperties.SetName(cycle,"每年重复");cycle.Click+=(s,e)=>{annual=!annual;period();};form.Children.Add(cycle);
            form.Children.Add(ArtworkChoices(artwork,choice=>artwork=choice));
            var warning=Label("",11,Paint("#9A5338"));warning.Visibility=Visibility.Collapsed;form.Children.Add(warning);
            var footer=new DockPanel{LastChildFill=false,Margin=new Thickness(0,5,0,0)};
            var save=new Button {Content="保存",Padding=new Thickness(14,5,14,5),Background=Paint("#E8E0CC")};
            Action submit=()=>{
                DateTime chosen;
                if (name.Text.Trim().Length==0 || !ReadDay(field.Text,out chosen))
                {warning.Text=name.Text.Trim().Length==0 ? "请输入名称" : "日期格式为 yyyy-MM-dd";warning.Visibility=Visibility.Visible;return;}
                var entry=existing ?? new Occasion();entry.Title=name.Text.Trim();entry.Day=DateKey(chosen);entry.Annual=annual;entry.Artwork=artwork;
                if (existing==null) book.Occasions.Add(entry);
                CloseFlyout();Changed();PageChrome();input.Focus();
            };
            save.Click+=(s,e)=>submit(); DockPanel.SetDock(save,Dock.Right);footer.Children.Add(save);
            if (existing!=null)
            {
                var remove=new Button {Content="移除",Foreground=Paint("#986D52")};bool confirm=false;
                remove.Click+=(s,e)=>{if (!confirm){confirm=true;remove.Content="确认移除";return;}
                    CloseFlyout();book.Occasions.Remove(existing);Changed();PageChrome();input.Focus();};
                footer.Children.Add(remove);
            }
            form.Children.Add(footer);
            form.KeyDown+=(s,e)=>{if (e.Key==Key.Enter && e.OriginalSource is TextBox){submit();e.Handled=true;}};
            ShowPanel(anchor,form,false,true);name.Focus();name.SelectAll();
        }
        private FrameworkElement ArtworkChoices(string current,Action<string> choose)
        {
            var strip=new UniformGrid{Rows=1,Columns=5,Margin=new Thickness(0,6,0,2)};
            var buttons=new List<Button>();
            for (int i=-1;i<ArtNames.Length;i++)
            {
                string key=i<0 ? null : ArtNames[i];
                string name=i<0 ? "自动配图" : ArtLabels[i];
                var option=new Button{Height=31,Padding=new Thickness(2),FontSize=12,Tag=key,
                    HorizontalContentAlignment=HorizontalAlignment.Center,ToolTip=name,
                    Content=i<0 ? (object)"自动" : Illustration(key,33,25),
                    Background=key==current ? Paint("#E5DDCE") : Brushes.Transparent};
                AutomationProperties.SetName(option,name);
                option.Click+=(s,e)=>{
                    choose(key);
                    foreach(var b in buttons) b.Background=(string)b.Tag==key ? Paint("#E5DDCE") : Brushes.Transparent;
                };
                buttons.Add(option);strip.Children.Add(option);
            }
            return strip;
        }
        private void DrawMonth(StackPanel calendar,DateTime month,TextBox field)
        {
            calendar.Children.Clear();
            var bar=new DockPanel();var first=new DateTime(month.Year,month.Month,1);
            var prev=ActionButton("上个月","back",()=>DrawMonth(calendar,first.AddMonths(-1),field));
            prev.IsEnabled=first.Year>1 || first.Month>1;
            var next=ActionButton("下个月","next",()=>DrawMonth(calendar,first.AddMonths(1),field));
            next.IsEnabled=first.Year<9999 || first.Month<12;
            DockPanel.SetDock(prev,Dock.Left);DockPanel.SetDock(next,Dock.Right);bar.Children.Add(prev);bar.Children.Add(next);
            var monthLabel=Label(first.ToString("yyyy.MM"),12,Paint("#6D644E"));monthLabel.HorizontalAlignment=HorizontalAlignment.Center;bar.Children.Add(monthLabel);calendar.Children.Add(bar);
            var grid=new UniformGrid{Columns=7};
            foreach(char day in "一二三四五六日"){var label=Label(day.ToString(),10,Paint("#8B826E"));label.HorizontalAlignment=HorizontalAlignment.Center;grid.Children.Add(label);}
            int offset=((int)first.DayOfWeek+6)%7;
            for(int i=0;i<offset;i++) grid.Children.Add(new Border());
            for(int day=1;day<=DateTime.DaysInMonth(first.Year,first.Month);day++)
            {
                string iso=DateKey(new DateTime(first.Year,first.Month,day));
                var choice=new Button {Content=day.ToString(),FontSize=12,Height=23,Padding=new Thickness(1),
                    HorizontalContentAlignment=HorizontalAlignment.Center,Background=iso==field.Text ? Paint("#E7DCC6") : Brushes.Transparent};
                choice.Click+=(s,e)=>{field.Text=iso;calendar.Visibility=Visibility.Collapsed;field.Focus();};
                grid.Children.Add(choice);
            }
            calendar.Children.Add(grid);
        }
    }
}
