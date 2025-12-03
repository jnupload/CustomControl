using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Input;

namespace WPFExtention
{
    public class Refresh : DependencyObject
    {
        private static Dictionary<string, DependencyProperty> DefaultTargets = new Dictionary<string, DependencyProperty>
        {
            {typeof(TextBox).Name,TextBox.TextProperty},
            {typeof(ComboBox).Name,ComboBox.SelectedItemProperty},
            {typeof(ToggleButton).Name,ToggleButton.IsCheckedProperty},
        };
        private static Dictionary<string, string> DefaultTargets_PropertyName = new Dictionary<string, string>
        {
            {"NumericUpDown","ValueProperty"},
        };


        private static Dictionary<DependencyObject, RefreshInfo> RefreshInfos = new Dictionary<DependencyObject, RefreshInfo>();
        public static Action<DependencyObject, Action<DependencyObject>, Action<DependencyObject>> AddEvent;

        static Refresh()
        {
            AddEvent = OnAddEvent;
        }


        public static bool GetIsDelay(DependencyObject obj)
        {
            return (bool)obj.GetValue(IsDelayProperty);
        }

        public static void SetIsDelay(DependencyObject obj, bool value)
        {
            obj.SetValue(IsDelayProperty, value);
        }

        //控件目标属性的刷新延迟控制
        public static readonly DependencyProperty IsDelayProperty =
            DependencyProperty.RegisterAttached("IsDelay", typeof(bool), typeof(Refresh), new PropertyMetadata(true, null, CoerceIsDelay));

        private static object CoerceIsDelay(DependencyObject d, object baseValue)
        {
            if (!DesignerProperties.GetIsInDesignMode(d))
            {
                if (!RefreshInfos.ContainsKey(d))
                {
                    RefreshInfos.Add(d, new RefreshInfo());
                    InitBindInfo(d);
                }
            }

            return baseValue;
        }




        private static BindingFlags bindingFlags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static;



        public static DependencyProperty GetTarget(DependencyObject obj)
        {
            return (DependencyProperty)obj.GetValue(TargetProperty);
        }

        public static void SetTarget(DependencyObject obj, DependencyProperty value)
        {
            obj.SetValue(TargetProperty, value);
        }

        public static readonly DependencyProperty TargetProperty =
            DependencyProperty.RegisterAttached("Target", typeof(DependencyProperty), typeof(Refresh), new PropertyMetadata(null, TargetChanged));

        private static void TargetChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (DesignerProperties.GetIsInDesignMode(d))
                return;

            if (!RefreshInfos.ContainsKey(d))
            {
                RefreshInfos.Add(d, new RefreshInfo());

                if (e.NewValue != null)
                {
                    InitBindInfo(d);
                }
                else
                {
                    SetIsDelay(d, false);
                }
            }
        }

        private static void InitBindInfo(DependencyObject dobj)
        {
            if (!Application.Current.MainWindow.IsLoaded)
            {
                RoutedEventHandler handler = null;
                Action<object, RoutedEventArgs> action = new Action<object, RoutedEventArgs>((o, arg) =>
                {
                    Application.Current.MainWindow.Loaded -= handler;
                    GetBinding(dobj);
                });
                handler = new RoutedEventHandler(action);
                Application.Current.MainWindow.Loaded += handler;
            }
            else
            {
                GetBinding(dobj);
            }
        }

        private static void GetBinding(DependencyObject dobj)
        {
            if (GetTarget(dobj) is null)
            {
                string typeName = dobj.GetType().Name;
                string baseTypeName = dobj.GetType().BaseType.Name;
                if (DefaultTargets.ContainsKey(typeName))
                {
                    SetTarget(dobj, DefaultTargets[typeName]);
                }
                else if (DefaultTargets.ContainsKey(baseTypeName))
                {
                    SetTarget(dobj, DefaultTargets[baseTypeName]);
                }
                else if (DefaultTargets_PropertyName.ContainsKey(typeName))
                {
                    System.Reflection.FieldInfo target = dobj.GetType().GetField(DefaultTargets_PropertyName[typeName]);
                    if (target != null && target.IsStatic && target.FieldType == typeof(DependencyProperty))
                    {
                        SetTarget(dobj, (DependencyProperty)target.GetValue(dobj));
                    }
                }
                else if (DefaultTargets_PropertyName.ContainsKey(baseTypeName))
                {
                    System.Reflection.FieldInfo target = dobj.GetType().GetField(DefaultTargets_PropertyName[baseTypeName]);
                    if (target != null && target.IsStatic && target.FieldType == typeof(DependencyProperty))
                    {
                        SetTarget(dobj, (DependencyProperty)target.GetValue(dobj));
                    }
                }
            }

            if (GetTarget(dobj) is null)
                return;

            Binding bind = BindingOperations.GetBinding(dobj, GetTarget(dobj));

            if (bind != null)
            {
                RefreshInfos[dobj].Binding = bind;
                RefreshInfos[dobj].Timer = new Timer(Delayd, dobj, Timeout.Infinite, Timeout.Infinite);
                //RefreshInfos[dobj].SourceType = bind.Source.GetType();
                //RefreshInfos[dobj].PathInfo = RefreshInfos[dobj].SourceType.GetProperty(bind.Path.Path, bindingFlags);

                AddEvent(dobj, ClearBinding, SetBinding);
            }
        }

