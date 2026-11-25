using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;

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
        protected override void OnRender(DrawingContext dc)
        {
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
        private void FinishArchiveAnimation(Border card)
        {
            if (!SystemParameters.ClientAreaAnimation) return;
            var grid=(Grid)card.Child;
            var pocket=(Border)grid.Children[grid.Children.Count-1];
            var overlay=Get<Canvas>("ArchiveMotion");
            var box=(ArchiveBox)pocket.Child;
            Point origin=box.TranslatePoint(new Point(0,0),overlay);
            var result=new ArchiveBox {Progress=2};
            var badge=new Border {Child=result,Background=Paint("#E2E8D7"),CornerRadius=new CornerRadius(6),IsHitTestVisible=false};
            Canvas.SetLeft(badge,origin.X);Canvas.SetTop(badge,origin.Y);overlay.Children.Add(badge);
            result.BeginAnimation(ArchiveBox.ProgressProperty,Ease(1,2,225));
            var fade=Ease(1,0,95);fade.BeginTime=TimeSpan.FromMilliseconds(165);
            fade.Completed+=(s,e)=>overlay.Children.Remove(badge);
            badge.BeginAnimation(UIElement.OpacityProperty,fade);
        }
    }
}
