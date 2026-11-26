using System;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;

namespace Zhaoxi
{
    internal sealed partial class Notebook
    {
        private static bool ReadCalendarDay(string text,bool lunar,out DateTime result)
        {return lunar ? LunarDates.TryRead(text,out result) : OccasionDates.TryRead(text,out result);}

        private FrameworkElement CalendarInput(TextBox field,Func<bool> isLunar,Action<bool> setLunar)
        {
            var panel=new StackPanel{Margin=new Thickness(0,7,0,0)};
            var modes=new UniformGrid {Rows=1,Columns=2};
            var switcher=new Border {Child=modes,Background=Paint(Palette.Surface),Padding=new Thickness(2),CornerRadius=new CornerRadius(7),
                HorizontalAlignment=HorizontalAlignment.Left,Margin=new Thickness(0,0,0,5)};
            panel.Children.Add(switcher);
            var calendar=new StackPanel{Visibility=Visibility.Collapsed};
            var hint=Label("",11,Paint(Palette.Accent));hint.Margin=new Thickness(3,3,0,2);
            Action refresh=()=>{
                bool lunar=isLunar();DateTime picked;
                bool valid=ReadCalendarDay(field.Text,lunar,out picked);
                hint.Text=valid ? (lunar ? "公历 "+OccasionDates.Key(picked) : LunarDates.Caption(picked))
                    : lunar ? "例如二〇二六年八月十五" : "公历年-月-日";
                field.ToolTip=lunar ? "按农历年月日输入；闰月可从日历选择" : "按公历年月日输入";
                hint.ToolTip=lunar ? "每年按农历重复时，无对应闰月取同名常月；没有三十取当月末日。" : null;
                foreach(Button option in modes.Children)
                {
                    bool selected=(bool)option.Tag==lunar;
                    option.Background=selected ? Brushes.White : Brushes.Transparent;
                    option.Foreground=Paint(selected ? Palette.Deep : "#746F62");
                    AutomationProperties.SetItemStatus(option,selected ? "已选" : "");
                }
            };
            foreach(bool lunar in new[]{false,true})
            {
                var option=new Button{Content=lunar ? "农历" : "公历",Tag=lunar,Width=49,Height=25,FontSize=12,Padding=new Thickness(2),
                    HorizontalContentAlignment=HorizontalAlignment.Center};
                option.Click+=(s,e)=>{
                    if(lunar==isLunar())return;
                    DateTime current;bool valid=ReadCalendarDay(field.Text,isLunar(),out current);
                    if(valid && lunar && !LunarDates.Supports(current))
                    {hint.Text="农历支持 "+OccasionDates.Key(LunarDates.Min)+" 至 "+OccasionDates.Key(LunarDates.Max);return;}
                    setLunar(lunar);
                    if(valid)field.Text=lunar ? LunarDates.InputDate(current) : OccasionDates.Key(current);
                    refresh();
                    if(calendar.IsVisible)DrawMonth(calendar,valid ? current : DateTime.Today,field,lunar);
                };
                modes.Children.Add(option);
            }
            var line=new DockPanel();
            var choose=ActionButton("选择日期","calendar",()=>{
                if(calendar.IsVisible){calendar.Visibility=Visibility.Collapsed;return;}
                DateTime month;
                if(!ReadCalendarDay(field.Text,isLunar(),out month))month=DateTime.Today;
                DrawMonth(calendar,month,field,isLunar());calendar.Visibility=Visibility.Visible;
            });
            DockPanel.SetDock(choose,Dock.Right);line.Children.Add(choose);line.Children.Add(field);
            panel.Children.Add(line);panel.Children.Add(hint);panel.Children.Add(calendar);
            field.TextChanged+=(s,e)=>refresh();
            field.LostKeyboardFocus+=(s,e)=>{
                DateTime picked;
                if(isLunar() && LunarDates.TryRead(field.Text,out picked))field.Text=LunarDates.InputDate(picked);
            };
            refresh();return panel;
        }

        private void DrawMonth(StackPanel calendar,DateTime month,TextBox field,bool lunar)
        {
            calendar.Children.Clear();
            if(lunar && !LunarDates.Supports(month))month=month<LunarDates.Min ? LunarDates.Min : LunarDates.Max;
            var first=lunar ? LunarDates.MonthStart(month) : new DateTime(month.Year,month.Month,1);
            int count=lunar ? LunarDates.MonthLength(month) : DateTime.DaysInMonth(month.Year,month.Month);
            var bar=new DockPanel();
            var prev=ActionButton("上个月","back",()=>DrawMonth(calendar,first.AddDays(-1),field,lunar));
            var next=ActionButton("下个月","next",()=>DrawMonth(calendar,first.AddDays(count),field,lunar));
            prev.IsEnabled=first>(lunar ? LunarDates.Min : DateTime.MinValue);
            next.IsEnabled=first.AddDays(count-1)<(lunar ? LunarDates.Max : DateTime.MaxValue.Date);
            DockPanel.SetDock(prev,Dock.Left);DockPanel.SetDock(next,Dock.Right);bar.Children.Add(prev);bar.Children.Add(next);
            var heading=Label(lunar ? LunarDates.MonthTitle(first) : first.ToString("yyyy.MM"),13,Paint(Palette.Deep));
            heading.HorizontalAlignment=HorizontalAlignment.Center;bar.Children.Add(heading);calendar.Children.Add(bar);
            var grid=new UniformGrid{Columns=7};
            foreach(char day in "一二三四五六日")
            {
                var label=Label(day.ToString(),10,Paint("#80796B"));label.HorizontalAlignment=HorizontalAlignment.Center;grid.Children.Add(label);
            }
            for(int i=0;i<((int)first.DayOfWeek+6)%7;i++)grid.Children.Add(new Border());
            DateTime selected;bool valid=ReadCalendarDay(field.Text,lunar,out selected);
            for(int i=0;i<count;i++)
            {
                DateTime date=first.AddDays(i);
                string primary=lunar ? LunarDates.Cell(date,false) : date.Day.ToString();
                string secondary=lunar ? date.ToString("M/d") : LunarDates.Cell(date,true);
                var face=new StackPanel{VerticalAlignment=VerticalAlignment.Center};
                var top=Label(primary,12,Paint(Palette.Deep));top.HorizontalAlignment=HorizontalAlignment.Center;face.Children.Add(top);
                var bottom=Label(secondary,9,Paint("#736F66"));bottom.HorizontalAlignment=HorizontalAlignment.Center;face.Children.Add(bottom);
                var choice=new Button{Content=face,Height=34,Padding=new Thickness(0),HorizontalContentAlignment=HorizontalAlignment.Center,
                    ToolTip=OccasionDates.Key(date)+"  "+LunarDates.Caption(date),Background=valid && date==selected ? Paint(Palette.Surface) : Brushes.Transparent};
                AutomationProperties.SetName(choice,primary);
                choice.Click+=(s,e)=>{field.Text=lunar ? LunarDates.InputDate(date) : OccasionDates.Key(date);calendar.Visibility=Visibility.Collapsed;field.Focus();};
                grid.Children.Add(choice);
            }
            calendar.Children.Add(grid);
        }
    }
}
