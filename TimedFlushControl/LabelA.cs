using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace CustomControl
{
    public class LabelA : Label
    {
        public LabelA()
        {
            BackColor = System.Drawing.Color.Transparent;
            if (!UniversalToolsA.IsDesignMode)
            {
                AddInit();
            }
        }

        internal DateTime InitTime;

        private void InitByTime(object sender, EventArgs args)
        {
            if (DateTime.Now.Subtract(InitTime).TotalMilliseconds >= 2200)
            {
                Init_Delay(null, null);
            }
        }

        private void AddInit()
        {
            this.ParentChanged += Init_Delay;
            this.VisibleChanged += Init_Delay;
            this.Invalidated += Init_Delay;
            this.Paint += Init_Delay;

            InitTime = DateTime.Now;
            UniversalToolsA.UniversalTimer.Tick += InitByTime;
        }

        private void RemoveInit()
        {
            this.ParentChanged -= Init_Delay;
            this.VisibleChanged -= Init_Delay;
            this.Invalidated -= Init_Delay;
            this.Paint -= Init_Delay;

            UniversalToolsA.UniversalTimer.Tick -= InitByTime;
        }

        /// <summary>
        /// 根控件
        /// </summary>
        private Control RootParent
        {
            get
            {
                Control temp = this;
                while (temp.Parent != null)
                {
                    temp = temp.Parent;
                    if (!IsDataPathRootToTop)
                    {
                        if (temp is Form || temp is UserControl)
                        {
                            break;
                        }
                    }
                }
                return temp;
            }
        }

        /// <summary>
        /// 绑定数据路径
        /// </summary>
        [Description("绑定数据路径"), Browsable(true), Category("自定义数据绑定")]
        public string DataPath { get; set; }

        /// <summary>
        /// 绑定数据路径是否寻到顶层窗口
        /// </summary>
        [Description("绑定数据路径是否寻到顶层窗口"), Browsable(true), Category("自定义数据绑定")]
        public bool IsDataPathRootToTop { get; set; } = true;

        /// <summary>
        /// 绑定数据路径是否可用
        /// </summary>
        bool Legal = false;

        /// <summary>
        /// 固定小数位数
        /// </summary>
        [Description("固定小数位数"), Browsable(true), Category("自定义数据转换")]
        public int FixedDecimalPlaces
        {
            get
            {
                return _FixedDecimalPlaces;
            }
            set
            {
                _FixedDecimalPlaces = value;

                if (UniversalToolsA.IsDesignMode)
                {
                    if (_FixedDecimalPlaces <= 0)
                    {
                        Text = "0";
                    }
                    else
                    {
                        Text = "0.";
                        for (int i = 0; i < _FixedDecimalPlaces; i++)
                        {
                            Text += "0";
                        }
                    }
                }
            }
        }
        private int _FixedDecimalPlaces = 0;

        /// <summary>
        /// 绑定成员的类型
        /// </summary>
        MemberTypes memberType;

        /// <summary>
        /// 绑定的字段信息，如果绑定的是字段
        /// </summary>
        FieldInfo bindingField;

        /// <summary>
        /// 绑定的属性信息，如果绑定的是属性
        /// </summary>
        PropertyInfo bindingProperty;

        /// <summary>
        /// 拥有绑定成员的实例
        /// </summary>
        object lastLevelValue;

        private Func<object> GetBindValue;
        private Func<object, string> TextConvert;

        private void Init_Delay(Object sender, EventArgs e)
        {
            //确保容器已加载
            if (Parent is null || string.IsNullOrEmpty(Parent.Text))
            {
                return;
            }

            RemoveInit();

            if (DataPath == null || DataPath == "" || RootParent == null)
            {
                return;
            }

            string[] paths = DataPath.Split('.');
            lastLevelValue = RootParent;
            Type typeTemp = RootParent.GetType();

            for (int i = 0; i < paths.Length; i++)
            {
                memberType = typeTemp.GetMember(paths[i], UniversalToolsA.BindingFlags)[0].MemberType;
                if (memberType == MemberTypes.Field)
                {
                    bindingField = typeTemp.GetField(paths[i], UniversalToolsA.BindingFlags);
                    typeTemp = bindingField.FieldType;
                    if (i < paths.Length - 1)
                        lastLevelValue = bindingField.GetValue(lastLevelValue);
                }
                else if (memberType == MemberTypes.Property)
                {
                    bindingProperty = typeTemp.GetProperty(paths[i], UniversalToolsA.BindingFlags);
                    typeTemp = bindingProperty.PropertyType;
                    if (i < paths.Length - 1)
                        lastLevelValue = bindingProperty.GetValue(lastLevelValue, null);
                }
            }

            if (memberType == MemberTypes.Field)
            {
                GetBindValue = () => bindingField.GetValue(lastLevelValue);
            }
            else if (memberType == MemberTypes.Property)
            {
                GetBindValue = () => bindingProperty.GetValue(lastLevelValue);
            }

            if (GetBindValue is null)
                return;

            if (!typeTemp.IsValueType || typeof(char).IsAssignableFrom(typeTemp) || typeof(bool).IsAssignableFrom(typeTemp))
            {
                TextConvert = _gotobj => _gotobj.ToString();
            }
            else
            {
                TextConvert = _gotobj =>
                {
                    if (decimal.TryParse(_gotobj.ToString(), out decimal numTemp))
                    {
                        if (FixedDecimalPlaces <= 0)
                        {
                            return $"{numTemp}";
                        }
                        else
                        {
                            return numTemp.ToString($"F{FixedDecimalPlaces}");
                        }
                    }
                    return "NaN";
                };
            }

            Legal = true;
            UniversalToolsA.UniversalTimer.Tick += FlushText;
        }

        private void FlushText(Object sender, EventArgs e)
        {
            object obj = GetBindValue();

            if (obj is null)
            {
                this.Text = "null";
            }
            else
            {
                this.Text = TextConvert(obj);
            }
        }
    }
}
