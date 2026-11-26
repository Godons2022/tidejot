using System;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace Zhaoxi
{
    internal enum Sheet { Today, Ideas, Archive }

    internal sealed partial class Notebook
    {
        private Sheet sheet,returnSheet;
        private bool archiveIdeas,changingPage;
        private DateTime visibleDay=DateTime.Today;
        private bool archive { get { return sheet==Sheet.Archive; } }
        private bool ideas { get { return sheet==Sheet.Ideas; } }
        private string CurrentDraft
        {
            get { return (ideas ? book.IdeaDraft : book.Draft) ?? ""; }
            set { if (ideas) book.IdeaDraft=value; else book.Draft=value; }
        }
        private static string StampNow()
        {return DateTime.Now.ToString("yyyy-MM-ddTHH:mm:ss.fffffff",CultureInfo.InvariantCulture);}
        private static string DayPart(string stamp)
        {return !String.IsNullOrEmpty(stamp) && stamp.Length>=10 ? stamp.Substring(0,10) : "";}
        private static string DateDetails(Note note)
        {
            string created=DayPart(note.Created),closed=DayPart(note.Archived);
            return "创建　"+(created=="" ? "未记录" : created)+(note.Done ? "\n归档　"+(closed=="" ? "未记录" : closed) : "");
        }
        private void WirePages()
        {
            WirePageSwipe();
            Get<Image>("ArchiveBooks").Source=Illustration("book",88,70).Source;
            Btn("SwitchPage").Click+=(s,e)=>Navigate(sheet==Sheet.Today ? Sheet.Ideas : Sheet.Today);
        }
        private Sheet AdjacentPage(int direction)
        {
            return (Sheet)Math.Max((int)Sheet.Today,Math.Min((int)Sheet.Archive,(int)sheet+direction));
        }
        private void Navigate(Sheet target)
        {
            if (book.Minimal || sheet==target) return;
            CloseDateEditor();CloseFlyout();EndEdit(true);CancelDrag();
            var previousSheet=sheet;
            bool follow=trackingPageSwipe && previewTarget==target && dragFrame!=null;
            var previousFrame=follow ? dragFrame : CapturePage();
            double carried=follow ? PageOffset.X : 0;
            FinishPageSwipe(false);
            ResetSlide();
            scrollPositions[(int)sheet]=Get<ScrollViewer>("Scroll").VerticalOffset;
            if (target==Sheet.Archive) {returnSheet=sheet;archiveIdeas=false;}
            selected=null;
            ShowPage(target,EntryOffset(target));
            SlideIn(previousFrame,previousSheet,carried);
            if (!archive) input.Focus();
        }
        private double EntryOffset(Sheet target)
        {
            return target==Sheet.Archive ? 0 : scrollPositions[(int)target];
        }
        private void ShowPage(Sheet target,double offset)
        {
            sheet=target;changingPage=true;
            try {input.Text=archive ? "" : CurrentDraft;input.CaretIndex=input.Text.Length;}
            finally {changingPage=false;}
            Render();Get<ScrollViewer>("Scroll").ScrollToVerticalOffset(offset);
        }
        private void PageChrome()
        {
            Get<Grid>("TodayHeader").Visibility=sheet==Sheet.Today ? Visibility.Visible : Visibility.Collapsed;
            var header=Get<Grid>("OtherHeader");header.Children.Clear();
            Get<Border>("ArchiveCover").Visibility=archive ? Visibility.Visible : Visibility.Collapsed;
            header.Visibility=sheet==Sheet.Today ? Visibility.Collapsed : Visibility.Visible;
            Get<Border>("Composer").Visibility=archive ? Visibility.Collapsed : Visibility.Visible;
            var body=Get<Grid>("Body"); Grid.SetRowSpan(body,archive ? 2 : 1);
            body.Margin=archive ? new Thickness(22,3,18,12) : new Thickness(14,3,11,3);
            ApplyModeLayout();
            Get<TextBlock>("SheetName").Text=archive ? "藏页" : ideas ? "灵感" : "手记";
            UpdateNavigation();
            paintedSheet=sheet;
            Get<TextBlock>("Hint").Text=ideas ? "记下刚才的想法…" : "记下一件事…";
            AutomationProperties.SetName(input,ideas ? "记录灵感" : "记录内容");
            if (ideas) header.Children.Add(OccasionHeader());
            if (archive) header.Children.Add(ArchiveHeader());
        }
        private FrameworkElement ArchiveHeader()
        {
            var tabs=new StackPanel{Orientation=Orientation.Horizontal,VerticalAlignment=VerticalAlignment.Bottom,Margin=new Thickness(2,0,0,0)};
            foreach (bool isIdea in new[]{false,true})
            {
                bool choice=isIdea;
                bool active=choice==archiveIdeas;
                var button=new Button {Content=(choice ? "灵感" : "事情")+"  "+book.Notes.Count(n=>n.Done && n.Idea==choice),
                    Background=active ? Paint(Palette.Surface) : Brushes.Transparent,Margin=new Thickness(0,0,5,0),
                    FontWeight=active ? FontWeights.SemiBold : FontWeights.Normal,
                    Foreground=Paint(active ? Palette.Deep : "#6E6A5D"),FontSize=12,Padding=new Thickness(11,4,11,4)};
                AutomationProperties.SetName(button,choice ? "归档灵感" : "归档事情");
                button.Click+=(s,e)=>{archiveIdeas=choice;selected=null;Render();Get<ScrollViewer>("Scroll").ScrollToTop();};
                tabs.Children.Add(button);
            }
            return tabs;
        }
        private void RenderArchive()
        {
            foreach (var group in page.OrderByDescending(n=>n.Archived,StringComparer.Ordinal).GroupBy(n=>DayPart(n.Archived)))
            {
                var band=new DockPanel{Margin=new Thickness(0,9,1,3)};
                band.Children.Add(new Border {Width=5,Height=5,CornerRadius=new CornerRadius(2.5),VerticalAlignment=VerticalAlignment.Center,
                    Background=Paint("#A88963"),Margin=new Thickness(0,0,7,0)});
                var date=Label(group.Key=="" ? "日期未记录" : group.Key.Replace("-","."),13,Paint(Palette.Accent));
                date.FontFamily=new FontFamily("Georgia, Microsoft YaHei UI");
                date.FontWeight=FontWeights.SemiBold;date.Margin=new Thickness(0,0,8,0);band.Children.Add(date);
                band.Children.Add(new Border{Height=1,Background=Paint("#DCD5C5"),VerticalAlignment=VerticalAlignment.Center});
                rows.Children.Add(band);
                foreach (Note record in group)
                {
                    Note note=record;
                    var entry=new Border{Tag=note,BorderBrush=Paint("#D5D9CA"),BorderThickness=new Thickness(1,0,0,0),Margin=new Thickness(2,1,0,1),
                        Padding=new Thickness(10,4,3,4),Background=Brushes.Transparent,Focusable=true,ToolTip=DateDetails(note)};
                    entry.CornerRadius=new CornerRadius(0,6,6,0);AttachRowFeedback(entry);
                    var grid=new Grid(); grid.ColumnDefinitions.Add(new ColumnDefinition());grid.ColumnDefinitions.Add(new ColumnDefinition{Width=GridLength.Auto});
                    var title=Label(note.Text,15,Paint("#38372F"));title.TextWrapping=TextWrapping.Wrap;grid.Children.Add(title);
                    string created=DayPart(note.Created);
                    var start=Label(created=="" ? "—" : created.Substring(5).Replace("-","."),11,Paint("#837B68"));
                    start.ToolTip="创建日期 · "+(created=="" ? "未记录" : created);
                    var meta=new StackPanel{Orientation=Orientation.Horizontal,Margin=new Thickness(7,0,1,0),VerticalAlignment=VerticalAlignment.Center};
                    var glyph=Icon("pen",9,Paint("#9A907C"));glyph.Margin=new Thickness(0,0,4,0);meta.Children.Add(glyph);meta.Children.Add(start);
                    Grid.SetColumn(meta,1);grid.Children.Add(meta);entry.Child=grid;rows.Children.Add(entry);
                    entry.MouseRightButtonUp+=(s,e)=>{RowMenu(note,entry,true);e.Handled=true;};
                    entry.KeyDown+=(s,e)=>{if (e.Key==Key.Apps || e.Key==Key.Enter){RowMenu(note,entry,false);e.Handled=true;}};
                }
            }
        }
    }
}
