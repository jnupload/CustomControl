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
using CustomControl.Properties;

namespace CustomControl
{
    public enum Lamp : int
    {
        GrayLamp = 0,
        GreenLamp = 1,
        RedLamp = 2,
        YellowLamp = 3
    }

    public class LampA : PictureBox
    {
        public static Image GrayLamp = Resources.GrayLamp;
        public static Image GreenLamp = Resources.GreenLamp;
        public static Image RedLamp = Resources.RedLamp;
        public static Image YellowLamp = Resources.YellowLamp;
        public static readonly Dictionary<Lamp, Image> LampImage = new Dictionary<Lamp, Image>(4)
        {
            { Lamp.GrayLamp, GrayLamp },
            { Lamp.GreenLamp, GreenLamp },
            { Lamp.RedLamp, RedLamp },
            { Lamp.YellowLamp, YellowLamp }
        };

        public LampA()
        {
            SizeMode = PictureBoxSizeMode.StretchImage;
            Size = new Size(30, 30);
            Image = LampImage[CurrentLamp];
            BackColor = Color.Transparent;

            if (!UniversalToolsA.IsDesignMode)
            {
                BlinkInterval = 500 / UniversalToolsA.UniversalTimer.Interval;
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
            // 依赖事件触发初始化，定时器作为保底，RemoveInit放在初始化方法体中
            //
            // 本控件Visible == false
            // 不在容器中时
            // 1. 先触发一次VisibleChanged，能拿到其它属性，拿不到Parent，Visible为false；
            // 2. 再触发一次ParentChanged，能拿到Parent(未初始化)和其它属性，Visible为false，Parent的Visible为false；
            // 3. 延迟初始化可以拿到全部属性。
            // 在容器中时，预设容器 Visible = true
            // 1. 先触发一次ParentChanged，能拿到Parent(未初始化)，拿不到Parent`s Parent，拿不到其它属性(为初始值)，Visible为true，Parent的Visible为true；
            // 2. 再触发一次VisibleChanged，能拿到Parent和其它属性，拿不到Parent`s Parent，Visible为false，Parent的Visible为true；
            // 3. 延迟初始化可以拿到全部属性。
            //
            // 本控件Visible == true
            // 不在容器中时
            // 1. 先触发一次ParentChanged，能拿到Parent(未初始化)和其它属性，Visible为false，Parent的Visible为false；
            // 2. 再触发一次VisibleChanged，能拿到Parent(未初始化)和其它属性，Visible为false，Parent的Visible为false；
            // 3. 再触发一次VisibleChanged，能拿到全部属性，Visible全为true；
            // 4. 再触发一次Invalidated，能拿到全部属性，Visible全为true；
            // 5. 再触发一次Invalidated，能拿到全部属性，Visible全为true；
            // 6. 最后触发Paint，能拿到全部属性。
            // 在容器中时，预设容器 Visible = true
            // 1. 先触发一次ParentChanged，能拿到Parent(未初始化)，拿不到Parent`s Parent，拿不到其它属性(为初始值)，Visible为true，Parent的Visible为true；
            // 2. 再触发一次VisibleChanged，能拿到全部属性，Visible全为true；
            // 3. 再触发一次Invalidated，能拿到全部属性，Visible全为true；
            // 4. 再触发一次Invalidated，能拿到全部属性，Visible全为true；
            // 5. 最后触发Paint，能拿到全部属性。

            // 容器Visible = true时，VisibleChanged 在所有情况下都能拿到其它属性，但是Visible属性未必为真值(先期值跟随容器)，Parent、Parent`s Parent 未必能拿到；
            // 容器Visible = false时，不会触发VisibleChanged，只会触发一次ParentChanged，能拿到Parent(未初始化)，拿不到Parent`s Parent，拿不到其它属性(为初始值)，Visible为true，Parent的Visible为true。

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
        /// 状态0
        /// </summary>
        [Description("状态0显示颜色"), Browsable(true), Category("自定义数据显示")]
        public Lamp Status0_Image { get; set; } = Lamp.GrayLamp;

        /// <summary>
        /// 状态1
        /// </summary>
        [Description("状态1显示颜色"), Browsable(true), Category("自定义数据显示")]
        public Lamp Status1_Image { get; set; } = Lamp.GreenLamp;

        /// <summary>
        /// 指示灯闪烁标志
        /// </summary>
        [Description("闪烁状态"), Browsable(true), Category("自定义显示控制")]
        public bool Blink { get; set; } = false;

        /// <summary>
        /// 闪烁周期
        /// </summary>
        private int BlinkInterval = 10;

        /// <summary>
        /// 闪烁计时
        /// </summary>
        private int BlinkTiming = 0;

        /// <summary>
        /// 当前灯的颜色
        /// </summary>
        public Lamp CurrentLamp = Lamp.GrayLamp;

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

        private void Init_Delay(Object sender, EventArgs e)
        {
            //确保容器已加载
            if (Parent is null || string.IsNullOrEmpty(Parent.Text))
            {
                return;
            }

            RemoveInit();

            this.Width = this.Height;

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

            if ((memberType == MemberTypes.Field && bindingField.FieldType.ToString() == "System.Boolean")
             || (memberType == MemberTypes.Property && bindingProperty.PropertyType.ToString() == "System.Boolean"))
            {
                Legal = true;
                UniversalToolsA.UniversalTimer.Tick += FlushStatus;
            }
        }

        private void FlushStatus(Object sender, EventArgs e)
        {
            bool StatusDisplay = (bool)GetBindValue();

            CurrentLamp = StatusDisplay ? Status1_Image : Status0_Image;

            if (Blink && CurrentLamp != Status0_Image)
            {
                if (BlinkTiming >= BlinkInterval)
                {
                    BlinkTiming = 0;
                    Image = Image == LampImage[Status0_Image] ?
                        LampImage[CurrentLamp] : LampImage[Status0_Image];
                }
                else
                {
                    BlinkTiming += 1;
                }
            }
            else
            {
                Image = LampImage[CurrentLamp];
            }
        }

    }
}
