using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Effects;
using System.Windows.Shapes;

namespace Zhaoxi
{
    internal sealed partial class Notebook
    {
        private Note dragCandidate;
        private Point dragOrigin;
        private int dropIndex;
        private bool dragging, horizontalDrag;
        private const double RowSwipeDistance=80;
        private Border insertionLine;
        private List<Note> page;
        private TextBox editor;
        private TextBlock editingTitle;
        private static readonly FontFamily Serif=new FontFamily("Noto Serif SC, SimSun");

        private void Render()
        {
            EndEdit(true); CancelDrag();DismissArchiveUndo();
            rows.Children.Clear(); cards.Clear();
            if (paintedSheet!=sheet || archive) PageChrome();
            page=book.Notes.Where(n=>n.Done==archive && n.Idea==(archive ? archiveIdeas : ideas)).ToList();
            
            var empty=Get<TextBlock>("Empty");
            empty.Text=book.Minimal ? "暂无待办" : archive ? (archiveIdeas ? "还没有归档的灵感" : "还没有归档的事情") : (ideas ? "刚才，想到了什么？" : "今天，想先做些什么？");
            empty.Visibility=page.Count==0 ? Visibility.Visible : Visibility.Collapsed;
            if (archive) { RenderArchive(); return; }
            for (int i=0;i<page.Count;i++) AddRow(page[i],i);
        }

