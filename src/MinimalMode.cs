using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace Zhaoxi
{
    internal sealed partial class Notebook
    {
        private double basicHeight;
        private void WireMinimalMode()
        {
            basicHeight=Window.Height;
            var enter=Btn("EnterMinimal");
            enter.Content=Icon("minimal",16,Paint("#575346"));
            enter.Click+=(s,e)=>SetMinimal(true);
            var restore=Btn("RestoreMode");
            restore.Content=Icon("expand",13,Paint("#6C6759"));
            restore.Click+=(s,e)=>SetMinimal(false);
            rows.SizeChanged+=(s,e)=>{if (book.Minimal) FitMinimalHeight();};
            Window.SizeChanged+=(s,e)=>{if (hwnd!=IntPtr.Zero) Desktop.Round(hwnd);};
            WireResize(Get<Border>("ResizeLeft"),true);
            WireResize(Get<Border>("ResizeRight"),false);
            WireHeightResize(Get<Border>("ResizeTop"),true);
            WireHeightResize(Get<Border>("ResizeBottom"),false);
            WireCornerResize(Get<Border>("ResizeTopLeft"),true,true);
            WireCornerResize(Get<Border>("ResizeTopRight"),false,true);
            WireCornerResize(Get<Border>("ResizeBottomLeft"),true,false);
            WireCornerResize(Get<Border>("ResizeBottomRight"),false,false);
        }
        private void WireCornerResize(Border corner,bool left,bool top)
        {
            Desktop.Point start=new Desktop.Point();
            Desktop.Rect original=new Desktop.Rect();
            double initialWidth=0,initialHeight=0,scaleX=1,scaleY=1;
            corner.MouseLeftButtonDown+=(s,e)=>{
                if(book.Minimal || book.Locked || Get<Grid>("FormLayer").IsVisible || hwnd==IntPtr.Zero)return;
                CloseFlyout();EndEdit(true);CancelDrag();
                if(!Desktop.GetCursorPos(out start) || !Desktop.GetWindowRect(hwnd,out original))return;
                var source=PresentationSource.FromVisual(Window);
                if(source!=null){scaleX=source.CompositionTarget.TransformToDevice.M11;scaleY=source.CompositionTarget.TransformToDevice.M22;}
                initialWidth=Window.Width;initialHeight=Window.Height;
                corner.CaptureMouse();e.Handled=true;
            };
            corner.MouseMove+=(s,e)=>{
                if(!corner.IsMouseCaptured || e.LeftButton!=MouseButtonState.Pressed)return;
                Desktop.Point current;
                if(!Desktop.GetCursorPos(out current))return;
                var area=System.Windows.Forms.Screen.FromPoint(new System.Drawing.Point(original.Left,original.Top)).WorkingArea;
                double maxWidth=Math.Max(360,Math.Min(480,(left ? original.Right-area.Left : area.Right-original.Left)/scaleX));
                double maxHeight=Math.Max(350,Math.Min(650,(top ? original.Bottom-area.Top : area.Bottom-original.Top)/scaleY));
                Window.Width=Math.Max(360,Math.Min(maxWidth,initialWidth+(current.X-start.X)/scaleX*(left ? -1 : 1)));
                Window.Height=Math.Max(350,Math.Min(maxHeight,initialHeight+(current.Y-start.Y)/scaleY*(top ? -1 : 1)));
                Window.UpdateLayout();
                int x=left ? original.Right-(int)Math.Round(Window.Width*scaleX) : original.Left;
                int y=top ? original.Bottom-(int)Math.Round(Window.Height*scaleY) : original.Top;
                if(left || top)Desktop.Move(hwnd,x,y);
                e.Handled=true;
            };
            corner.LostMouseCapture+=(s,e)=>{
                if(Math.Abs(Window.Width-initialWidth)<.5 && Math.Abs(Window.Height-initialHeight)<.5)return;
                book.WindowWidth=(int)Math.Round(Window.Width);
                basicHeight=Window.Height;book.WindowHeight=(int)Math.Round(basicHeight);
                Desktop.Rect bounds;
                if(Desktop.GetWindowRect(hwnd,out bounds)){book.Positioned=true;book.X=bounds.Left;book.Y=bounds.Top;}
                Changed();
            };
            corner.MouseLeftButtonUp+=(s,e)=>{
                if(!corner.IsMouseCaptured)return;
                corner.ReleaseMouseCapture();e.Handled=true;
            };
        }
        private void WireHeightResize(Border edge,bool top)
        {
            Desktop.Point start=new Desktop.Point();
            Desktop.Rect original=new Desktop.Rect();
            double initialHeight=0,scale=1;
            edge.MouseLeftButtonDown+=(s,e)=>{
                if(book.Minimal || book.Locked || Get<Grid>("FormLayer").IsVisible || hwnd==IntPtr.Zero)return;
                CloseFlyout();EndEdit(true);CancelDrag();
                if(!Desktop.GetCursorPos(out start) || !Desktop.GetWindowRect(hwnd,out original))return;
                var source=PresentationSource.FromVisual(Window);
                scale=source==null ? 1 : source.CompositionTarget.TransformToDevice.M22;
                initialHeight=Window.Height;
                edge.CaptureMouse();e.Handled=true;
            };
            edge.MouseMove+=(s,e)=>{
                if(!edge.IsMouseCaptured || e.LeftButton!=MouseButtonState.Pressed)return;
                Desktop.Point current;
                if(!Desktop.GetCursorPos(out current))return;
                var area=System.Windows.Forms.Screen.FromPoint(new System.Drawing.Point(original.Left,original.Top)).WorkingArea;
                double available=top ? (original.Bottom-area.Top)/scale : (area.Bottom-original.Top)/scale;
                double max=Math.Max(350,Math.Min(650,available));
                double delta=(current.Y-start.Y)/scale*(top ? -1 : 1);
                Window.Height=Math.Max(350,Math.Min(max,initialHeight+delta));
                Window.UpdateLayout();
                if(top)Desktop.Move(hwnd,original.Left,original.Bottom-(int)Math.Round(Window.Height*scale));
                e.Handled=true;
            };
            edge.LostMouseCapture+=(s,e)=>{
                if(Math.Abs(Window.Height-initialHeight)<.5)return;
                basicHeight=Window.Height;book.WindowHeight=(int)Math.Round(basicHeight);
                Desktop.Rect bounds;
                if(Desktop.GetWindowRect(hwnd,out bounds)){book.Positioned=true;book.X=bounds.Left;book.Y=bounds.Top;}
                Changed();
            };
            edge.MouseLeftButtonUp+=(s,e)=>{
                if(!edge.IsMouseCaptured)return;
                edge.ReleaseMouseCapture();e.Handled=true;
            };
        }
        private void WireResize(Border edge,bool left)
        {
            Desktop.Point start=new Desktop.Point();
            Desktop.Rect original=new Desktop.Rect();
            double initialWidth=0,scale=1;
            edge.MouseLeftButtonDown+=(s,e)=>{
                if(book.Locked || Get<Grid>("FormLayer").IsVisible || hwnd==IntPtr.Zero)return;
                CloseFlyout();EndEdit(true);CancelDrag();
                if(!Desktop.GetCursorPos(out start) || !Desktop.GetWindowRect(hwnd,out original))return;
                var source=PresentationSource.FromVisual(Window);
                scale=source==null ? 1 : source.CompositionTarget.TransformToDevice.M11;
                initialWidth=Window.Width;
                edge.CaptureMouse();e.Handled=true;
            };
            edge.MouseMove+=(s,e)=>{
                if(!edge.IsMouseCaptured || e.LeftButton!=MouseButtonState.Pressed)return;
                Desktop.Point current;
                if(!Desktop.GetCursorPos(out current))return;
                var area=System.Windows.Forms.Screen.FromPoint(new System.Drawing.Point(original.Left,original.Top)).WorkingArea;
                double available=left ? (original.Right-area.Left)/scale : (area.Right-original.Left)/scale;
                double max=Math.Max(360,Math.Min(480,available));
                double delta=(current.X-start.X)/scale*(left ? -1 : 1);
                Window.Width=Math.Max(360,Math.Min(max,initialWidth+delta));
                Window.UpdateLayout();
                if(left)Desktop.Move(hwnd,original.Right-(int)Math.Round(Window.Width*scale),original.Top);
                e.Handled=true;
            };
            edge.MouseLeftButtonUp+=(s,e)=>{
                if(!edge.IsMouseCaptured)return;
                edge.ReleaseMouseCapture();
                book.WindowWidth=(int)Math.Round(Window.Width);
                Desktop.Rect bounds;
                if(Desktop.GetWindowRect(hwnd,out bounds)){book.Positioned=true;book.X=bounds.Left;book.Y=bounds.Top;}
                Changed();e.Handled=true;
            };
            edge.LostMouseCapture+=(s,e)=>{
                if(Math.Abs(Window.Width-initialWidth)>.5){book.WindowWidth=(int)Math.Round(Window.Width);Changed();}
            };
        }
        private void SetMinimal(bool value)
        {
            if (value==book.Minimal) return;
            CloseDateEditor();CloseFlyout();EndEdit(true);CancelDrag();FinishPageSwipe(false);
            if (value && sheet!=Sheet.Today) Navigate(Sheet.Today);
            if (value) ResetSlide();
            book.Minimal=value;selected=null;paintedSheet=null;Render();Changed();
            Window.UpdateLayout();
            if (value) {FitMinimalHeight();Btn("RestoreMode").Focus();}
            else {Window.Height=basicHeight;input.Focus();}
        }
        private void FitMinimalHeight()
        {
            double content=rows.Children.Count==0 ? 32 : rows.DesiredSize.Height;
            double h=34+Math.Min(240,Math.Ceiling(content));
            if (Math.Abs(Window.Height-h)>.8) Window.Height=h;
        }
        private void ApplyModeLayout()
        {
            bool mini=book.Minimal;
            UpdateResizeHandles();
            Get<StackPanel>("Brand").Visibility=Get<StackPanel>("Tools").Visibility=mini ? Visibility.Collapsed : Visibility.Visible;
            Btn("RestoreMode").Visibility=mini ? Visibility.Visible : Visibility.Collapsed;
            var root=(Grid)Get<Grid>("TitleBar").Parent;
            root.RowDefinitions[0].Height=new GridLength(mini ? 26 : 36);
            var pageLayout=Get<Grid>("PageContent");
            pageLayout.RowDefinitions[0].Height=new GridLength(mini ? 0 : archive ? 120 : 88);
            pageLayout.RowDefinitions[2].Height=new GridLength(mini ? 0 : 54);
            if (!mini) return;
            Get<Grid>("TodayHeader").Visibility=Visibility.Collapsed;
            Get<Border>("Composer").Visibility=Visibility.Collapsed;
            Get<Grid>("Body").Margin=new Thickness(12,0,10,6);
            FitMinimalHeight();
        }
        private void UpdateResizeHandles()
        {
            bool widthEnabled=!book.Locked;
            bool heightEnabled=widthEnabled && !book.Minimal;
            Get<Border>("ResizeLeft").IsHitTestVisible=Get<Border>("ResizeRight").IsHitTestVisible=widthEnabled;
            Get<Border>("ResizeTop").IsHitTestVisible=Get<Border>("ResizeBottom").IsHitTestVisible=heightEnabled;
            Get<Border>("ResizeTopLeft").IsHitTestVisible=Get<Border>("ResizeTopRight").IsHitTestVisible=
                Get<Border>("ResizeBottomLeft").IsHitTestVisible=Get<Border>("ResizeBottomRight").IsHitTestVisible=heightEnabled;
        }
        private void TransferNote(Note note)
        {
            EndEdit(true);
            int old=book.Notes.IndexOf(note);
            if (old<0) return;
            bool wasIdea=note.Idea,done=note.Done;string archived=note.Archived;
            Sheet target=wasIdea ? Sheet.Today : Sheet.Ideas;
            RememberUndo(wasIdea ? "撤销移入手记" : "撤销移入灵感",()=>{
                book.Notes.Remove(note);note.Idea=wasIdea;note.Done=done;note.Archived=archived;
                book.Notes.Insert(Math.Min(old,book.Notes.Count),note);Changed();Render();
            });
            book.Notes.RemoveAt(old);note.Idea=!wasIdea;note.Done=false;note.Archived=null;
            book.Notes.Add(note);selected=null;Changed();
            Navigate(target);
            var row=cards[note];
            Get<ScrollViewer>("Scroll").ScrollToEnd();row.BringIntoView();row.Focus();
            if(SystemParameters.ClientAreaAnimation)
            {
                var wash=(SolidColorBrush)row.Background;
                wash.BeginAnimation(Brush.OpacityProperty,Ease(.32,(double)wash.GetAnimationBaseValue(Brush.OpacityProperty),680));
            }
        }
    }
}
