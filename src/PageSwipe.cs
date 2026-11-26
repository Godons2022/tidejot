using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Diagnostics;

namespace Zhaoxi
{
    internal sealed partial class Notebook
    {
        private Point? pageSwipeStart;
        private bool trackingPageSwipe;
        private Sheet? previewTarget;
        private BitmapSource dragFrame;
        private readonly Stopwatch swipeClock=new Stopwatch();
        private double sampleX,velocity;
        private long sampleTime;
        private double gripOffset;
        private double HoldSlide()
        {
            var neighbor=settlingNeighbor;
            var picture=SlideImage.Source;
            double x=PageOffset.X,other=ImageOffset.X;
            ResetSlide();
            if(!neighbor.HasValue || Math.Abs((int)neighbor.Value-(int)sheet)!=1 || picture==null || Math.Abs(x)<1)
                return 0;
            dragFrame=CapturePage();previewTarget=neighbor;
            SlideImage.Source=picture;SlideImage.Visibility=Visibility.Visible;
            PageOffset.X=x;ImageOffset.X=other;
            return x;
        }

        private bool IsPageBlank(DependencyObject hit,Grid viewport)
        {
            for (var current=hit;current!=null && current!=viewport;)
            {
                var element=current as FrameworkElement;
                if (current is ButtonBase || current is TextBoxBase || current is ScrollBar ||
                    current is Thumb || current==Get<Border>("Composer") || (element!=null && element.Tag is Note))
                    return false;
                if (!(current is Visual)) return false;
                current=VisualTreeHelper.GetParent(current);
            }
            return true;
        }
        private void WirePageSwipe()
        {
            var view=Get<Grid>("PageViewport");
            view.PreviewMouseLeftButtonDown+=(s,e)=>{
                if (book.Minimal || composing || Mouse.Captured!=null || !IsPageBlank(Mouse.DirectlyOver as DependencyObject,view)) return;
                if (!view.CaptureMouse()) return;
                gripOffset=HoldSlide();pageSwipeStart=e.GetPosition(view);trackingPageSwipe=gripOffset!=0;
                swipeClock.Restart();velocity=0;sampleX=gripOffset;sampleTime=0;e.Handled=true;
            };
            view.PreviewMouseMove+=(s,e)=>{
                if (!pageSwipeStart.HasValue) return;
                if (e.LeftButton!=MouseButtonState.Pressed) { FinishPageSwipe(true);return; }
                Vector delta=e.GetPosition(view)-pageSwipeStart.Value;
                delta.X+=gripOffset;
                double distance=Math.Abs(delta.X);
                if (!trackingPageSwipe)
                {
                    if (Math.Max(Math.Abs(delta.X),Math.Abs(delta.Y))<8) return;
                    if (distance<Math.Abs(delta.Y)*1.35 || AdjacentPage(-Math.Sign(delta.X))==sheet) { FinishPageSwipe(true);return; }
                    trackingPageSwipe=true;
                }
                if (SystemParameters.ClientAreaAnimation)
                {
                    var target=AdjacentPage(-Math.Sign(delta.X));
                    if (target!=sheet)
                    {
                        if (target!=previewTarget) PrepareNeighbor(target);
                        double dx=Math.Sign(delta.X)*Math.Min(view.ActualWidth,distance);
                        PageOffset.X=dx;ImageOffset.X=dx-Math.Sign(delta.X)*view.ActualWidth;
                    }
                    else {PageOffset.X=0;SlideImage.Visibility=Visibility.Collapsed;previewTarget=null;}
                }
                long now=swipeClock.ElapsedMilliseconds;
                if (now>sampleTime && Math.Abs(delta.X-sampleX)>.2)
                {
                    double speed=(delta.X-sampleX)/(now-sampleTime);
                    velocity=now-sampleTime>100 ? speed : .35*velocity+.65*speed;
                    sampleTime=now;sampleX=delta.X;
                }
                e.Handled=true;
            };
            view.PreviewMouseLeftButtonUp+=(s,e)=>{
                if (!pageSwipeStart.HasValue) return;
                Vector delta=e.GetPosition(view)-pageSwipeStart.Value;
                bool justHeld=gripOffset!=0 && Math.Abs(delta.X)<5;
                delta.X+=gripOffset;
                double distance=Math.Abs(delta.X);
                var target=AdjacentPage(-Math.Sign(delta.X));
                bool flick=distance>=24 && swipeClock.ElapsedMilliseconds-sampleTime<95 && Math.Sign(delta.X)*velocity>.52;
                if (!justHeld && trackingPageSwipe && target!=sheet && (distance>=view.ActualWidth*.21 || flick) && distance>Math.Abs(delta.Y)*1.35)
                    Navigate(target);
                else FinishPageSwipe(true);
                e.Handled=true;
            };
            view.LostMouseCapture+=(s,e)=>{if (e.OriginalSource==view) FinishPageSwipe(true);};
            Window.Deactivated+=(s,e)=>FinishPageSwipe(true);
        }
        // Paint the neighbor once per direction. Mouse moves only translate the two pages.
        private void PrepareNeighbor(Sheet target)
        {
            ResetSlide();
            var origin=sheet;var selection=selected;bool wasArchiveIdeas=archiveIdeas;
            double scroll=Get<ScrollViewer>("Scroll").VerticalOffset;
            int caret=input.SelectionStart,length=input.SelectionLength;
            if(dragFrame==null)dragFrame=CapturePage();
            BitmapSource neighbor;
            try
            {
                if(target==Sheet.Archive)archiveIdeas=false;
                ShowPage(target,EntryOffset(target));Window.UpdateLayout();
                neighbor=CapturePage();
            }
            finally
            {
                archiveIdeas=wasArchiveIdeas;selected=selection;
                ShowPage(origin,scroll);Window.UpdateLayout();
                input.Select(caret,length);
            }
            previewTarget=target;SlideImage.Source=neighbor;
            SlideImage.Visibility=neighbor==null ? Visibility.Collapsed : Visibility.Visible;
        }
        private void FinishPageSwipe(bool settle)
        {
            if (!pageSwipeStart.HasValue) return;
            pageSwipeStart=null;trackingPageSwipe=false;
            var view=Get<Grid>("PageViewport");
            if (view.IsMouseCaptured) view.ReleaseMouseCapture();
            double from=PageOffset.X;
            if(settle && previewTarget.HasValue && SlideImage.Source!=null && Math.Abs(from)>.1)
                AnimatePair(from,0,ImageOffset.X,ImageOffset.X-from,previewTarget.Value);
            else ResetSlide();
            previewTarget=null;dragFrame=null;swipeClock.Stop();
        }
    }
}