        private static FrameworkElement RowMarker(bool numbers,bool blank,int index)
        {
            if (blank) return new Border();
            if (numbers)
                return new TextBlock {Text=(index+1).ToString("D2"),FontSize=15,FontFamily=new FontFamily("Georgia"),
                    FontWeight=FontWeights.Normal,Foreground=Paint("#756B5D"),VerticalAlignment=VerticalAlignment.Center,HorizontalAlignment=HorizontalAlignment.Center};
            return new Path {Width=4.8,Height=4.8,Stretch=Stretch.Fill,Data=Geometry.Parse("M 0,3 C 0,1 1.4,0 3,0.3 C 5,0.1 5.6,2 5.3,3.6 C 5,5.3 3.6,5.8 2,5.2 C 0.7,5.3 0,4.3 0,3 Z"),
                Fill=Paint("#4C473C"),HorizontalAlignment=HorizontalAlignment.Center,VerticalAlignment=VerticalAlignment.Center};
        }
        private void AddRow(Note note, int index)
        {
            var card=new Border { CornerRadius=new CornerRadius(9), Background=Brushes.Transparent,
                MinHeight=34, Padding=new Thickness(3,2,2,2), Focusable=true,
                RenderTransform=new TranslateTransform(), FocusVisualStyle=null };
            card.Tag=note; AttachRowFeedback(card);
            AutomationProperties.SetName(card,note.Text);
            var layout=new Grid();
            layout.ColumnDefinitions.Add(new ColumnDefinition { Width=new GridLength(book.NoMarker ? 0 : book.Numbers ? 34 : 27) });
            layout.ColumnDefinitions.Add(new ColumnDefinition());
            layout.ColumnDefinitions.Add(new ColumnDefinition { Width=new GridLength(ideas ? 0 : 35) });
            var lead=RowMarker(book.Numbers,book.NoMarker,index);
            var title=new TextBlock {Text=note.Text,FontSize=16.5,TextWrapping=TextWrapping.Wrap,
                LineHeight=23,VerticalAlignment=VerticalAlignment.Center,Margin=new Thickness(3,0,1,0),Foreground=Paint(archive ? "#6E695D" : "#282721")};
            if (book.Minimal)
            {
                card.Focusable=false;Grid.SetColumn(title,1);
                layout.Children.Add(lead);layout.Children.Add(title);
                int period=Array.IndexOf(Periods,note.Period);
                if (period>0)
                {
                    var glyph=Icon(SkyIcons[period],16,Paint(Inks[period]));
                    Grid.SetColumn(glyph,2);layout.Children.Add(glyph);
                }
                card.Child=layout;cards[note]=card;rows.Children.Add(card);return;
            }
            var stamp=new Button {Padding=new Thickness(2), MinHeight=27, HorizontalContentAlignment=HorizontalAlignment.Center,
                VerticalAlignment=VerticalAlignment.Center,ToolTip="选择时段"};
            if (!ideas) SetStamp(note,stamp);
            stamp.Click+=(s,e)=>PeriodMenu(note,stamp);
            Grid.SetColumn(title,1); Grid.SetColumn(stamp,2);
            layout.Children.Add(lead); layout.Children.Add(title); if (!ideas) layout.Children.Add(stamp);
            layout.ClipToBounds=true;
            var destination=Label(ideas ? "手记" : "灵感",12,Paint(Palette.Deep));
            destination.Margin=new Thickness(5,0,0,0);
            var cue=new RowSwipeCue(new TransferGlyph(ideas,Paint(Palette.Line),Paint(Palette.Surface),Paint(Palette.Deep)),destination);
            var pocket=new Border {Width=0,HorizontalAlignment=HorizontalAlignment.Right,Background=Paint(Palette.Surface),
                CornerRadius=new CornerRadius(6),IsHitTestVisible=false,ClipToBounds=true,Child=cue};
            Grid.SetColumnSpan(pocket,3);Panel.SetZIndex(pocket,-1);layout.Children.Add(pocket);
            card.ToolTip=DateDetails(note);
            card.Child=layout; cards[note]=card; rows.Children.Add(card);
            Action hover=delegate {
                bool over=card.IsMouseOver || card.IsKeyboardFocusWithin && !ReferenceEquals(Keyboard.FocusedElement,card);
                if (!ideas && String.IsNullOrEmpty(note.Period)) FadeTo(stamp,over ? 1 : 0,100);
            };
            card.MouseEnter+=(s,e)=>hover(); card.MouseLeave+=(s,e)=>hover();
            card.IsKeyboardFocusWithinChanged+=(s,e)=>hover();
            card.GotKeyboardFocus+=(s,e)=>{if (e.NewFocus==card) selected=note;};
            card.MouseLeftButtonDown+=(s,e)=>
            {
                if (editing==note || e.Handled || !cards.ContainsKey(note) || cards[note]!=card) return;
                selected=note; card.Focus();
                if (e.ClickCount==2) { BeginEdit(note); e.Handled=true; return; }
                if (!archive) { dragCandidate=note; dragOrigin=e.GetPosition(rows); dropIndex=index; Mouse.Capture(card,CaptureMode.SubTree); }
                e.Handled=true;
            };
            card.PreviewMouseDown+=(s,e)=>{
                if (e.ChangedButton==MouseButton.Middle && editing!=note) { e.Handled=true; Mark(note); }
            };
            card.MouseRightButtonUp+=(s,e)=>{
                if (editing==note) return;
                selected=note; RowMenu(note,card,true); e.Handled=true;
            };
            card.KeyDown+=(s,e)=>{
                if (e.OriginalSource!=card) return;
                if (e.Key==Key.Enter) { BeginEdit(note); e.Handled=true; }
                else if (e.Key==Key.Apps || (e.Key==Key.F10 && Keyboard.Modifiers==ModifierKeys.Shift))
                { RowMenu(note,card,false); e.Handled=true; }
            };
        }
        private void AttachRowFeedback(Border row)
        {
            var wash=new SolidColorBrush(ThemeColor(Palette.Accent)) {Opacity=0};
            row.Background=wash;
            Action refresh=delegate {
                bool focused=row.IsKeyboardFocusWithin && InputManager.Current.MostRecentInputDevice is KeyboardDevice;
                double level=row.IsMouseOver ? .16 : focused ? .11 : 0;
                double from=wash.Opacity;
                wash.BeginAnimation(Brush.OpacityProperty,null);wash.Opacity=level;
                if (SystemParameters.ClientAreaAnimation && Math.Abs(from-level)>.005)
                    wash.BeginAnimation(Brush.OpacityProperty,Ease(from,level,row.IsMouseOver ? 85 : 125));
            };
            row.MouseEnter+=(s,e)=>refresh();row.MouseLeave+=(s,e)=>refresh();
            row.IsKeyboardFocusWithinChanged+=(s,e)=>refresh();
            ToolTipService.SetInitialShowDelay(row,850);
        }
        private void SetStamp(Note note, Button stamp)
        {
            int i=Math.Max(0,Array.IndexOf(Periods,note.Period));
            Brush ink=Paint(Inks[i]);
            stamp.Content=Icon(i==0 ? "period" : SkyIcons[i],i==0 ? 14 : 17,ink);
            stamp.ToolTip=i==0 ? "选择时段" : new[]{"","晨 · 早上","午 · 下午","夜 · 晚上"}[i];
            stamp.Opacity=i==0 && !stamp.IsMouseOver ? 0 : 1;
            AutomationProperties.SetName(stamp,note.Text+" · "+(i==0 ? "添加时段" : Periods[i]));
        }
        private void BeginEdit(Note note)
        {
            if (note==null || editing==note) return;
            EndEdit(true); CancelDrag(); selected=note; editing=note;
            var grid=(Grid)cards[note].Child;
            editingTitle=(TextBlock)grid.Children[1];
            editingTitle.Visibility=Visibility.Collapsed;
            editor=new TextBox {Text=note.Text,FontSize=16.5,TextWrapping=TextWrapping.Wrap,Background=Paint("#F3EEE4"),
                Foreground=Paint("#292820"),BorderThickness=new Thickness(0,0,0,1),BorderBrush=Paint("#B59473"),
                Padding=new Thickness(2,1,2,2),VerticalAlignment=VerticalAlignment.Center,CaretBrush=Paint("#946D50"),
                SelectionBrush=Paint("#D6B799"),FocusVisualStyle=null};
            AutomationProperties.SetName(editor,ideas ? "编辑灵感" : "编辑任务"); AttachTextMenu(editor);
            Grid.SetColumn(editor,1);Panel.SetZIndex(editor,2);grid.Children.Add(editor);
            WireEntryKeys(editor,e=>{
                if (e.Key==Key.Enter || e.Key==Key.Escape)
                { bool save=e.Key==Key.Enter; e.Handled=true; EndEdit(save); if (cards.ContainsKey(note)) cards[note].Focus(); else input.Focus(); }
            });
            editor.LostKeyboardFocus+=(s,e)=>{
                var current=(TextBox)s;
                Window.Dispatcher.BeginInvoke(new Action(delegate {
                    if (editor==current && !current.IsKeyboardFocusWithin && flyout==null) EndEdit(true);
                }));
            };
            editor.Focus(); editor.SelectAll();
        }
        private void EndEdit(bool commit)
        {
            if (editor==null) return;
            var field=editor; var note=editing; var title=editingTitle;
            editor=null; editing=null; editingTitle=null;
            string value=field.Text.Trim();
            if (commit && value.Length>0 && note.Text!=value)
            {
                note.Text=value; title.Text=value; Changed();
                AutomationProperties.SetName(cards[note],value);
                if (!note.Idea) SetStamp(note,(Button)((Grid)cards[note].Child).Children[2]);
            }
            ((Grid)field.Parent).Children.Remove(field);
            title.Visibility=Visibility.Visible;
            if (commit && value.Length==0) DeleteNote(note);
        }
        private void DeleteNote(Note note)
        {
            int index=book.Notes.IndexOf(note);
            if (index<0) return;
            if (editing==note) EndEdit(false);
            CancelDrag();selected=null;
            RememberUndo("撤销删除",()=>{
                book.Notes.Insert(Math.Min(index,book.Notes.Count),note);Changed();Render();
            });
            book.Notes.RemoveAt(index);Changed();Render();
        }
        private void Nudge(int by)
        {
            if (!archive && selected!=null) Reorder(selected,page.IndexOf(selected)+by);
        }
        private void Reorder(Note note,int target)
        {
            int old=page.IndexOf(note);
            if (old<0 || target<0 || target>=page.Count || old==target) return;
            page.RemoveAt(old);page.Insert(target,note);
            int at=0;
            for (int i=0;i<book.Notes.Count;i++) if (!book.Notes[i].Done && book.Notes[i].Idea==note.Idea) book.Notes[i]=page[at++];
            Changed();Render();cards[note].Focus();cards[note].BringIntoView();
        }
        private void WireMovement()
        {
            receiptTimer.Tick+=(s,e)=>DismissArchiveUndo();
            Get<ScrollViewer>("Scroll").ScrollChanged+=(s,e)=>{if(e.VerticalChange!=0)DismissArchiveUndo();};
            var bar=Get<Grid>("TitleBar");
            Desktop.Point start=new Desktop.Point(); Desktop.Rect initial=new Desktop.Rect();
            bar.MouseLeftButtonDown+=(s,e)=>
            {
                if (book.Locked) return;
                Desktop.GetCursorPos(out start); Desktop.GetWindowRect(hwnd,out initial);
                bar.CaptureMouse(); e.Handled=true;
            };
            bar.MouseMove+=(s,e)=>
            {
                if (book.Locked || !bar.IsMouseCaptured || e.LeftButton!=MouseButtonState.Pressed) return;
                Desktop.Point cursor; Desktop.GetCursorPos(out cursor);
                Desktop.Move(hwnd,initial.Left+cursor.X-start.X,initial.Top+cursor.Y-start.Y);
            };
            bar.MouseLeftButtonUp+=(s,e)=>
            {
                if (!bar.IsMouseCaptured) return;
                bar.ReleaseMouseCapture();
                Desktop.Rect r; Desktop.GetWindowRect(hwnd,out r);
                book.Positioned=true; book.X=r.Left; book.Y=r.Top; Changed(); e.Handled=true;
            };
            rows.MouseMove+=DragMove;
            rows.MouseLeftButtonUp+=(s,e)=>{
                if (dragCandidate==null) return;
                Note note=dragCandidate; int index=dropIndex; bool moved=dragging;
                if (horizontalDrag)
                {
                    double dx=e.GetPosition(rows).X-dragOrigin.X;
                    if(dx>=RowSwipeDistance) TransferNote(note);
                    else if(dx<=-RowSwipeDistance) {CancelDrag();Mark(note);}
                    else CancelDrag(true);
                    e.Handled=true;return;
                }
                double visualTop=LayoutInformation.GetLayoutSlot(cards[note]).Top+((TranslateTransform)cards[note].RenderTransform).Y;
                CancelDrag();
                if (moved)
                {
                    Reorder(note,index); rows.UpdateLayout();
                    var move=(TranslateTransform)cards[note].RenderTransform;
                    Glide(move,visualTop-LayoutInformation.GetLayoutSlot(cards[note]).Top,0);
                }
                e.Handled=true;
            };
            rows.LostMouseCapture+=(s,e)=> { if (dragCandidate!=null) CancelDrag(); };
        }
        private void DragMove(object sender,MouseEventArgs e)
        {
            if (dragCandidate==null) return;
            if (e.LeftButton!=MouseButtonState.Pressed) { CancelDrag(); return; }
            var scroll=Get<ScrollViewer>("Scroll");
            double dy=e.GetPosition(rows).Y-dragOrigin.Y;
            double dx=e.GetPosition(rows).X-dragOrigin.X;
            if (!dragging)
            {
                if (Math.Max(Math.Abs(dx),Math.Abs(dy))<6) return;
                horizontalDrag=Math.Abs(dx)>Math.Abs(dy);
            }
            if (horizontalDrag)
            {
                dragging=true;
                var content=(Grid)cards[dragCandidate].Child;
                var pocket=(Border)content.Children[content.Children.Count-1];
                double pull=Math.Abs(dx);
                double reveal=Math.Min(pull,RowSwipeDistance)+Math.Min(18,Math.Max(0,pull-RowSwipeDistance)*.22);
                double progress=Math.Min(1,pull/RowSwipeDistance);
                pocket.BeginAnimation(FrameworkElement.WidthProperty,null);
                pocket.Width=reveal;
                pocket.HorizontalAlignment=dx>0 ? HorizontalAlignment.Left : HorizontalAlignment.Right;
                pocket.Background=Paint(progress>=1 ? Palette.Line : Palette.Surface);
                var cue=(RowSwipeCue)pocket.Child;
                cue.SetDirection(dx>0);
                var glyph=cue.Glyph;
                glyph.BeginAnimation(SwipeGlyph.ProgressProperty,null);
                glyph.Progress=SystemParameters.ClientAreaAnimation ? progress : 1;
                cue.Opacity=SystemParameters.ClientAreaAnimation ? progress : 1;
                var scale=(ScaleTransform)cue.RenderTransform;
                scale.ScaleX=scale.ScaleY=SystemParameters.ClientAreaAnimation ? .8+.2*progress : 1;
                for(int i=0;i<content.Children.Count-1;i++) content.Children[i].RenderTransform=new TranslateTransform(Math.Sign(dx)*reveal,0);
                return;
            }
            double mouse=e.GetPosition(scroll).Y;
            if (mouse<16) scroll.ScrollToVerticalOffset(scroll.VerticalOffset-12);
            else if (mouse>scroll.ActualHeight-16) scroll.ScrollToVerticalOffset(scroll.VerticalOffset+12);
            var active=cards[dragCandidate];
            if (!dragging)
            {
                dragging=true; Panel.SetZIndex(active,2); 
                active.Effect=new DropShadowEffect {Color=Color.FromRgb(88,74,54),Opacity=.18,BlurRadius=9,ShadowDepth=2};
                Mouse.OverrideCursor=Cursors.SizeNS;
            }
            int old=page.IndexOf(dragCandidate);
            double height=active.ActualHeight,top=LayoutInformation.GetLayoutSlot(active).Top;
            double center=top+height/2+dy;
            dy=Math.Max(-top,Math.Min(dy,rows.ActualHeight-top-height));
            var activeMove=(TranslateTransform)active.RenderTransform;
            activeMove.BeginAnimation(TranslateTransform.YProperty,null); activeMove.Y=dy;
            int next=page.Count(n=>n!=dragCandidate && center>LayoutInformation.GetLayoutSlot(cards[n]).Top+cards[n].ActualHeight/2);
            ShowInsertionLine(old,next,height);
            if (next==dropIndex) return;
            dropIndex=next;
            for (int i=0;i<page.Count;i++) if (i!=old)
            {
                var move=(TranslateTransform)cards[page[i]].RenderTransform;
                double target=i>old && i<=next ? -height : (i<old && i>=next ? height : 0);
                Glide(move,move.Y,target);
            }
        }
        private void ShowInsertionLine(int old,int target,double height)
        {
            var overlay=Get<Canvas>("ArchiveMotion");
            if(insertionLine==null)
            {
                insertionLine=new Border{Height=2,CornerRadius=new CornerRadius(1),IsHitTestVisible=false,Background=Paint(Palette.Accent)};
                overlay.Children.Add(insertionLine);
            }
            insertionLine.Visibility=old==target ? Visibility.Collapsed : Visibility.Visible;
            var slot=LayoutInformation.GetLayoutSlot(cards[page[target]]);
            double top=target>old ? slot.Bottom-height : slot.Top;
            var point=rows.TranslatePoint(new Point(7,top),overlay);
            insertionLine.Width=Math.Max(0,rows.ActualWidth-15);Canvas.SetLeft(insertionLine,point.X);Canvas.SetTop(insertionLine,point.Y);
        }
        private void CancelDrag(bool settle=false)
        {
            if (dragCandidate==null) return;
            if(insertionLine!=null){Get<Canvas>("ArchiveMotion").Children.Remove(insertionLine);insertionLine=null;}
            var captured=cards[dragCandidate];
            if (horizontalDrag)
            {
                var content=(Grid)captured.Child;
                var pocket=(Border)content.Children[content.Children.Count-1];
                double width=pocket.Width;pocket.Width=0;
                if(settle && SystemParameters.ClientAreaAnimation && width>0)
                {
                    pocket.BeginAnimation(FrameworkElement.WidthProperty,Ease(width,0,145));
                    var glyph=((RowSwipeCue)pocket.Child).Glyph;
                    double progress=glyph.Progress;glyph.Progress=0;
                    glyph.BeginAnimation(SwipeGlyph.ProgressProperty,Ease(progress,0,145));
                    double offset=pocket.HorizontalAlignment==HorizontalAlignment.Left ? width : -width;
                    for(int i=0;i<content.Children.Count-1;i++)
                    {
                        var move=new TranslateTransform();content.Children[i].RenderTransform=move;
                        move.BeginAnimation(TranslateTransform.XProperty,Ease(offset,0,145));
                    }
                }
                else for(int i=0;i<content.Children.Count-1;i++) content.Children[i].RenderTransform=Transform.Identity;
                horizontalDrag=false;
            }
            dragCandidate=null;dragging=false;
            if (captured.IsMouseCaptured) captured.ReleaseMouseCapture();
            Mouse.OverrideCursor=null; captured.Effect=null;
            Panel.SetZIndex(captured,0);
            foreach (var card in cards.Values)
            {
                var move=(TranslateTransform)card.RenderTransform;
                move.BeginAnimation(TranslateTransform.YProperty,null);move.Y=0;
            }
        }
    }
}
