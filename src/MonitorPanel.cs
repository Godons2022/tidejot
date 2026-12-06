using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;

namespace Zhaoxi
{
    internal sealed partial class Notebook
    {
        private readonly Dictionary<string,List<KeyValuePair<DateTime,double>>> readings=new Dictionary<string,List<KeyValuePair<DateTime,double>>>();
        private Action redrawMonitorPanel;
        private bool weatherFailed;
        private int SampleSeconds {get{return book.MonitorInterval==1 || book.MonitorInterval==10 ? book.MonitorInterval : 3;}}

        private void RecordReading(string metric,double value)
        {
            List<KeyValuePair<DateTime,double>> points;
            if(!readings.TryGetValue(metric,out points))readings[metric]=points=new List<KeyValuePair<DateTime,double>>();
            DateTime now=DateTime.UtcNow;
            points.RemoveAll(p=>(now-p.Key).TotalSeconds>60);
            points.Add(new KeyValuePair<DateTime,double>(now,value));
        }
        private double LatestReading(string metric)
        {
            List<KeyValuePair<DateTime,double>> points;
            if(!readings.TryGetValue(metric,out points) || (DateTime.UtcNow-points.Last().Key).TotalSeconds>SampleSeconds*2+3)return double.NaN;
            return points.Last().Value;
        }
        private static bool IsRate(string metric){return metric=="上传" || metric=="下载" || metric=="网速";}
        private string Reading(string metric)
        {
            double n=LatestReading(metric);
            if(double.IsNaN(n))return "—";
            if(IsRate(metric))
                return n>=1048576 ? (n/1048576).ToString("0.#")+" M/s" : (n/1024).ToString("0")+" K/s";
            return n.ToString("0")+"%";
        }
        private void PaintReadings()
        {
            Get<TextBlock>("MetricOne").Text=FirstMetric;Get<TextBlock>("MetricTwo").Text=SecondMetric;
            Get<TextBlock>("ReadingOne").Text=Reading(FirstMetric);Get<TextBlock>("ReadingTwo").Text=Reading(SecondMetric);
            PaintCapsule(Get<ProgressBar>("UsageOne"),FirstMetric);
            PaintCapsule(Get<ProgressBar>("UsageTwo"),SecondMetric);
            if(redrawMonitorPanel!=null)redrawMonitorPanel();
        }
        private void PaintCapsule(ProgressBar bar,string metric)
        {
            double value=LatestReading(metric);
            bool available=!IsRate(metric) && !double.IsNaN(value);
            double target=available ? Math.Round(Math.Max(0,Math.Min(100,value))) : 0;
            if(Equals(bar.Tag,metric) && (bar.Visibility==Visibility.Visible)==available &&
                (double)bar.GetAnimationBaseValue(RangeBase.ValueProperty)==target)return;
            bool animate=available && bar.IsVisible && Equals(bar.Tag,metric) && SystemParameters.ClientAreaAnimation;
            double previous=bar.Value;
            bar.BeginAnimation(RangeBase.ValueProperty,null);
            bar.Value=target;
            bar.Visibility=available ? Visibility.Visible : Visibility.Hidden;
            bar.Tag=metric;
            AutomationProperties.SetName(bar,metric+"占用率");
            if(animate && Math.Abs(previous-bar.Value)>.1)
                bar.BeginAnimation(RangeBase.ValueProperty,Ease(previous,bar.Value,260));
        }
        private static readonly Dictionary<char,string> Skies=new Dictionary<char,string>{
            {'☀',"M10,6 A4,4 0 1 1 9.99,6 M10,1 V3 M10,17 V19 M1,10 H3 M17,10 H19 M3.5,3.5 L5,5 M15,15 L16.5,16.5 M16.5,3.5 L15,5 M5,15 L3.5,16.5"},
            {'☁',"M5,15 C.5,15 .5,8.5 5,8.4 C6.5,2.4 14,2.4 15.3,8.4 C20.5,8.4 20,15 16,15 Z"},
            {'⛅',"M3,8 A4,4 0 0 1 10,4 M5,1 L5,2 M1,4 L2,5 M9,1 L8,2 M6,16 C2,16 2,10.5 6,10 C7,5 14,4.5 15,10 Q20.5,10 19,14 Q18,16 16,16 Z"},
            {'≋',"M3,9 C3,5.5 6,4.5 8,5.4 C9.5,.8 16,2.1 16.4,6.4 Q19,7 18,9 M2,12 H15 M6,15 H19 M3,18 H12"},
            {'☂',"M2,11 Q10,-2 18,11 Q16,9.3 14,11 Q12,9.3 10,11 Q8,9.3 6,11 Q4,9.3 2,11 Z M10,11 V16 Q10,20 7,17"},
            {'❄',"M10,1 V19 M2,5 L18,15 M2,15 L18,5 M7,3 L10,6 L13,3 M7,17 L10,14 L13,17"},
            {'ϟ',"M11,1 L4,11 H9 L7,19 L17,7 H11 Z"}
        };
        private char lastSky;
        private void PaintWeather()
        {
            char sky=weatherText[0];string path;
            bool known=Skies.TryGetValue(sky,out path);
            var glyph=Get<Path>("SkyMark");
            if(lastSky!=sky){glyph.Data=known ? Geometry.Parse(path) : null;glyph.Visibility=known ? Visibility.Visible : Visibility.Collapsed;lastSky=sky;}
            Get<TextBlock>("WeatherReading").Text=known ? weatherText.Substring(1).Trim() : "—";
            if(redrawMonitorPanel!=null)redrawMonitorPanel();
        }
        private void Plot(Polyline line,Ellipse dot,string metric)
        {
            List<KeyValuePair<DateTime,double>> series;
            var points=new PointCollection();line.Points=points;dot.Visibility=Visibility.Collapsed;
            if(!readings.TryGetValue(metric,out series))return;
            var now=DateTime.UtcNow;
            double ceiling=metric=="上传" || metric=="下载" || metric=="网速" ? Math.Max(1,series.Where(p=>!double.IsNaN(p.Value)).Select(p=>p.Value).DefaultIfEmpty().Max()) : 100;
            DateTime previous=DateTime.MinValue;
            foreach(var sample in series)
            {
                var age=(now-sample.Key).TotalSeconds;
                if(age>60 || double.IsNaN(sample.Value)){points.Clear();continue;}
                if((sample.Key-previous).TotalSeconds>SampleSeconds*2+3)points.Clear();
                points.Add(new Point(1+94*(1-age/60),17-15*Math.Min(1,sample.Value/ceiling)));previous=sample.Key;
            }
            if(points.Count>0)
            {
                var end=points[points.Count-1];Canvas.SetLeft(dot,end.X-2);Canvas.SetTop(dot,end.Y-2);dot.Visibility=Visibility.Visible;
            }
        }
        private void MonitorSettings(FrameworkElement anchor)
        {
            var body=new StackPanel{Width=282,Margin=new Thickness(4)};
            var title=Label("系统与天气",20,Paint("#F5EDDB"));title.FontFamily=Serif;title.FontWeight=FontWeights.Bold;
            var show=new Button{FontSize=11,Padding=new Thickness(7,4,7,4),Foreground=Brushes.White,VerticalAlignment=VerticalAlignment.Center};
            var banner=new DockPanel();DockPanel.SetDock(show,Dock.Right);banner.Children.Add(show);banner.Children.Add(title);
            var cover=new Border{Child=banner,Padding=new Thickness(13,9,9,9),CornerRadius=new CornerRadius(8)};
            cover.SetResourceReference(Border.BackgroundProperty,"TideCover");body.Children.Add(cover);
            var header=new DockPanel{Margin=new Thickness(4,10,3,4)};
            var swap=new Button{Content="⇅  对调",FontSize=11,Padding=new Thickness(5,1,5,1),Foreground=Paint(Palette.Accent)};
            var cadence=new Button{Padding=new Thickness(5,1,5,1),FontSize=11,Foreground=Paint(Palette.Accent),ToolTip="切换采样间隔：1 秒、3 秒、10 秒"};
            AutomationProperties.SetName(cadence,"切换采样间隔");
            DockPanel.SetDock(swap,Dock.Right);header.Children.Add(swap);DockPanel.SetDock(cadence,Dock.Right);header.Children.Add(cadence);
            header.Children.Add(Label("最近一分钟",11,Paint("#766F62")));body.Children.Add(header);
            var slots=new UniformGrid{Columns=2};body.Children.Add(slots);
            var names=new TextBlock[2];var values=new TextBlock[2];var lines=new Polyline[2];var dots=new Ellipse[2];var tiles=new Button[2];int editingSlot=0;
            for(int i=0;i<2;i++)
            {
                int index=i;
                var stack=new StackPanel();var top=new DockPanel();
                names[i]=Label("",14,Paint(Palette.Deep));names[i].FontWeight=FontWeights.SemiBold;
                var position=Label(i==0 ? "上行" : "下行",10,Paint("#79776B"));DockPanel.SetDock(position,Dock.Right);
                top.Children.Add(position);top.Children.Add(names[i]);stack.Children.Add(top);
                values[i]=Label("—",26,Paint(Palette.Deep));values[i].FontFamily=new FontFamily("Georgia");stack.Children.Add(values[i]);
                var chart=new Canvas{Width=96,Height=19,HorizontalAlignment=HorizontalAlignment.Left,ClipToBounds=true};
                chart.Children.Add(new Line{X1=0,X2=96,Y1=17,Y2=17,Stroke=Paint(Palette.Line),StrokeThickness=.7});
                lines[i]=new Polyline{Stroke=Paint(Palette.Accent),StrokeThickness=1.5,StrokeLineJoin=PenLineJoin.Round};chart.Children.Add(lines[i]);
                dots[i]=new Ellipse{Width=4,Height=4,Fill=Paint(Palette.Accent)};chart.Children.Add(dots[i]);stack.Children.Add(chart);
                tiles[i]=new Button{Content=stack,Margin=new Thickness(2),Padding=new Thickness(9,5,9,4),HorizontalContentAlignment=HorizontalAlignment.Stretch};
                tiles[i].Click+=(s,e)=>{editingSlot=index;redrawMonitorPanel();};slots.Children.Add(tiles[i]);
            }
            var options=new UniformGrid{Columns=4,Margin=new Thickness(0,5,0,3)};body.Children.Add(options);
            foreach(string metric in Metrics)
            {
                string key=metric;
                var b=new Button{Content=key,Margin=new Thickness(2),Height=25,FontSize=13};
                b.Click+=(s,e)=>{
                    string first=FirstMetric,second=SecondMetric;
                    if(editingSlot==0){book.MonitorFirst=key;if(second==key)book.MonitorSecond=first;}
                    else{book.MonitorSecond=key;if(first==key)book.MonitorFirst=second;}
                    Changed();PaintReadings();UpdateMonitorLayout();
                };options.Children.Add(b);
            }
            body.Children.Add(Rule());
            var weatherRow=new DockPanel{Margin=new Thickness(4,2,2,3)};
            var toggle=new Button{FontSize=11,Padding=new Thickness(7,3,7,3)};
            DockPanel.SetDock(toggle,Dock.Right);weatherRow.Children.Add(toggle);
            weatherRow.Children.Add(Label("当地天气",14,Paint(Palette.Deep)));body.Children.Add(weatherRow);
            var location=new Grid();
            location.ColumnDefinitions.Add(new ColumnDefinition());location.ColumnDefinitions.Add(new ColumnDefinition{Width=GridLength.Auto});
            var city=new TextBox{Text=book.WeatherCity ?? "",BorderThickness=new Thickness(0),Background=Brushes.Transparent,Padding=new Thickness(8,5,0,5),MaxLength=80};
            AutomationProperties.SetName(city,"天气城市");AttachTextMenu(city);location.Children.Add(city);
            var hint=Label("自动定位",12,Paint("#77786E"));hint.Margin=new Thickness(8,0,0,0);hint.IsHitTestVisible=false;location.Children.Add(hint);
            var apply=new Button{Padding=new Thickness(7,3,7,3),Foreground=Paint(Palette.Accent),FontSize=11};
            Grid.SetColumn(apply,1);location.Children.Add(apply);
            var locationField=new Border{Background=Paint(Palette.Surface),Margin=new Thickness(3),CornerRadius=new CornerRadius(7),
                Padding=new Thickness(2),Child=location};
            body.Children.Add(locationField);
            var status=Label("",11,Paint("#6D736B"));status.TextWrapping=TextWrapping.Wrap;status.Margin=new Thickness(5,2,5,3);body.Children.Add(status);
            Action saveCity=()=>{
                string place=city.Text.Trim();if(book.WeatherCity!=place){book.WeatherCity=place;Changed();}
                nextWeather=DateTime.MinValue;UpdateMonitorLayout();
            };
            apply.Click+=(s,e)=>saveCity();
            WireEntryKeys(city,e=>{if(e.Key==Key.Enter){saveCity();e.Handled=true;}});
            show.Click+=(s,e)=>{book.HideMonitor=!book.HideMonitor;Changed();CloseFlyout();UpdateMonitorLayout();};
            toggle.Click+=(s,e)=>{book.HideWeather=!book.HideWeather;Changed();UpdateMonitorLayout();if(redrawMonitorPanel!=null)redrawMonitorPanel();};
            swap.Click+=(s,e)=>{string first=FirstMetric;book.MonitorFirst=SecondMetric;book.MonitorSecond=first;editingSlot=1-editingSlot;Changed();PaintReadings();UpdateMonitorLayout();};
            cadence.Click+=(s,e)=>{book.MonitorInterval=SampleSeconds==3 ? 10 : SampleSeconds==10 ? 1 : 3;Changed();UpdateMonitorLayout();cadence.Content=SampleSeconds+" 秒采样";};
            Action paint=()=>{
                cadence.Content=SampleSeconds+" 秒采样";
                show.Content=book.HideMonitor ? "显示到手记" : "从手记收起";
                for(int i=0;i<2;i++)
                {
                    string key=i==0 ? FirstMetric : SecondMetric;
                    names[i].Text=key;values[i].Text=Reading(key);Plot(lines[i],dots[i],key);
                    tiles[i].Background=Paint(i==editingSlot ? Palette.Line : Palette.Surface);
                    AutomationProperties.SetName(tiles[i],(i==0 ? "上行" : "下行")+" · "+key);
                    AutomationProperties.SetItemStatus(tiles[i],i==editingSlot ? "已选" : "");
                }
                foreach(Button b in options.Children)
                {
                    bool active=(string)b.Content==(editingSlot==0 ? FirstMetric : SecondMetric);
                    b.Background=active ? Paint(Palette.Deep) : Brushes.Transparent;b.Foreground=active ? Brushes.White : Paint(Palette.Deep);
                }
                bool dirty=city.Text.Trim()!=(book.WeatherCity ?? "");
                toggle.Content=book.HideWeather ? "已关闭" : "已开启";toggle.Background=Paint(book.HideWeather ? Palette.Paper : Palette.Surface);
                locationField.Visibility=status.Visibility=book.HideWeather ? Visibility.Collapsed : Visibility.Visible;
                hint.Visibility=city.Text.Length==0 ? Visibility.Visible : Visibility.Collapsed;
                apply.Content=dirty ? "应用" : "刷新";apply.IsEnabled=dirty || !fetching;
                status.Text=weatherFailed ? (weatherDetail==null ? "暂时无法获取天气" : "上次天气 · "+weatherDetail) :
                    weatherDetail ?? (fetching ? "正在获取天气…" : "按网络位置获取，也可输入城市");
            };
            city.TextChanged+=(s,e)=>paint();ShowPanel(anchor,body,false,true);
            var popup=flyout;redrawMonitorPanel=paint;
            popup.Closed+=(s,e)=>{if(redrawMonitorPanel==paint)redrawMonitorPanel=null;};paint();
        }

    }
}
