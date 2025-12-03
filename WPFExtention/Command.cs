using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;

namespace WPFExtention
{
    public class Command : DependencyObject
    {
        private static Dictionary<string, string> DefaultParams = new Dictionary<string, string>
        {
            {nameof(TextBox),nameof(TextBox.TextProperty)},
            {nameof(ComboBox),nameof(ComboBox.SelectedItemProperty)},
            {nameof(ToggleButton),nameof(ToggleButton.IsCheckedProperty)},
            {"NumericUpDown","ValueProperty"},
        };

        static Command()
        {
            AddCommandTrigger = _AddCommandTrigger;
        }

        private static Dictionary<DependencyObject, bool> IsInited = new Dictionary<DependencyObject, bool>();

        public static DependencyProperty GetParam(DependencyObject obj)
        {
            return (DependencyProperty)obj.GetValue(ParamProperty);
        }

        public static void SetParam(DependencyObject obj, DependencyProperty value)
        {
            obj.SetValue(ParamProperty, value);
        }

        public static readonly DependencyProperty ParamProperty =
            DependencyProperty.RegisterAttached("Param", typeof(DependencyProperty), typeof(Command), new PropertyMetadata(null));



        public static ICommand GetBind(DependencyObject obj)
        {
            return (ICommand)obj.GetValue(BindProperty);
        }

        public static void SetBind(DependencyObject obj, ICommand value)
        {
            obj.SetValue(BindProperty, value);
        }

        public static readonly DependencyProperty BindProperty =
            DependencyProperty.RegisterAttached("Bind", typeof(ICommand), typeof(Command), new PropertyMetadata(null, BindChanged));




        public static Action<DependencyObject, Action<DependencyObject>> AddCommandTrigger;

        private static void BindChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (DesignerProperties.GetIsInDesignMode(d))
                return;

            if (e.NewValue is null)
                return;

            if (IsInited.ContainsKey(d))
                return;

            IsInited.Add(d, true);

            if (!Application.Current.MainWindow.IsLoaded)
            {
                RoutedEventHandler handler = null;
                Action<object, RoutedEventArgs> action = new Action<object, RoutedEventArgs>((o, arg) =>
                {
                    Application.Current.MainWindow.Loaded -= handler;
                    InitCommand(d);
                });
                handler = new RoutedEventHandler(action);
                Application.Current.MainWindow.Loaded += handler;
            }
            else
            {
                InitCommand(d);
            }
        }

        private static void InitCommand(DependencyObject d)
        {
            //当参数为空，添加默认参数
            if (GetParam(d) == null)
            {
                Type type = d.GetType();
                string typeName = type.Name;
                string baseTypeName = type.BaseType.Name;
                string paramName = null;
                if (DefaultParams.ContainsKey(typeName))
                {
                    paramName = DefaultParams[typeName];
                }
                else if (DefaultParams.ContainsKey(baseTypeName))
                {
                    paramName = DefaultParams[baseTypeName];
                }

                if (paramName != null)
                {
                    BindingFlags bindingFlags = BindingFlags.Public | BindingFlags.Static | BindingFlags.FlattenHierarchy;
                    FieldInfo fieldInfo = type.GetField(paramName, bindingFlags);
                    if (fieldInfo != null && fieldInfo.IsStatic && fieldInfo.FieldType == typeof(DependencyProperty))
                    {
                        SetParam(d, (DependencyProperty)fieldInfo.GetValue(d));
                    }
                }
            }

            AddCommandTrigger(d, ExecCommand);
        }

        private static void _AddCommandTrigger(DependencyObject d, Action<DependencyObject> execCommand)
        {
            if (d is TextBox || d.GetType().Name.Contains("NumericUpDown"))
            {
                Control control = d as Control;

                control.LostFocus += (o, e) =>
                {
                    if (e.OriginalSource is TextBox)
                    {
                        if (!Keyboard.IsKeyDown(Key.Escape))
                        {
                            execCommand(d);
                        }
                    }
                };

                control.AddHandler(UIElement.MouseLeftButtonUpEvent, new MouseButtonEventHandler((o, e) =>
                {
                    if (e.OriginalSource is ButtonBase)
                    {
                        execCommand(d);
                    }
                }), true);

                control.AddHandler(UIElement.PreviewKeyDownEvent, new KeyEventHandler((o, e) =>
                {
                    if (e.OriginalSource is TextBox)
                    {
                        if (e.Key == Key.Up || e.Key == Key.Down)
                        {
                            if (!(control is TextBox))
                            {
                                e.Handled = true;
                            }
                        }
                    }
                    else if (e.OriginalSource is ButtonBase)
                    {
                        e.Handled = true;
                    }
                }), true);

                control.AddHandler(UIElement.KeyUpEvent, new KeyEventHandler((o, e) =>
                {
                    if (e.Key == Key.Enter)
                    {
                        if (control is TextBox)
                        {
                            var parent = control.Parent as FrameworkElement;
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
                        }
                        else
                        {
                            control.Focus();
                        }
                    }
                }), true);
            }
            else if (d is ComboBox)
            {
                ComboBox comboBox = d as ComboBox;
                comboBox.DropDownClosed += (o, e) => { execCommand(d); };
            }
            else if (d is ToggleButton)
            {
                ToggleButton toggleButton = d as ToggleButton;
                toggleButton.AddHandler(UIElement.MouseLeftButtonUpEvent, new MouseButtonEventHandler((o, e) =>
                {
                    execCommand(d);
                }), true);
            }

        }

        private static void ExecCommand(DependencyObject d)
        {
            var c = GetBind(d);
            if (c is null)
                return;

            var p = GetParam(d);
            if (p != null)
            {
                c.Execute(d.GetValue(p));
            }
            else
            {
                c.Execute(null);
            }
        }


    }
}
