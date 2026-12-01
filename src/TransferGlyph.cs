using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace Zhaoxi
{
    internal abstract class SwipeGlyph : FrameworkElement
    {
        internal static readonly DependencyProperty ProgressProperty=DependencyProperty.Register(
            "Progress",typeof(double),typeof(SwipeGlyph),new FrameworkPropertyMetadata(0.0,FrameworkPropertyMetadataOptions.AffectsRender));
        internal double Progress {get{return (double)GetValue(ProgressProperty);}set{SetValue(ProgressProperty,value);}}
    }

    internal sealed class RowSwipeCue : StackPanel
    {
        private readonly SwipeGlyph transfer,archive=new ArchiveBox();
        private readonly TextBlock label;
        private readonly string destination;
        internal SwipeGlyph Glyph {get;private set;}

        internal RowSwipeCue(TransferGlyph transfer,TextBlock label)
        {
            this.transfer=transfer;this.label=label;destination=label.Text;
            Orientation=Orientation.Horizontal;HorizontalAlignment=HorizontalAlignment.Center;
            VerticalAlignment=VerticalAlignment.Center;RenderTransformOrigin=new Point(.5,.5);
            RenderTransform=new ScaleTransform();
            Children.Add(transfer);Children.Add(archive);Children.Add(label);
            SetDirection(true);
        }
        internal void SetDirection(bool right)
        {
            var next=right ? transfer : archive;
            if(next==Glyph)return;
            Glyph=next;
            transfer.Visibility=right ? Visibility.Visible : Visibility.Collapsed;
            archive.Visibility=right ? Visibility.Collapsed : Visibility.Visible;
            label.Text=right ? destination : "归档";
        }
    }

    internal sealed class TransferGlyph : SwipeGlyph
    {
        private static readonly Geometry Spark=Geometry.Parse("M0,-5 Q.8,-.8 5,0 Q.8,.8 0,5 Q-.8,.8 -5,0 Q-.8,-.8 0,-5 Z");
        private static readonly Geometry Fold=Geometry.Parse("M0,0 L5,5 H0 Z");
        private readonly bool journal;
        private readonly Brush cover,paper;
        private readonly Pen ink;

        internal TransferGlyph(bool journal,Brush cover,Brush paper,Brush stroke)
        {
            this.journal=journal;this.cover=cover;this.paper=paper;
            ink=new Pen(stroke,1.25){LineJoin=PenLineJoin.Round,StartLineCap=PenLineCap.Round,EndLineCap=PenLineCap.Round};
            Width=30;Height=27;IsHitTestVisible=false;
        }
        protected override void OnRender(DrawingContext dc)
        {
            double t=Progress;
            if (journal)
            {
                dc.DrawRoundedRectangle(cover,ink,new Rect(9,4,15,20),2,2);
                dc.DrawLine(ink,new Point(12,5),new Point(12,23));
                dc.PushTransform(new RotateTransform(-12*(1-t),14,15));
                var slip=new Rect(2+t*10,9-t*2,11,12);
                dc.DrawRoundedRectangle(paper,ink,slip,1,1);
                dc.DrawLine(ink,new Point(slip.X+2,slip.Y+4),new Point(slip.X+8,slip.Y+4));
                dc.DrawLine(ink,new Point(slip.X+2,slip.Y+7),new Point(slip.X+6,slip.Y+7));
                dc.Pop();return;
            }
            dc.PushTransform(new RotateTransform(-9*t,12,18));
            dc.DrawRoundedRectangle(paper,ink,new Rect(5,9,14,15),1.5,1.5);
            dc.PushTransform(new TranslateTransform(14,9));
            dc.PushTransform(new ScaleTransform(.35+.65*t,.35+.65*t,5,0));
            dc.DrawGeometry(cover,ink,Fold);dc.Pop();dc.Pop();
            dc.DrawLine(ink,new Point(8,18),new Point(14,18));
            dc.DrawLine(ink,new Point(8,21),new Point(12,21));dc.Pop();
            dc.PushTransform(new TranslateTransform(17+5*t,11-5*t));
            dc.PushTransform(new ScaleTransform(.25+.75*t,.25+.75*t));
            dc.DrawGeometry(paper,ink,Spark);dc.Pop();dc.Pop();
            if(t>.7) dc.DrawEllipse(ink.Brush,null,new Point(27,11),3*(t-.7),3*(t-.7));
        }
    }
}
