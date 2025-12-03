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
    public class NumericUpDownA_Delay : NumericUpDown
    {
        #region 数字输入框，公共存储路径初始化

        /// <summary>
        /// 是否跳过创建存储文件
        /// </summary>
        public static bool IsSkipCreateSave { get; set; } = true;
        static bool IsJsonInited;
        static string jsonFilePath;//存储值路径
        static MyJson NumericJson;

        //static NumericUpDownA()
        //{
        //    if (!UniversalToolsA.IsDesignMode)
        //    {
        //        if (!IsSkipCreateSave)
        //        {
        //            jsonFilePath = Application.ProductName + "_NumericUpDownA_StoredValue.json";//存储值路径赋值
        //            NumericJson = new MyJson(jsonFilePath);
        //        }
        //    }
        //}

        #endregion

        private Timer timer;
        private bool IsInited = false;
        public bool IsEditing = false;
        public bool Is_Edit_Delayed = true;
        private Color lightRed = Color.FromArgb(255, 128, 128);
        private Color backColor;
        private Color foreColor;
        private bool isShowErrorMessage = true;
        public event Func<NumericUpDownA_Delay, decimal, bool> Verify;
        public event Action InitFinished;
        public event Action Editing;
        public event Action<decimal> SetValue;
        public event Action<NumericUpDownA_Delay> DownButtonClick;
        public event Action<NumericUpDownA_Delay> UpButtonClick;
        private Func<bool> FinishInput;
        private Func<object> GetBindValue;
        private Action<object> SetBindValue;
        private Func<decimal, object> ValueConvert;

        public NumericUpDownA_Delay()
        {
            this.Maximum = decimal.MaxValue;
            this.Minimum = decimal.MinValue;

            if (UniversalToolsA.IsDesignMode)
                return;

            if (!IsJsonInited)
            {
                if (!IsSkipCreateSave)
                {
                    IsJsonInited = true;

                    string storagePath = $"{Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments)}/{Application.ProductName}/StoredValue";
                    if (!System.IO.Directory.Exists(storagePath))
                    {
                        System.IO.Directory.CreateDirectory(storagePath);
                    }
                    jsonFilePath = $"{storagePath}/NumericUpDownA_Delay_Public.json";//存储值路径赋值
                    NumericJson = new MyJson(jsonFilePath);
                }
            }
            InitAtOnce();
            AddInit();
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
            // 不在容器中时 ParentForm == Parent
            // 1. 先触发一次VisibleChanged，能拿到其它属性，拿不到ParentForm，Visible为false；
            // 2. 再触发一次ParentChanged，能拿到ParentForm(未初始化)和其它属性，Visible为false，ParentForm的Visible为false；
            // 3. 延迟初始化可以拿到全部属性。
            // 在容器中时，预设容器 Visible = true
            // 1. 先触发一次ParentChanged，能拿到Parent(未初始化)，拿不到Parent`s Parent，拿不到ParentForm，拿不到其它属性(为初始值)，Visible为true，Parent的Visible为true；
            // 2. 再触发一次VisibleChanged，能拿到Parent和其它属性，拿不到Parent`s Parent，拿不到ParentForm，Visible为false，Parent的Visible为true；
            // 3. 延迟初始化可以拿到全部属性。
            //
            // 本控件Visible == true
            // 不在容器中时 ParentForm == Parent
            // 1. 先触发一次ParentChanged，能拿到ParentForm(未初始化)和其它属性，Visible为false，ParentForm的Visible为false；
            // 2. 再触发一次VisibleChanged，能拿到ParentForm(未初始化)和其它属性，Visible为false，ParentForm的Visible为false；
            // 3. 再触发一次VisibleChanged，能拿到全部属性，Visible全为true；
            // 4. 最后触发Paint，能拿到全部属性。
            // 在容器中时，预设容器 Visible = true
            // 1. 先触发一次ParentChanged，能拿到Parent(未初始化)，拿不到Parent`s Parent，拿不到ParentForm，拿不到其它属性(为初始值)，Visible为true，Parent的Visible为true；
            // 2. 再触发一次VisibleChanged，能拿到全部属性，Visible全为true；
            // 3. 再触发一次Invalidated，能拿到全部属性，Visible全为true；
            // 4. 最后触发Paint，能拿到全部属性。

            // 容器Visible = true时，VisibleChanged 在所有情况下都能拿到其它属性，但是Visible属性未必为真值(先期值跟随容器)，Parent、Parent`s Parent、ParentForm 未必能拿到；
            // 容器Visible = false时，不会触发VisibleChanged，只会触发一次ParentChanged，能拿到Parent(未初始化)，拿不到Parent`s Parent，拿不到ParentForm，拿不到其它属性(为初始值)，Visible为true，Parent的Visible为true。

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
        /// 反射字段路径
        /// </summary>
        [Description("绑定数据路径"), Browsable(true), Category("自定义数据绑定")]
        public string DataPath { get; set; }

        /// <summary>
        /// 绑定数据路径是否寻到顶层窗口
        /// </summary>
        [Description("绑定数据路径是否寻到顶层窗口"), Browsable(true), Category("自定义数据绑定")]
        public bool IsDataPathRootToTop { get; set; } = true;

        /// <summary>
        /// 是否只读绑定值，不写入数据到绑定路径
        /// </summary>
        [Description("是否只读绑定值，不写入数据到绑定路径"), Browsable(true), Category("自定义数据绑定")]
        public bool IsReadOnly { get; set; }

        /// <summary>
        /// 输入新值之后，刷新实时值的间隔
        /// </summary>
        [Description("输入值后的延迟刷新间隔，值为0时关闭延迟刷新"), Browsable(true), Category("自定义显示控制")]
        public int RecoveryDelay
        {
            get => _RecoveryDelay;
            set
            {
                _RecoveryDelay = value < 0 ? 0 : value;
            }
        }
        private int _RecoveryDelay = 4;

        /// <summary>
        /// 超限后是否恢复为最大值
        /// </summary>
        [Description("超上限后是否恢复为最大值"), Browsable(true), Category("自定义数据限制")]
        public bool IsRestoreMaxValue { get; set; }

        /// <summary>
        /// 超限后是否恢复为最小值
        /// </summary>
        [Description("超下限后是否恢复为最小值"), Browsable(true), Category("自定义数据限制")]
        public bool IsRestoreMinValue { get; set; }

        /// <summary>
        /// 最大值
        /// </summary>
        [Description("最大值"), Browsable(true), Category("自定义数据限制")]
        public decimal MaxValue
        {
            get => _MaxValue;
            set
            {
                _MaxValue = value;
                if (Value > _MaxValue)
                {
                    Value = _MaxValue;
                    if (IsInited)
                    {
                        FinishInput();
                    }
                }
            }
        }
        private decimal _MaxValue = 1000;

        /// <summary>
        /// 最小值
        /// </summary>
        [Description("最小值"), Browsable(true), Category("自定义数据限制")]
        public decimal MinValue
        {
            get => _MinValue;
            set
            {
                _MinValue = value;
                if (Value < _MinValue)
                {
                    Value = _MinValue;
                    if (IsInited)
                    {
                        FinishInput();
                    }
                }
            }
        }
        private decimal _MinValue = 0;

        /// <summary>
        /// 是否自动存储值
        /// </summary>
        [Description("自动存储开关"), Browsable(true), Category("自定义功能")]
        public bool IsAutoSaveValue { get; set; } = false;

        /// <summary>
        /// 是否显示按钮，默认关闭
        /// </summary>
        [Description("设置按钮显示开关"), Browsable(true), Category("自定义功能")]
        public bool HasExternalSetButton { get; set; } = false;

        /// <summary>
        /// 是否在选中控件时显示编辑状态
        /// </summary>
        [Description("是否在选中控件时显示编辑状态"), Browsable(true), Category("自定义功能")]
        public bool IsShowEditingStatusWhenEnterOrClick { get; set; } = false;

        /// <summary>
        /// 当前对象的ID，使用窗体名和控件名组合而成
        /// hashCode会变化，故不采用
        /// </summary>
        protected string ThisName
        {
            get
            {
                Stack<string> _stack = new Stack<string>();
                StringBuilder _strb = new StringBuilder();
                Control _parent = this.Parent;
                while (_parent != null)
                {
                    if (!string.IsNullOrWhiteSpace(_parent.Name))
                    {
                        _stack.Push(_parent.Name);
                    }
                    _parent = _parent.Parent;
                }
                while (_stack.Count > 0)
                {
                    _strb.Append(_stack.Pop());
                    _strb.Append("_");
                }
                _strb.Append(this.Name);
                return _strb.ToString();
            }
        }

        /// <summary>
        /// 缓存值，保存上一次的合法值，若新输入值不符合上下限，则恢复缓存值为显示值
        /// </summary>
        private decimal ValueTemp = 0;

        private void InitAtOnce()
        {
            timer = new Timer();
            timer.Interval = RecoveryDelay * 1000;

            timer.Tick += (o, arg) =>
            {
                timer.Stop();
                //恢复刷新
                Is_Edit_Delayed = true;
            };

            Editing += () =>
            {
                timer.Stop();
                BackColor = lightRed;
                ForeColor = Color.Black;
                IsEditing = true;
                Is_Edit_Delayed = false;
            };

            FinishInput += () =>
            {
                //值验证
                bool is_verified = (Verify != null) ? Verify(this, Value) : Verified();
                if (is_verified)
                {
                    ValueTemp = Value;
                    WriteValue();

                    //恢复刷新
                    if (RecoveryDelay > 0)
                    {
                        timer.Interval = RecoveryDelay * 1000;
                        timer.Start();
                    }
                    else
                    {
                        Is_Edit_Delayed = true;
                    }
                }
                else
                {
                    if (RestoreValue())
                    {
                        WriteValue();
                    }

                    //恢复刷新
                    Is_Edit_Delayed = true;
                }

                //恢复显示状态
                RestoreDisplayStatus();
                return is_verified;
            };
        }

        /// <summary>
        /// 使用定时器延时初始化，否则当前控件名无法读取，且初始化Value值与上下限会冲突
        /// </summary>
        /// <param name="sender"></param>
        /// <param name="e"></param>
        private void Init_Delay(object sender, EventArgs e)
        {
            //NumricUpdown需要根据ParentForm确认ThisName
            if (ParentForm is null || string.IsNullOrEmpty(ParentForm.Text))
            {
                return;
            }

            RemoveInit();

            backColor = BackColor;
            foreColor = ForeColor;

            if (IsShowEditingStatusWhenEnterOrClick)
            {
                //内置事件触发Editing放在初始化，防止被内置Editing错误初始化背景色
                Enter += (o, args) =>
                {
                    if (ReadOnly)
                        return;

                    Editing();
                };
                Click += (o, args) =>
                {
                    if (ReadOnly)
                        return;

                    Editing();
                };
            }

            Leave += (o, args) =>
            {
                if (ReadOnly)
                    return;

                if (!HasExternalSetButton && (IsEditing || BackColor == lightRed))
                {
                    FinishInput();
                }
            };

            KeyPress += (o, arg) =>
            {
                if (ReadOnly)
                    return;

                if (arg.KeyChar == (char)Keys.Enter)
                {
                    if (!HasExternalSetButton)
                    {
                        FinishInput();
                        arg.Handled = true;
                        arg.KeyChar = (char)Keys.D0;
                    }
                }
                else
                {
                    Editing();
                }
            };



            ValueTemp = Value;

            if (IsAutoSaveValue)
            {
                //ThisName设置完成，可以读取
                string resultString = NumericJson?.ReadValue(ThisName);
                if (resultString != null)
                {
                    decimal.TryParse(resultString, out ValueTemp);
                }
            }

            //判断初始值范围
            if (ValueTemp > MaxValue || ValueTemp < MinValue)
            {
                ValueTemp = MinValue;
            }

            //初始化值
            Value = ValueTemp;

            //反射解析
            GetDataMeta();

            //将初始化的值传给绑定的变量
            _SetValue();


            InitFinished?.Invoke();
            IsInited = true;
        }

        /// <summary>
        /// 判断值是否符合上下限
        /// </summary>
        private bool Verified()
        {
            if (Value > MaxValue || Value < MinValue)
            {
                if (isShowErrorMessage)
                {
                    MessageBox.Show(Parent.Text + $"输入值{Value}超出范围\n" + $"上限:{MaxValue}, 下限:{MinValue}");
                }
                return false;
            }
            else
            {
                return true;
            }
        }

        private bool RestoreValue()
        {
            if (Value > MaxValue)
            {
                if (IsRestoreMaxValue)
                {
                    Value = MaxValue;
                    return true;
                }
            }
            else if (Value < MinValue)
            {
                if (IsRestoreMinValue)
                {
                    Value = MinValue;
                    return true;
                }
            }

            Value = ValueTemp;
            return false;
        }

        private void WriteValue()
        {
            //写绑定值
            _SetValue();
            //自动存储
            if (IsAutoSaveValue)
            {
                SaveValue();
            }

            SetValue?.Invoke(Value);
        }

        /// <summary>
        /// 恢复显示状态
        /// </summary>
        private void RestoreDisplayStatus()
        {
            BackColor = backColor;
            ForeColor = foreColor;
            IsEditing = false;
        }

        /// <summary>
        /// 手动设定值
        /// </summary>
        /// <param name="num">设定值</param>
        public bool ManualSetValue(decimal num)
        {
            timer.Stop();
            Is_Edit_Delayed = false;

            if (this.Value != num)
                this.Value = num;

            isShowErrorMessage = false;
            bool result = FinishInput();
            isShowErrorMessage = true;

            return result;
        }

        /// <summary>
        /// 手动设定值
        /// </summary>
        public bool ManualSetValue()
        {
            return ManualSetValue(this.Value);
        }

        public override void DownButton()
        {
            if (ReadOnly)
                return;
            Editing();

            base.DownButton();

            FinishInput();
            DownButtonClick?.Invoke(this);
        }

        public override void UpButton()
        {
            if (ReadOnly)
                return;
            Editing();

            base.UpButton();

            FinishInput();
            UpButtonClick?.Invoke(this);
        }

        #region 反射解析字段
        /// <summary>
        /// 反射解析是否可用
        /// </summary>
        private bool Legal = false;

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

        #endregion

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
        /// 反射解析
        /// </summary>
        private void GetDataMeta()
        {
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
                SetBindValue = dec => bindingField.SetValue(lastLevelValue, dec);
            }
            else if (memberType == MemberTypes.Property)
            {
                GetBindValue = () => bindingProperty.GetValue(lastLevelValue);
                SetBindValue = dec => bindingProperty.SetValue(lastLevelValue, dec);
            }

            if (GetBindValue is null)
                return;

            switch (typeTemp.ToString())
            {
                case "System.Byte":
                    ValueConvert = num => (byte)(long)num;
                    break;
                case "System.Int16":
                    ValueConvert = num => (short)(long)num;
                    break;
                case "System.UInt16":
                    ValueConvert = num => (ushort)(long)num;
                    break;
                case "System.Int32":
                    ValueConvert = num => (int)(long)num;
                    break;
                case "System.UInt32":
                    ValueConvert = num => (uint)(long)num;
                    break;
                case "System.Int64":
                    ValueConvert = num => (long)num;
                    break;
                case "System.UInt64":
                    ValueConvert = num => (ulong)(long)num;
                    break;
                case "System.Single":
                    ValueConvert = num => (float)num;
                    break;
                case "System.Double":
                    ValueConvert = num => (double)num;
                    break;
                case "System.Decimal":
                    ValueConvert = num => num;
                    break;
                default:
                    return;
            }

            Legal = true;
            UniversalToolsA.UniversalTimer.Tick += FlushDisplay;
        }

        private void FlushDisplay(Object sender, EventArgs e)
        {
            if (!Is_Edit_Delayed)
                return;

            this.Value = Convert.ToDecimal(GetBindValue());
            this.ValueTemp = this.Value;
        }

        /// <summary>
        /// 保存值
        /// </summary>
        public void SaveValue()
        {
            NumericJson?.InsertValue(ThisName, this.Value);
        }

        /// <summary>
        /// 传输值
        /// </summary>
        private void _SetValue()
        {
            if (!Legal) return;
            if (IsReadOnly) return;

            SetBindValue(ValueConvert(Value));
        }

        protected override void OnMouseWheel(MouseEventArgs e)
        {
            //重写空方法关闭滚轮输入
        }

    }
}
