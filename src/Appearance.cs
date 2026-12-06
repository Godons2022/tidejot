using System;
using System.Diagnostics;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;

namespace Zhaoxi
{
    internal sealed partial class Notebook
    {
        private sealed class Colorway
        {
            public readonly string Name,Paper,Surface,Line,Accent,Deep;
            public Colorway(string name,string paper,string surface,string line,string accent,string deep)
            {Name=name;Paper=paper;Surface=surface;Line=line;Accent=accent;Deep=deep;}
        }
        private static readonly Colorway[] Themes={
            new Colorway("海湾","#F5F8F6","#E3EDEA","#CBDAD4","#326962","#203F43"),
            new Colorway("沙岸","#FCF8F0","#F1E9D9","#DFD3BD","#866740","#50432D"),
            new Colorway("暮霞","#FCF6F5","#F1E3E3","#DFCCCD","#925E70","#583D50"),
            new Colorway("雾蓝","#F5F7FB","#E3EAF3","#CDD7E5","#516E94","#30435F")
        };
        private Colorway Palette {get{return Themes[book.Theme>=0 && book.Theme<Themes.Length ? book.Theme : 0];}}
        private static Color ThemeColor(string value){return (Color)ColorConverter.ConvertFromString(value);}
        private void ApplyTheme()
        {
            var p=Palette;
            var cover=new LinearGradientBrush(ThemeColor(p.Deep),ThemeColor(p.Accent),16);
            Window.Resources["TideCover"]=cover;Window.Resources["TideDeep"]=Paint(p.Deep);Window.Resources["TideAccent"]=Paint(p.Accent);
            Window.Resources["TideSurface"]=Paint(p.Surface);
            Window.Resources["TidePaper"]=Paint(p.Paper);
            Window.Resources["TideLine"]=Paint(p.Line);
            var paper=Get<Border>("Paper");
            ApplyTransparency();
            paper.Background=Paint(p.Paper);paper.BorderBrush=Paint(p.Line);
            Get<Border>("ArchiveCover").Background=cover;
            var composer=Get<Border>("Composer");
            composer.Background=Paint(p.Surface);composer.BorderBrush=paper.BorderBrush;
            Get<Path>("BrandMark").Fill=Paint(p.Accent);
            Get<TextBlock>("SheetName").Foreground=Paint(p.Deep);
            Get<TextBlock>("Heading").Foreground=Paint(p.Deep);
            input.CaretBrush=Paint(p.Accent);
            UpdatePin();
            if(tray!=null) UpdateTrayArt();
        }
        private static readonly string[] TrayFiles={"bay.ico","sand.ico","dusk.ico","mist.ico"};
        private readonly BitmapSource[] trayPreviews=new BitmapSource[TrayFiles.Length];
        private Image TrayPreview(int index)
        {
            if(trayPreviews[index]==null)
            {
                using(var stream=Asset(TrayFiles[index]))
                {
                    var decoder=new IconBitmapDecoder(stream,BitmapCreateOptions.None,BitmapCacheOption.OnLoad);
                    foreach(var frame in decoder.Frames)
                    {
                        trayPreviews[index]=frame;
                        if(frame.PixelWidth>=32)break;
                    }
                    trayPreviews[index].Freeze();
                }
            }
            return new Image{Source=trayPreviews[index],Width=17,Height=17,Margin=new Thickness(0,0,3,0)};
        }
        private void UpdateTrayArt()
        {
            var old=trayIcon;
            using(var stream=Asset(TrayFiles[Array.IndexOf(Themes,Palette)]))
            using(var source=new System.Drawing.Icon(stream,System.Windows.Forms.SystemInformation.SmallIconSize))
                trayIcon=(System.Drawing.Icon)source.Clone();
            tray.Icon=trayIcon;
            if(old!=null) old.Dispose();
        }
        private FrameworkElement ProductCard()
        {
            var panel=new Grid{Margin=new Thickness(12,0,12,0),ClipToBounds=true};
            panel.Children.Add(new Path{Data=Geometry.Parse("M82,55 C115,54 125,22 160,31 S209,47 239,7 M89,62 C123,61 132,32 163,40 S210,56 240,18 M105,65 C136,62 145,44 170,50 S216,62 244,30"),
                Stroke=Paint("#A8C6B9"),Opacity=.48,StrokeThickness=.85,IsHitTestVisible=false});
            var group=new StackPanel{Orientation=Orientation.Horizontal,VerticalAlignment=VerticalAlignment.Center};
            group.Children.Add(new Path{Data=(Geometry)Window.FindResource("TideMark"),Stretch=Stretch.Uniform,
                Width=32,Height=32,Fill=Paint("#F5EDDB")});
            var name=Label("潮汐笺",21,Paint("#F5EDDB"));name.FontFamily=Serif;name.FontWeight=FontWeights.Bold;
            var names=new StackPanel{Margin=new Thickness(10,0,0,0),VerticalAlignment=VerticalAlignment.Center};
            names.Children.Add(name);
            var english=Label("TideJot",12,Paint("#E2E5D8"));english.FontFamily=new FontFamily("Georgia");
            names.Children.Add(english);group.Children.Add(names);panel.Children.Add(group);
            var card=new Border{Height=62,Child=panel,Margin=new Thickness(3,2,3,5),CornerRadius=new CornerRadius(9),
                Cursor=Cursors.Hand,Focusable=true,ToolTip="双击打开 GitHub 主页"};
            card.SetResourceReference(Border.BackgroundProperty,"TideCover");
            AutomationProperties.SetName(card,"潮汐笺 TideJot · GitHub 主页");
            Action open=()=>{
                try{CloseFlyout();Process.Start(new ProcessStartInfo("https://github.com/Godons2022/tidejot"){UseShellExecute=true});}
                catch(System.ComponentModel.Win32Exception){Say("无法打开默认浏览器。");}
            };
            card.MouseLeftButtonDown+=(s,e)=>{if(e.ClickCount==2)open();e.Handled=true;};
            card.KeyDown+=(s,e)=>{if(e.Key==Key.Enter){open();e.Handled=true;}};
            return card;
        }
        private void ApplyTransparency()
        {
            Desktop.SetTransparency(hwnd,book.Transparency);
        }
        private void AddTransparency(StackPanel panel)
        {
            var row=new DockPanel{Margin=new Thickness(6,8,6,0)};
            var percent=Label("",11,Paint(Palette.Accent));DockPanel.SetDock(percent,Dock.Right);row.Children.Add(percent);
            row.Children.Add(Label("页面透明度",11,Paint("#796F5F")));panel.Children.Add(row);
            var slider=new Slider{Minimum=0,Maximum=60,SmallChange=1,LargeChange=5,TickFrequency=1,IsSnapToTickEnabled=true,
                IsMoveToPointEnabled=true,Value=Math.Max(0,Math.Min(60,book.Transparency)),Margin=new Thickness(7,0,7,0),
                Style=(Style)Window.FindResource("PaperSlider")};
            AutomationProperties.SetName(slider,"页面透明度");percent.Text=slider.Value+"%";
            slider.ValueChanged+=(s,e)=>{
                book.Transparency=(int)Math.Round(slider.Value);percent.Text=slider.Value+"%";
                ApplyTransparency();dirty=true;draftTimer.Stop();draftTimer.Start();
            };
            panel.Children.Add(slider);
        }
    }
}
