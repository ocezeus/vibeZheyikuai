using System;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;

namespace WorkCountdown
{
    /// <summary>
    /// 高精度动画节拍器：用 CreateWaitableTimerEx(HIGH_RESOLUTION) 唤醒一条后台线程，
    /// 再 Invoke 回 UI 线程出帧。WinForms 的 Timer 在 Windows 上最快只能吃到 ~15.6ms 的
    /// 系统节拍（120Hz 屏上等于锁 60fps），高刷屏要跑满就得靠这个。
    /// 创建失败（老系统 / 句柄拿不到）时 Available = false，调用方退回普通 Timer。
    /// </summary>
    internal sealed class HighResTicker : IDisposable
    {
        private const uint CreateWaitableTimerHighResolution = 0x00000002;
        private const uint TimerAllAccess = 0x001F0003;
        private const uint TimerModifyState = 0x0002;
        private const uint EventAllAccess = 0x001F0003;
        private const uint WaitObject0 = 0;
        private const uint WaitTimeout = 0x00000102;
        private const long DueNow = -1;

        [DllImport("kernel32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
        private static extern IntPtr CreateWaitableTimerExW(IntPtr attrs, string name, uint flags, uint access);
        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool SetWaitableTimer(IntPtr handle, ref long due, int period, IntPtr routine, IntPtr arg, bool resume);
        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool CancelWaitableTimer(IntPtr handle);
        [DllImport("kernel32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
        private static extern IntPtr CreateEventW(IntPtr attrs, bool manualReset, bool initialState, string name);
        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool SetEvent(IntPtr handle);
        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool ResetEvent(IntPtr handle);
        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern uint WaitForMultipleObjects(uint count, IntPtr[] handles, bool all, uint ms);
        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern uint WaitForSingleObject(IntPtr handle, uint ms);
        [DllImport("kernel32.dll")]
        private static extern bool CloseHandle(IntPtr handle);

        private IntPtr timer;
        private IntPtr wake;
        private Thread thread;
        private volatile bool running;
        private volatile bool disposed;
        private Control owner;
        private Action callback;
        private int periodMs = 8;

        public bool Available { get { return timer != IntPtr.Zero && wake != IntPtr.Zero; } }

        public HighResTicker()
        {
            try
            {
                timer = CreateWaitableTimerExW(IntPtr.Zero, null, CreateWaitableTimerHighResolution, TimerAllAccess);
                wake = CreateEventW(IntPtr.Zero, false, false, null);
            }
            catch
            {
                timer = IntPtr.Zero;
                wake = IntPtr.Zero;
            }
        }

        /// <summary>开始（或改频）按 periodMs 出帧；tick 在 UI 线程上跑。</summary>
        public void Start(Control target, Action tick, int periodMs)
        {
            if (!Available || disposed || target == null || tick == null) return;
            this.owner = target;
            this.callback = tick;
            this.periodMs = Math.Max(4, Math.Min(100, periodMs));
            if (thread == null || !thread.IsAlive)
            {
                thread = new Thread(Loop);
                thread.IsBackground = true;
                thread.Name = "wc-hi-res-ticker";
                thread.Start();
            }
            running = true;
            ResetEvent(wake);
            SetPeriod(this.periodMs);
            SetEvent(wake);      // 叫醒等在 wake 上的线程
        }

        public void Stop()
        {
            running = false;
            if (Available)
            {
                try { CancelWaitableTimer(timer); } catch { }
                SetEvent(wake);
            }
        }

        private void SetPeriod(int ms)
        {
            try
            {
                long due = DueNow;
                SetWaitableTimer(timer, ref due, Math.Max(4, ms), IntPtr.Zero, IntPtr.Zero, false);
            }
            catch { }
        }

        private void Loop()
        {
            var handles = new IntPtr[] { wake, timer };
            while (!disposed)
            {
                if (!running)
                {
                    ResetEvent(wake);
                    WaitForSingleObject(wake, 1000);
                    continue;
                }
                uint r = WaitForMultipleObjects(2, handles, false, 1000);
                if (disposed) return;
                if (r == WaitObject0) continue;          // wake：可能被 Stop 或改频叫醒
                if (r == WaitTimeout) continue;
                if (r != WaitObject0 + 1) continue;
                if (!running) continue;
                Control target = owner;
                Action tick = callback;
                if (target == null || tick == null) continue;
                try
                {
                    if (target.IsHandleCreated && target.Visible) target.Invoke(tick);
                }
                catch { }
            }
        }

        public void Dispose()
        {
            disposed = true;
            running = false;
            if (Available)
            {
                try { CancelWaitableTimer(timer); } catch { }
                try { SetEvent(wake); } catch { }
            }
            bool exited = true;
            if (thread != null)
            {
                try { exited = thread.Join(300); } catch { exited = false; }
                thread = null;
            }
            // 线程还没退出（正好卡在 Invoke 上）就别关句柄，避免它用到已关闭的句柄；
            // 这种只在进程退出路径上发生，句柄会随进程一起回收。
            if (!exited) return;
            if (wake != IntPtr.Zero) { try { CloseHandle(wake); } catch { } wake = IntPtr.Zero; }
            if (timer != IntPtr.Zero) { try { CloseHandle(timer); } catch { } timer = IntPtr.Zero; }
        }
    }
}
