using System;
using System.Windows;
using System.Windows.Controls;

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
        private void MoveToJournal(Note note)
        {
            EndEdit(true);
            int old=book.Notes.IndexOf(note);
            if (!note.Idea || old<0) return;
            bool done=note.Done;string archived=note.Archived,period=note.Period;
            RememberUndo("撤销移入手记",()=>{
                book.Notes.Remove(note);note.Idea=true;note.Done=done;note.Archived=archived;note.Period=period;
                book.Notes.Insert(Math.Min(old,book.Notes.Count),note);Changed();Render();
            });
            book.Notes.RemoveAt(old);note.Idea=false;note.Done=false;note.Archived=null;note.Period="";
            book.Notes.Add(note);selected=null;Changed();Render();
        }
    }
}
