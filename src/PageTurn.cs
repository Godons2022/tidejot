using System;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;

namespace Zhaoxi
{
    internal sealed partial class Notebook
    {
        private Sheet? paintedSheet;
        private readonly double[] scrollPositions=new double[3];

        private void UpdateNavigation()
        {
            var button=Btn("SwitchPage");
            bool toIdeas=sheet==Sheet.Today;
            string title=toIdeas ? "打开灵感" : "返回手记";
            button.ToolTip=archive ? title : title+(toIdeas ? "（Alt + →）" : "（Alt + ←）");
            if (AutomationProperties.GetName(button)==title) return;
            var ink=Paint("#575346");
            var canvas=new Canvas {Width=21,Height=21};
            Action<string,Brush,Brush,double> line=(geometry,stroke,fill,weight)=>
                canvas.Children.Add(new Path{Data=Geometry.Parse(geometry),Stroke=stroke,Fill=fill,
                    StrokeThickness=weight,StrokeStartLineCap=PenLineCap.Round,StrokeEndLineCap=PenLineCap.Round,
                    StrokeLineJoin=PenLineJoin.Round});
            if (toIdeas)
            {
                line("M7,14 C7,12 4.5,10.8 4.5,7.9 C4.5,1.8 14.6,1.8 14.6,7.9 C14.6,10.8 12,12 12,14 Z",ink,Paint("#F6E4BB"),1.35);
                line("M7.4,16.3 H11.8 M8.7,18.3 H10.5 M8.2,8.5 L9.5,10 L11,8.5 M9.6,10 V13.6",ink,null,1.15);
                line("M17.6,1.5 Q17.9,3.3 19.5,3.6 Q18,3.9 17.6,5.6 Q17.2,4 15.7,3.6 Q17.2,3.2 17.6,1.5 Z",null,Paint("#B6874E"),0);
            }
            else
            {
                line("M5.2,3.2 H15.4 Q16.8,3.2 16.8,4.6 V17.4 H5.4 Q3.2,17.4 3.2,15.5 V5.4 Q3.2,3.2 5.2,3.2 Z",ink,Paint("#EBE9D9"),1.4);
                line("M6.4,3.7 V15.2 M3.5,15.7 Q4.2,14.9 5.5,15 H16.3",ink,null,1);
                line("M11,3.6 H14 V9.5 L12.5,8.4 L11,9.5 Z",null,Paint("#A77D51"),0);
            }
            button.Content=canvas;
            AutomationProperties.SetName(button,title);
        }
        private BitmapSource CapturePage()
        {
            var viewport=Get<Grid>("PageViewport");
            if (!SystemParameters.ClientAreaAnimation || !viewport.IsVisible || viewport.ActualWidth<1 || viewport.ActualHeight<1) return null;
            var source=PresentationSource.FromVisual(viewport);
            if (source==null || source.CompositionTarget==null) return null;
            var scale=source.CompositionTarget.TransformToDevice;
            var frame=new RenderTargetBitmap((int)Math.Ceiling(viewport.ActualWidth*scale.M11),
                (int)Math.Ceiling(viewport.ActualHeight*scale.M22),96*scale.M11,96*scale.M22,PixelFormats.Pbgra32);
            var visual=new DrawingVisual();
            using(var ctx=visual.RenderOpen())
            {
                var area=new Rect(viewport.RenderSize);
                ctx.DrawRectangle(Paint(Palette.Paper),null,area);
                ctx.DrawRectangle(new VisualBrush(viewport){Stretch=Stretch.Fill},null,area);
            }
            frame.Render(visual);frame.Freeze();return frame;
        }
        private TranslateTransform PageOffset {get{return (TranslateTransform)Get<Grid>("PageContent").RenderTransform;}}
        private Image SlideImage {get{return Get<Image>("PreviousPage");}}
        private TranslateTransform ImageOffset {get{return (TranslateTransform)SlideImage.RenderTransform;}}
        private int slideVersion;
        private Sheet? settlingNeighbor;
        private void ResetSlide()
        {
            slideVersion++;settlingNeighbor=null;
            PageOffset.BeginAnimation(TranslateTransform.XProperty,null);PageOffset.X=0;
            ImageOffset.BeginAnimation(TranslateTransform.XProperty,null);ImageOffset.X=0;
            SlideImage.Source=null;SlideImage.Visibility=Visibility.Collapsed;
        }
        private void SlideIn(BitmapSource frame,Sheet origin,double carried)
        {
            if(frame==null) return;
            int direction=Math.Sign((int)sheet-(int)origin);
            double width=Get<Grid>("PageViewport").ActualWidth;
            SlideImage.Source=frame;SlideImage.Visibility=Visibility.Visible;
            AnimatePair(direction*width+carried,0,carried,-direction*width,origin);
        }
        private void AnimatePair(double liveFrom,double liveTo,double imageFrom,double imageTo,Sheet neighbor)
        {
            int version=++slideVersion;settlingNeighbor=neighbor;
            double fraction=Math.Abs(liveFrom-liveTo)/Math.Max(1,Get<Grid>("PageViewport").ActualWidth);
            int ms=(int)(115+145*Math.Min(1,fraction));
            var slide=Ease(liveFrom,liveTo,ms);
            slide.Completed+=(s,e)=>{if(version==slideVersion)ResetSlide();};
            PageOffset.X=liveTo;ImageOffset.X=imageTo;
            PageOffset.BeginAnimation(TranslateTransform.XProperty,slide);
            ImageOffset.BeginAnimation(TranslateTransform.XProperty,Ease(imageFrom,imageTo,ms));
        }
    }
}