        private static void OnAddEvent(DependencyObject dobj, Action<DependencyObject> clearBinding, Action<DependencyObject> setBinding)
        {
            if (dobj is TextBox || dobj.GetType().Name.Contains("NumericUpDown"))
            {
                Control control = dobj as Control;

                control.GotFocus += (o, e) =>
                {
                    if (e.OriginalSource is TextBox)
                    {
                        clearBinding(dobj);
                        //Console.WriteLine("TextBox Got Clear");
                    }
                };

                control.LostFocus += (o, e) =>
                {
                    if (e.OriginalSource is TextBox)
                    {
                        setBinding(dobj);
                        //Console.WriteLine("TextBox Los Set");
                    }
                };

                control.AddHandler(ButtonBase.ClickEvent, new RoutedEventHandler((o, e) =>
                {
                    if (e.OriginalSource is ButtonBase)
                    {
                        clearBinding(dobj);
                        //Console.WriteLine($"{e.OriginalSource.GetType().Name} Down Clear");
                    }
                }), true);

                control.AddHandler(UIElement.MouseUpEvent, new MouseButtonEventHandler((o, e) =>
                {
                    if (e.ChangedButton == MouseButton.Left && e.OriginalSource is ButtonBase)
                    {
                        setBinding(dobj);
                        //Console.WriteLine($"{e.OriginalSource.GetType().Name} up Set");
                    }
                }), true);

                control.AddHandler(UIElement.PreviewKeyDownEvent, new KeyEventHandler((o, e) =>
                {
                    if (e.OriginalSource is TextBox)
                    {
                        if (e.Key == Key.Enter || e.Key == Key.Escape)
                        {
                            if (e.Key == Key.Escape && !GetIsDelay(dobj))
                            {
                                ClearBinding(dobj, true);
                            }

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

                            if (e.Key == Key.Escape)
                            {
                                RecoveryBinding(dobj);
                            }
                        }
                        else if (e.Key == Key.Up || e.Key == Key.Down)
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
            }
            else if (dobj is ComboBox)
            {
                ComboBox comboBox = dobj as ComboBox;

                comboBox.DropDownOpened += (o, e) =>
                {
                    clearBinding(dobj);
                };
                comboBox.DropDownClosed += (o, e) =>
                {
                    setBinding(dobj);
                };
            }
            else if (dobj is ToggleButton)
            {
                ToggleButton toggleButton = dobj as ToggleButton;

                //MouseDown -> PreviewMouseUpEvent -> Click -> MouseLeftButtonUpEvent -> MousUp
                toggleButton.AddHandler(ToggleButton.MouseLeftButtonDownEvent, new MouseButtonEventHandler((o, e) =>
                {
                    clearBinding(dobj);
                }), true);

                toggleButton.AddHandler(ToggleButton.MouseUpEvent, new MouseButtonEventHandler((o, e) =>
                {
                    if (e.ChangedButton == MouseButton.Left)
                    {
                        setBinding(dobj);
                    }
                }), true);
            }

        }

        private static void ClearBinding(DependencyObject dobj)
        {
            ClearBinding(dobj, false);
        }
        private static void ClearBinding(DependencyObject dobj, bool force)
        {
            if (!GetIsDelay(dobj) && !force)
                return;

            RefreshInfos[dobj].Timer.Change(Timeout.Infinite, Timeout.Infinite);

            var value = dobj.GetValue(GetTarget(dobj));
            BindingOperations.ClearBinding(dobj, GetTarget(dobj));
            dobj.SetValue(GetTarget(dobj), value);
        }

        private static void SetBinding(DependencyObject dobj)
        {
            SetBinding(dobj, false);
        }
        private static void SetBinding(DependencyObject dobj, bool force)
        {
            if (!GetIsDelay(dobj) && !force)
                return;

            //写入输入的数据
            //var value = dobj.GetValue(GetTarget(dobj));
            //var refreshInfo = RefreshInfos[dobj];
            //refreshInfo.PathInfo.SetValue(refreshInfo.Binding.Source, value);

            RefreshInfos[dobj].Timer.Change(GetDelayTime(dobj), Timeout.Infinite);
        }


        private static void Delayd(object obj)
        {
            DependencyObject dobj = obj as DependencyObject;
            dobj.Dispatcher.Invoke(RecoveryBinding, dobj);
        }

        private static Action<DependencyObject> RecoveryBinding => dobj =>
        {
            BindingOperations.SetBinding(dobj, GetTarget(dobj), RefreshInfos[dobj].Binding);
        };


        public static int GetDelayTime(DependencyObject obj)
        {
            return (int)obj.GetValue(DelayTimeProperty);
        }

        public static void SetDelayTime(DependencyObject obj, int value)
        {
            obj.SetValue(DelayTimeProperty, value);
        }

        public static readonly DependencyProperty DelayTimeProperty =
            DependencyProperty.RegisterAttached("DelayTime", typeof(int), typeof(Refresh), new PropertyMetadata(4000));



        public static void SetAllDelayTime(int delayTime)
        {
            foreach (var r in RefreshInfos)
            {
                SetDelayTime(r.Key, delayTime);
            }
        }


        class RefreshInfo
        {
            public Binding Binding;
            public Timer Timer;
            //public Type SourceType;
            //public PropertyInfo PathInfo;
        }
    }
}
