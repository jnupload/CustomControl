using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Drawing;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace CustomControl
{
    public class ButtonA : Button
    {
        public ButtonA()
        {
            this.BackColor = Color.Transparent;

            if (!UniversalToolsA.IsDesignMode)
            {
                AddInit();
                Click += SetValue;//确保内部Click响应在外部添加事件之前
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
        /// 按钮状态0文本
        /// </summary>
        [Description("状态0显示文本"), Browsable(true), Category("自定义数据显示")]
        public string Status0_Text
        {
            get => _Status0_Text;
            set
            {
                _Status0_Text = value;

                if (UniversalToolsA.IsDesignMode)
                    Text = _Status0_Text;
            }
        }

        private string _Status0_Text = "Button";

        /// <summary>
        /// 按钮状态1文本
        /// </summary>
        [Description("状态1显示文本"), Browsable(true), Category("自定义数据显示")]
        public string Status1_Text { get; set; } = "Button";

        /// <summary>
        /// 按钮状态0背景颜色
        /// </summary>
        [Description("状态0背景颜色"), Browsable(true), Category("自定义数据显示")]
        public Color Status0_BackColor
        {
            get => _Status0_BackColor;
            set
            {
                _Status0_BackColor = value;

                if (UniversalToolsA.IsDesignMode)
                    BackColor = _Status0_BackColor;
            }
        }

        private Color _Status0_BackColor = Color.Transparent;

        /// <summary>
        /// 按钮状态1背景颜色
        /// </summary>
        [Description("状态1背景颜色"), Browsable(true), Category("自定义数据显示")]
        public Color Status1_BackColor { get; set; } = Color.Lime;


        /// <summary>
        /// 按钮状态0前景颜色
        /// </summary>
        [Description("状态0前景颜色"), Browsable(true), Category("自定义数据显示")]
        public Color Status0_ForeColor
        {
            get => _Status0_ForeColor;
            set
            {
                _Status0_ForeColor = value;

                if (UniversalToolsA.IsDesignMode)
                    ForeColor = _Status0_ForeColor;
            }
        }

        private Color _Status0_ForeColor = Color.Black;

        /// <summary>
        /// 按钮状态1前景颜色
        /// </summary>
        [Description("状态1前景颜色"), Browsable(true), Category("自定义数据显示")]
        public Color Status1_ForeColor { get; set; } = Color.Black;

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
        /// 是否将值写入绑定路径
        /// </summary>
        [Description("是否将值写入绑定路径"), Browsable(true), Category("自定义数据绑定")]
        public bool IsWriteValue { get; set; } = true;

        /// <summary>
        /// 绑定数据路径是否可用
        /// </summary>
        bool Legal = false;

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
        private Action<object> SetBindValue;

        /// <summary>
        /// 延迟初始化，解析反射路径
        /// </summary>
        /// <param name="sender"></param>
        /// <param name="e"></param>
        void Init_Delay(object sender, EventArgs e)
        {
            //确保容器已加载
            if (Parent is null || string.IsNullOrEmpty(Parent.Text))
            {
                return;
            }

            RemoveInit();

            if (DataPath == null || DataPath == "" || RootParent == null)
            {
                Click -= SetValue;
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
                SetBindValue = b => bindingField.SetValue(lastLevelValue, b);
            }
            else if (memberType == MemberTypes.Property)
            {
                GetBindValue = () => bindingProperty.GetValue(lastLevelValue);
                SetBindValue = b => bindingProperty.SetValue(lastLevelValue, b);
            }

            if (GetBindValue is null)
            {
                Click -= SetValue;
                return;
            }

            if ((memberType == MemberTypes.Field && bindingField.FieldType.ToString() == "System.Boolean")
             || (memberType == MemberTypes.Property && bindingProperty.PropertyType.ToString() == "System.Boolean"))
            {
                Legal = true;
                UniversalToolsA.UniversalTimer.Tick += FlushStatus;
                if (!IsWriteValue)
                {
                    Click -= SetValue;
                }
            }
            else
            {
                Click -= SetValue;
            }
        }

        void FlushStatus(object sender, EventArgs e)
        {
            bool StatusDisplay = (bool)GetBindValue();

            this.BackColor = StatusDisplay ? Status1_BackColor : Status0_BackColor;
            this.ForeColor = StatusDisplay ? Status1_ForeColor : Status0_ForeColor;
            this.Text = StatusDisplay ? Status1_Text : Status0_Text;
        }

        private void SetValue(object sender, EventArgs e)
        {
            bool b = (bool)GetBindValue();
            SetBindValue(!b);
        }
    }
}
