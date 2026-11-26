using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace Zhaoxi
{
    internal sealed partial class Notebook
    {
        private TextBox occasionNameField;
        private static void WireEntryKeys(TextBox box,Action<KeyEventArgs> onKey,Action<bool> report=null)
        {
            bool composingText=false;
            Action<bool> state=value=>{composingText=value;if(report!=null)report(value);};
            InputMethod.SetIsInputMethodEnabled(box,true);
            TextCompositionManager.AddPreviewTextInputStartHandler(box,(s,e)=>state(true));
            TextCompositionManager.AddPreviewTextInputHandler(box,(s,e)=>state(false));
            box.LostKeyboardFocus+=(s,e)=>state(false);
            box.PreviewKeyDown+=(s,e)=>{
                if(!composingText && e.Key!=Key.ImeProcessed && e.Key!=Key.DeadCharProcessed)onKey(e);
            };
        }
        private void CloseDateEditor()
        {
            var layer=Get<Grid>("FormLayer");
            if(layer.Visibility!=Visibility.Visible)return;
            layer.Visibility=Visibility.Collapsed;layer.Children.Clear();occasionNameField=null;
            Get<Grid>("PageViewport").IsEnabled=true;Get<Grid>("TitleBar").IsEnabled=true;
            if(Window.IsVisible && !archive)input.Focus();
        }
        private void ShowDateEditor(FrameworkElement form,TextBox name)
        {
            CloseFlyout();var layer=Get<Grid>("FormLayer");
            var paper=new Border{Child=form,CornerRadius=new CornerRadius(12),Padding=new Thickness(12,8,12,8),
                Margin=new Thickness(8),HorizontalAlignment=HorizontalAlignment.Center,VerticalAlignment=VerticalAlignment.Center,
                Background=Paint(Palette.Paper),BorderBrush=Paint(Palette.Line),BorderThickness=new Thickness(1)};
            layer.Children.Clear();layer.Children.Add(paper);layer.Visibility=Visibility.Visible;
            Get<Grid>("PageViewport").IsEnabled=false;Get<Grid>("TitleBar").IsEnabled=false;
            occasionNameField=name;Reveal(paper);name.Focus();Keyboard.Focus(name);name.SelectAll();
        }
    }
}
