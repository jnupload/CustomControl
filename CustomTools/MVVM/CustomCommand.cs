using System;
using System.Windows.Input;

namespace CustomControl
{
    public class CustomCommand : ICommand
    {
        public CustomCommand(Action<object> Exec, Func<object, bool> CanExec = null)
        {
            this.Exec = Exec;
            this.CanExec = CanExec;
        }

        private Action<object> Exec;
        private Func<object, bool> CanExec;

        public event EventHandler CanExecuteChanged;

        public bool CanExecute(object parameter)
        {
            return CanExec == null ? true : CanExec(parameter);
        }

        public void Execute(object parameter)
        {
            Exec(parameter);
        }
    }
}
