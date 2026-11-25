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
            Btn("SwitchPage").Click+=(s,e)=>Navigate(sheet==Sheet.Today ? Sheet.Ideas : Sheet.Today);
        }
        private void Navigate(Sheet target)
        {
            if (book.Minimal || sheet==target) return;
            CloseFlyout();EndEdit(true);CancelDrag();
            var previousSheet=sheet;
            var previousFrame=CapturePage();
            FinishPageSwipe(false);
            scrollPositions[(int)sheet]=Get<ScrollViewer>("Scroll").VerticalOffset;
            if (target==Sheet.Archive) {returnSheet=sheet;archiveIdeas=false;}
            sheet=target;selected=null;
            changingPage=true;
            try {input.Text=archive ? "" : CurrentDraft;input.CaretIndex=input.Text.Length;}
            finally {changingPage=false;}
            Render();Get<ScrollViewer>("Scroll").ScrollToVerticalOffset(archive ? 0 : scrollPositions[(int)sheet]);
            TurnPage(previousFrame,sheet==Sheet.Today || previousSheet==Sheet.Archive ? -1 : 1);
            if (!archive) input.Focus();
        }
        private void PageChrome()
        {
            Get<Grid>("TodayHeader").Visibility=sheet==Sheet.Today ? Visibility.Visible : Visibility.Collapsed;
            var header=Get<Grid>("OtherHeader");header.Children.Clear();
            header.Visibility=sheet==Sheet.Today ? Visibility.Collapsed : Visibility.Visible;
            Get<Border>("Composer").Visibility=archive ? Visibility.Collapsed : Visibility.Visible;
            var body=Get<Grid>("Body"); Grid.SetRowSpan(body,archive ? 2 : 1);
            body.Margin=archive ? new Thickness(22,3,18,12) : new Thickness(14,3,11,3);
            ApplyModeLayout();
            UpdateNavigation();
            paintedSheet=sheet;
            Get<TextBlock>("Hint").Text=ideas ? "记下刚才的想法…" : "记下一件事…";
            AutomationProperties.SetName(input,ideas ? "记录灵感" : "记录内容");
            if (ideas) header.Children.Add(OccasionHeader());
            if (archive) header.Children.Add(ArchiveHeader());
        }
        private FrameworkElement ArchiveHeader()
        {
            var panel=new DockPanel {Margin=new Thickness(3,1,0,2)};
            var stack=new StackPanel {VerticalAlignment=VerticalAlignment.Center};
            var heading=Label("藏页",26,Paint("#514B3B"));heading.FontFamily=Serif;heading.FontWeight=FontWeights.Bold;
            stack.Children.Add(heading);
            var tabs=new StackPanel{Orientation=Orientation.Horizontal,Margin=new Thickness(0,4,0,0)};
            foreach (bool isIdea in new[]{false,true})
            {
                bool choice=isIdea;
                var button=new Button {Content=(choice ? "灵感" : "事情")+"  "+book.Notes.Count(n=>n.Done && n.Idea==choice),
                    Background=choice==archiveIdeas ? Paint("#E7E3D5") : Brushes.Transparent,
                    Foreground=Paint(choice==archiveIdeas ? "#504C39" : "#827B6B"),FontSize=12,Padding=new Thickness(10,3,10,3)};
                AutomationProperties.SetName(button,choice ? "归档灵感" : "归档事情");
                button.Click+=(s,e)=>{archiveIdeas=choice;selected=null;Render();Get<ScrollViewer>("Scroll").ScrollToTop();};
                tabs.Children.Add(button);
            }
            stack.Children.Add(tabs);panel.Children.Add(stack);return panel;
        }
        private void RenderArchive()
        {
            foreach (var group in page.OrderByDescending(n=>n.Archived,StringComparer.Ordinal).GroupBy(n=>DayPart(n.Archived)))
            {
                var band=new DockPanel{Margin=new Thickness(0,8,1,2)};
                var date=Label(group.Key=="" ? "日期未记录" : group.Key.Replace("-","."),12,Paint("#82765E"));
                date.FontWeight=FontWeights.SemiBold;date.Margin=new Thickness(0,0,8,0);band.Children.Add(date);
                band.Children.Add(new Border{Height=1,Background=Paint("#DCD5C5"),VerticalAlignment=VerticalAlignment.Center});
                rows.Children.Add(band);
                foreach (Note record in group)
                {
                    Note note=record;
                    var entry=new Border{BorderBrush=Paint("#D9D0B9"),BorderThickness=new Thickness(2,0,0,0),Margin=new Thickness(3,3,0,3),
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
