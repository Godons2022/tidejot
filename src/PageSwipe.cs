using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;

namespace Zhaoxi
{
    internal sealed partial class Notebook
    {
        private Point? pageSwipeStart;
        private bool trackingPageSwipe;
        private const double PageSwipeDistance=64;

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
                if (book.Minimal || archive || Mouse.Captured!=null || !IsPageBlank(Mouse.DirectlyOver as DependencyObject,view)) return;
                if (!view.CaptureMouse()) return;
                pageSwipeStart=e.GetPosition(view);trackingPageSwipe=false;e.Handled=true;
            };
            view.PreviewMouseMove+=(s,e)=>{
                if (!pageSwipeStart.HasValue) return;
                if (e.LeftButton!=MouseButtonState.Pressed) { FinishPageSwipe(true);return; }
                Vector delta=e.GetPosition(view)-pageSwipeStart.Value;
                double forward=ideas ? delta.X : -delta.X;
                if (!trackingPageSwipe)
                {
                    if (Math.Max(Math.Abs(delta.X),Math.Abs(delta.Y))<8) return;
                    if (forward<Math.Abs(delta.Y)*1.35) { FinishPageSwipe(true);return; }
                    trackingPageSwipe=true;
                }
                if (SystemParameters.ClientAreaAnimation)
                {
                    var move=(TranslateTransform)Get<Grid>("PageContent").RenderTransform;
                    move.BeginAnimation(TranslateTransform.XProperty,null);
                    move.X=(ideas ? 1 : -1)*Math.Min(27,Math.Max(0,forward)*.30);
                }
                e.Handled=true;
            };
            view.PreviewMouseLeftButtonUp+=(s,e)=>{
                if (!pageSwipeStart.HasValue) return;
                Vector delta=e.GetPosition(view)-pageSwipeStart.Value;
                double forward=ideas ? delta.X : -delta.X;
                if (trackingPageSwipe && forward>=PageSwipeDistance && forward>Math.Abs(delta.Y)*1.35)
                    Navigate(ideas ? Sheet.Today : Sheet.Ideas);
                else FinishPageSwipe(true);
                e.Handled=true;
            };
            view.LostMouseCapture+=(s,e)=>{if (e.OriginalSource==view) FinishPageSwipe(true);};
            Window.Deactivated+=(s,e)=>FinishPageSwipe(true);
        }
        private void FinishPageSwipe(bool settle)
        {
            if (!pageSwipeStart.HasValue) return;
            pageSwipeStart=null;trackingPageSwipe=false;
            var view=Get<Grid>("PageViewport");
            if (view.IsMouseCaptured) view.ReleaseMouseCapture();
            var move=(TranslateTransform)Get<Grid>("PageContent").RenderTransform;
            double from=move.X;move.BeginAnimation(TranslateTransform.XProperty,null);move.X=0;
            if (settle && SystemParameters.ClientAreaAnimation && Math.Abs(from)>.2)
                move.BeginAnimation(TranslateTransform.XProperty,Ease(from,0,130));
        }
    }
}
