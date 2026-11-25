using System;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;

namespace Zhaoxi
{
    internal sealed partial class Notebook
    {
        private const double DigitWidth=23,DigitHeight=34;

        private static FrameworkElement FlipCounter(int days,string previous)
        {
            string digits=Math.Abs(days).ToString("D2");
            var stack=new StackPanel {VerticalAlignment=VerticalAlignment.Center,HorizontalAlignment=HorizontalAlignment.Right,
                Margin=new Thickness(4,0,2,0)};
            AutomationProperties.SetName(stack,DaysLeft(days));
            var strip=new StackPanel {Orientation=Orientation.Horizontal};
            for (int i=0;i<digits.Length;i++)
            {
                int j=previous==null ? -1 : previous.Length-digits.Length+i;
                char old=j<0 ? digits[i] : previous[j];
                strip.Children.Add(FlipDigit(digits[i],old));
            }
            stack.Children.Add(new Viewbox {Child=strip,MaxWidth=85,Height=DigitHeight,
                Stretch=Stretch.Uniform,StretchDirection=StretchDirection.DownOnly});
            var unit=Label(days==0 ? "今天" : days>0 ? "天后" : "天前",10.5,Paint("#635E50"));
            unit.HorizontalAlignment=HorizontalAlignment.Center;unit.Margin=new Thickness(0,2,0,0);
            stack.Children.Add(unit);return stack;
        }
        private static Grid FlipDigit(char value,char previous)
        {
            var tile=new Grid {Width=DigitWidth,Height=DigitHeight,Margin=new Thickness(1,0,1,0)};
            tile.RowDefinitions.Add(new RowDefinition());tile.RowDefinitions.Add(new RowDefinition());
            tile.Children.Add(DigitHalf(value,true));
            var lower=DigitHalf(value,false);Grid.SetRow(lower,1);
            if (value!=previous && SystemParameters.ClientAreaAnimation)
            {
                var oldLower=DigitHalf(previous,false);Grid.SetRow(oldLower,1);tile.Children.Add(oldLower);
                var upper=DigitHalf(previous,true);
                var fold=new ScaleTransform(1,0);upper.RenderTransformOrigin=new Point(.5,1);upper.RenderTransform=fold;
                tile.Children.Add(upper);fold.BeginAnimation(ScaleTransform.ScaleYProperty,Ease(1,0,90));
                var unfold=new ScaleTransform();lower.RenderTransformOrigin=new Point(.5,0);lower.RenderTransform=unfold;
                var open=new DoubleAnimationUsingKeyFrames {FillBehavior=FillBehavior.Stop};
                open.KeyFrames.Add(new DiscreteDoubleKeyFrame(0,TimeSpan.Zero));
                open.KeyFrames.Add(new DiscreteDoubleKeyFrame(0,TimeSpan.FromMilliseconds(85)));
                open.KeyFrames.Add(new EasingDoubleKeyFrame(1,TimeSpan.FromMilliseconds(210),
                    new CubicEase {EasingMode=EasingMode.EaseOut}));
                unfold.BeginAnimation(ScaleTransform.ScaleYProperty,open);
            }
            tile.Children.Add(lower);
            var seam=new Border {Height=.75,Background=Paint("#292F29"),IsHitTestVisible=false,
                VerticalAlignment=VerticalAlignment.Center};
            Grid.SetRowSpan(seam,2);tile.Children.Add(seam);
            return tile;
        }
        private static Border DigitHalf(char digit,bool top)
        {
            var canvas=new Canvas {Width=DigitWidth,Height=DigitHeight/2,ClipToBounds=true};
            var glyph=new TextBlock {Text=digit.ToString(),FontFamily=new FontFamily("Segoe UI"),FontSize=24,
                FontWeight=FontWeights.SemiBold,Foreground=Paint("#FFFCF1"),HorizontalAlignment=HorizontalAlignment.Center,
                VerticalAlignment=VerticalAlignment.Center};
            var full=new Grid {Width=DigitWidth,Height=DigitHeight};full.Children.Add(glyph);
            Canvas.SetTop(full,top ? 0 : -DigitHeight/2);canvas.Children.Add(full);
            return new Border {CornerRadius=top ? new CornerRadius(3,3,0,0) : new CornerRadius(0,0,3,3),
                Background=Paint(top ? "#52594E" : "#41483F"),Child=canvas};
        }
    }
}
