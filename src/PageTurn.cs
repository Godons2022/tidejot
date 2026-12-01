using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;

namespace Zhaoxi
{
    internal sealed partial class Notebook
    {
        private Sheet? paintedSheet;
        private readonly double[] scrollPositions=new double[3];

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
