using HandyControl.Controls;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Media;

namespace HandyControlExtention
{
    public class InputPoptip
    {
        private static Dictionary<DependencyObject, bool> IsInited = new Dictionary<DependencyObject, bool>();
        private static Dictionary<DependencyObject, System.Threading.Timer> RecoveryOpen = new Dictionary<DependencyObject, System.Threading.Timer>();

        public static bool GetAvailableSetButton(DependencyObject obj)
        {
            return (bool)obj.GetValue(AvailableSetButtonProperty);
        }

        public static void SetAvailableSetButton(DependencyObject obj, bool value)
        {
            obj.SetValue(AvailableSetButtonProperty, value);
        }

        public static readonly DependencyProperty AvailableSetButtonProperty =
            DependencyProperty.RegisterAttached("AvailableSetButton", typeof(bool), typeof(InputPoptip), new PropertyMetadata(true));



        public static bool GetIsEnable(DependencyObject obj)
        {
            return (bool)obj.GetValue(IsEnableProperty);
        }

        public static void SetIsEnable(DependencyObject obj, bool value)
        {
            obj.SetValue(IsEnableProperty, value);
        }

        public static readonly DependencyProperty IsEnableProperty =
            DependencyProperty.RegisterAttached("IsEnable", typeof(bool), typeof(InputPoptip), new PropertyMetadata(false, VerifyChanged));

        private static void VerifyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (DesignerProperties.GetIsInDesignMode(d))
                return;

            if (d is not NumericUpDown && d is not System.Windows.Controls.TextBox)
                return;

            if (IsInited.ContainsKey(d))
                return;

            IsInited.Add(d, true);

            Control _control = d as Control;

            if (!Application.Current.MainWindow.IsLoaded)
            {
                RoutedEventHandler handler = null;
                Action<object, RoutedEventArgs> action = new Action<object, RoutedEventArgs>((o, arg) =>
                {
                    Application.Current.MainWindow.Loaded -= handler;
                    Init(_control);
                });
                handler = new RoutedEventHandler(action);
                Application.Current.MainWindow.Loaded += handler;
            }
            else
            {
                Init(_control);
            }
        }

