using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace Zhaoxi
{
    internal static class PaperDialog
    {
        internal static bool Show(Window owner,string heading,string details,bool exitChoice)
        {
            var panel=new StackPanel {Margin=new Thickness(22)};
            var window=new Window {Title="潮汐录",Width=344,SizeToContent=SizeToContent.Height,WindowStyle=WindowStyle.None,
                ResizeMode=ResizeMode.NoResize,ShowInTaskbar=false,Topmost=true,Background=Brushes.FloralWhite,
                FontFamily=new FontFamily("Microsoft YaHei UI"),WindowStartupLocation=owner==null ? WindowStartupLocation.CenterScreen : WindowStartupLocation.CenterOwner,
                Content=new Border {Child=panel,BorderBrush=Brushes.Tan,BorderThickness=new Thickness(1)}};
            if (owner!=null) {window.Owner=owner;window.Resources.MergedDictionaries.Add(owner.Resources);}
            panel.Children.Add(new TextBlock {Text=heading,FontFamily=new FontFamily("Noto Serif SC, SimSun"),FontWeight=FontWeights.Bold,FontSize=21});
            panel.Children.Add(new TextBlock {Text=details,TextWrapping=TextWrapping.Wrap,FontSize=13,LineHeight=21,Margin=new Thickness(0,12,0,14)});
            var buttons=new StackPanel {Orientation=Orientation.Horizontal,HorizontalAlignment=HorizontalAlignment.Right};
            if (exitChoice)
            {
                var quit=new Button {Content="仍然退出",Padding=new Thickness(9,5,9,5)};
                quit.Click+=(s,e)=>window.DialogResult=true;buttons.Children.Add(quit);
            }
            var back=new Button {Content=exitChoice ? "返回便笺" : "关闭",Padding=new Thickness(10,5,10,5),IsCancel=true,IsDefault=true};
            back.Click+=(s,e)=>window.DialogResult=false;buttons.Children.Add(back);panel.Children.Add(buttons);
            return window.ShowDialog()==true;
        }
    }
}
