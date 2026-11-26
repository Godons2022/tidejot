using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Automation;
using System.Windows.Threading;

namespace Zhaoxi
{
    internal sealed class ArchiveBox : FrameworkElement
    {
        internal static readonly DependencyProperty ProgressProperty=DependencyProperty.Register(
            "Progress",typeof(double),typeof(ArchiveBox),new FrameworkPropertyMetadata(0.0,FrameworkPropertyMetadataOptions.AffectsRender));
        internal double Progress {get{return (double)GetValue(ProgressProperty);}set{SetValue(ProgressProperty,value);}}
        private static readonly Brush Board=new SolidColorBrush(Color.FromRgb(171,185,149));
        private static readonly Brush Inside=new SolidColorBrush(Color.FromRgb(104,122,91));
        private static readonly Brush Paper=new SolidColorBrush(Color.FromRgb(255,249,230));
        private static readonly Pen Ink=new Pen(new SolidColorBrush(Color.FromRgb(71,89,62)),1.25);
        internal ArchiveBox(){Width=30;Height=29;IsHitTestVisible=false;}
        internal bool Journal;
        protected override void OnRender(DrawingContext dc)
        {
            if(Journal)
            {
                double t=Math.Min(1,Progress);
                dc.DrawRoundedRectangle(Board,Ink,new Rect(9,5,15,20),2,2);
                dc.DrawLine(Ink,new Point(12,6),new Point(12,24));
                dc.PushTransform(new RotateTransform(-12*(1-t),14,15));
                var slip=new Rect(2+t*10,9-t*2,11,12);
                dc.DrawRoundedRectangle(Paper,Ink,slip,1,1);
                dc.DrawLine(Ink,new Point(slip.X+2,slip.Y+4),new Point(slip.X+8,slip.Y+4));
                dc.DrawLine(Ink,new Point(slip.X+2,slip.Y+7),new Point(slip.X+6,slip.Y+7));
                dc.Pop();return;
            }
            double open=Progress<=1 ? Math.Min(1,Progress*1.25) : 1-Math.Max(0,(Progress-1.55)/.45);
            open=Math.Max(0,open);
            double drop=Math.Max(0,Math.Min(1,(Progress-1)/.64));
            dc.DrawRoundedRectangle(Inside,Ink,new Rect(5,15,20,4),1,1);
            // The slip rises behind the box as the lid opens, then falls through the slot.
            dc.PushTransform(new RotateTransform(-7*open,15,16));
            double top=15-9*open+11*drop;
            if (top<16)
            {
                dc.DrawRoundedRectangle(Paper,Ink,new Rect(10,top,10,12),1,1);
                dc.DrawLine(Ink,new Point(12,top+4),new Point(17,top+4));
            }
            dc.Pop();
            dc.DrawRoundedRectangle(Board,Ink,new Rect(6,17,18,9),1.5,1.5);
            dc.DrawLine(Ink,new Point(12.5,20.5),new Point(17.5,20.5));
            dc.PushTransform(new RotateTransform(-31*open,5,16));
            dc.DrawRoundedRectangle(Paper,Ink,new Rect(4.5,14.5,21,3),1,1);
            dc.Pop();
        }
    }
    internal sealed partial class Notebook
    {
        private Button archiveReceipt;
        private readonly DispatcherTimer receiptTimer=new DispatcherTimer{Interval=TimeSpan.FromSeconds(3.5)};
        private void DismissArchiveUndo()
        {
            receiptTimer.Stop();
            if(archiveReceipt==null)return;
            Get<Canvas>("ArchiveMotion").Children.Remove(archiveReceipt);archiveReceipt=null;
        }
        private void ShowArchiveUndo(Point origin)
        {
            var overlay=Get<Canvas>("ArchiveMotion");
            var result=new ArchiveBox {Progress=2};
            var badge=new Button {Content=result,Width=34,Height=29,Padding=new Thickness(0),Background=Paint(Palette.Surface),
                HorizontalContentAlignment=HorizontalAlignment.Center,ToolTip="撤销这次归档"};
            AutomationProperties.SetName(badge,"撤销这次归档");
            badge.Click+=(s,e)=>{if(archiveReceipt==badge)UndoLastChange();};
            badge.MouseEnter+=(s,e)=>{badge.Content=Icon("restore",16,Paint(Palette.Accent));receiptTimer.Stop();};
            badge.MouseLeave+=(s,e)=>{badge.Content=result;if(archiveReceipt==badge)receiptTimer.Start();};
            Canvas.SetLeft(badge,Math.Max(0,Math.Min(overlay.ActualWidth-34,origin.X)));
            Canvas.SetTop(badge,Math.Max(0,Math.Min(overlay.ActualHeight-29,origin.Y)));
            archiveReceipt=badge;overlay.Children.Add(badge);
            if(SystemParameters.ClientAreaAnimation)result.BeginAnimation(ArchiveBox.ProgressProperty,Ease(1,2,225));
            receiptTimer.Start();
        }
    }
}
