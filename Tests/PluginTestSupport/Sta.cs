using System;
using System.Runtime.ExceptionServices;
using System.Threading;

namespace PluginTestSupport
{
    /// <summary>WPF controls need an STA thread with a dispatcher.</summary>
    public static class Sta
    {
        public static T Run<T>(Func<T> func)
        {
            T result = default;
            ExceptionDispatchInfo error = null;
            var t = new Thread(() =>
            {
                try { result = func(); }
                catch (Exception ex) { error = ExceptionDispatchInfo.Capture(ex); }
            });
            t.SetApartmentState(ApartmentState.STA);
            t.Start();
            t.Join();
            error?.Throw();
            return result;
        }

        public static void Run(Action action) => Run<object>(() => { action(); return null; });
    }
}