        private static void Init(Control inputControl)
        {
            Poptip poptip = new Poptip()
            {
                IsOpen = false,
                HitMode = HandyControl.Data.Enum.HitMode.None,
                Background = System.Windows.Media.Brushes.Transparent,
                PlacementType = HandyControl.Data.PlacementType.TopLeft,
                Margin = new Thickness(0),
                Padding = new Thickness(0),
                BorderThickness = new Thickness(0),
                IsHitTestVisible = true//允许点击
            };


            #region poptip
            Border border1 = new Border()
            {
                Margin = new Thickness(0),
                Padding = new Thickness(4),
                Background = new SolidColorBrush(Colors.Gray) { Opacity = 0.9 },
                BorderBrush = Brushes.Gray,
                Style = (Style)Application.Current.Resources["BorderRegion"]
            };


            StackPanel stackPanel1 = new StackPanel();
            StackPanel stackPanel2 = new StackPanel() { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 2, 0, 0) };
            StackPanel stackPanel3 = new StackPanel() { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 2, 0, 0) };
            DockPanel dockPanel4 = new DockPanel() { Margin = new Thickness(0, 5, 0, 1) };

            Action EnterClick;

            if (inputControl is NumericUpDown)
            {
                TextBlock text21 = new TextBlock() { Text = "最大值: ", Foreground = new SolidColorBrush(Color.FromArgb(0xFF, 0xE2, 0xE2, 0xE2)) };
                TextBlock text22 = new TextBlock() { Foreground = new SolidColorBrush(Color.FromArgb(0xFF, 0xE2, 0xE2, 0xE2)) };
                text22.SetBinding(TextBlock.TextProperty, new Binding("Maximum") { Source = inputControl });
                stackPanel2.Children.Add(text21);
                stackPanel2.Children.Add(text22);

                TextBlock text31 = new TextBlock() { Text = "最小值: ", Foreground = new SolidColorBrush(Color.FromArgb(0xFF, 0xE2, 0xE2, 0xE2)) };
                TextBlock text32 = new TextBlock() { Foreground = new SolidColorBrush(Color.FromArgb(0xFF, 0xE2, 0xE2, 0xE2)) };
                text32.SetBinding(TextBlock.TextProperty, new Binding("Minimum") { Source = inputControl });
                stackPanel3.Children.Add(text31);
                stackPanel3.Children.Add(text32);

                EnterClick = () => inputControl.Focus();
            }
            else
            {
                TextBlock text21 = new TextBlock() { Text = "点击确认", Foreground = new SolidColorBrush(Color.FromArgb(0xFF, 0xE2, 0xE2, 0xE2)) };
                stackPanel2.Children.Add(text21);

                EnterClick = () =>
                {
                    var parent = inputControl.Parent as FrameworkElement;
                    if (parent != null)
                    {
                        if (parent.Focusable)
                        {
                            parent.Focus();
                        }
                        else
                        {
                            parent.Focusable = true;
                            parent.FocusVisualStyle = null;
                            parent.Focus();
                        }
                    }
                };
            }

            //点击poptip按钮会直接触发LostFocus，已经起到了Enter效果
            Button button41 = new Button()
            {
                Background = Brushes.Transparent,
                BorderBrush = Brushes.LightCyan,
                Foreground = Brushes.White,
                BorderThickness = new Thickness(1),
                Padding = new Thickness(5, 2, 5, 2),
                HorizontalAlignment = HorizontalAlignment.Stretch,
                Height = double.NaN,
                Content = "确认(Enter)"
            };
            BindingOperations.SetBinding(button41, Button.FontSizeProperty, new Binding(Control.FontSizeProperty.Name) { Source = inputControl });
            button41.AddHandler(Button.MouseDownEvent, new System.Windows.Input.MouseButtonEventHandler((o, e) => EnterClick()), true);

            //点击poptip按钮会直接触发LostFocus，所以起不到取消的效果
            //Button button42 = new Button()
            //{
            //    Background = Brushes.Transparent,
            //    BorderBrush = Brushes.LightCyan,
            //    Foreground = Brushes.White,
            //    BorderThickness = new Thickness(1),
            //    Margin = new Thickness(5, 0, 0, 0),
            //    Padding = new Thickness(5, 0, 5, 0),
            //    Height = 20, Width = 75,
            //    Content = "取消(Esc)"
            //};
            //button42.AddHandler(Button.MouseDownEvent, new MouseButtonEventHandler((o, e) => { EscClick(); }), true);

            dockPanel4.Children.Add(button41);
            //dockPanel4.Children.Add(button42);

            stackPanel1.Children.Add(stackPanel2);
            if (inputControl is NumericUpDown)
            {
                stackPanel1.Children.Add(stackPanel3);
            }
            if (GetAvailableSetButton(inputControl))
            {
                stackPanel1.Children.Add(dockPanel4);
            }
            border1.Child = stackPanel1;
            poptip.Content = border1;

            inputControl.GotFocus += (o, e) =>
            {
                if (e.OriginalSource is System.Windows.Controls.TextBox)
                {
                    if (Poptip.GetInstance(e.OriginalSource as System.Windows.Controls.TextBox) is null)
                    {
                        Poptip.SetInstance(e.OriginalSource as System.Windows.Controls.TextBox, poptip);
                    }
                    poptip.IsOpen = true;
                }
            };

            inputControl.LostFocus += (o, e) =>
            {
                if (e.OriginalSource is System.Windows.Controls.TextBox)
                {
                    poptip.IsOpen = false;
                }
            };

            inputControl.AddHandler(UIElement.PreviewKeyDownEvent, new KeyEventHandler((o, e) =>
            {
                if (e.OriginalSource is System.Windows.Controls.TextBox)
                {
                    if (e.Key == Key.Enter)
                    {
                        button41.Focus();
                    }
                }
            }), true);

            RecoveryOpen.Add(inputControl, new System.Threading.Timer((o) =>
            {
                inputControl.Dispatcher.Invoke(new Action(() =>
                {
                    poptip.IsOpen = true;
                }));
            }));

            var p = inputControl.Parent as FrameworkElement;
            while (p != null)
            {
                if (p.GetType().IsSubclassOf(typeof(System.Windows.Window)) || p.GetType() == typeof(System.Windows.Window))
                {
                    (p as System.Windows.Window).LocationChanged += (o, e) =>
                    {
                        if (poptip.IsOpen)
                        {
                            poptip.IsOpen = false;
                            RecoveryOpen[inputControl].Change(400, -1);
                        }
                    };
                    break;
                }
                p = p.Parent as FrameworkElement;
            }

            #endregion

        }
    }
}