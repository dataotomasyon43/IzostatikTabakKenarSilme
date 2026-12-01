using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;

namespace IzostatikTabakKenarSilme.Controls
{
    // Gizli basılı tutma butonu: normal buton gibi görünür, kısa dokunuşta
    // hiçbir şey yapmaz. HoldSeconds (varsayılan 10 s) boyunca kesintisiz
    // basılı tutulursa HoldCompleted verir. Ekranda süre/ilerleme gösterilmez;
    // yöntemi bilmeyen operatör reçete / form ekleyip silemesin diye.
    // Normal Click olayı verilmez.
    public class HoldConfirmButton : Button
    {
        public static readonly DependencyProperty HoldSecondsProperty =
            DependencyProperty.Register(nameof(HoldSeconds), typeof(double), typeof(HoldConfirmButton),
                new PropertyMetadata(10.0));

        public static readonly RoutedEvent HoldCompletedEvent =
            EventManager.RegisterRoutedEvent(nameof(HoldCompleted), RoutingStrategy.Bubble,
                typeof(RoutedEventHandler), typeof(HoldConfirmButton));

        // Basılı tutma süresi (s).
        public double HoldSeconds
        {
            get => (double)GetValue(HoldSecondsProperty);
            set => SetValue(HoldSecondsProperty, value);
        }

        // Süre dolunca (işlemi yap).
        public event RoutedEventHandler HoldCompleted
        {
            add => AddHandler(HoldCompletedEvent, value);
            remove => RemoveHandler(HoldCompletedEvent, value);
        }

        private readonly DispatcherTimer _timer;

        public HoldConfirmButton()
        {
            Stylus.SetIsPressAndHoldEnabled(this, false);
            Stylus.SetIsFlicksEnabled(this, false);
            Focusable = false;

            _timer = new DispatcherTimer(DispatcherPriority.Input);
            _timer.Tick += Timer_Tick;

            IsEnabledChanged += (s, e) =>
            {
                if (!IsEnabled)
                    _timer.Stop();
            };
            Unloaded += (s, e) => _timer.Stop();
        }

        protected override void OnIsPressedChanged(DependencyPropertyChangedEventArgs e)
        {
            base.OnIsPressedChanged(e);

            if (IsPressed)
            {
                _timer.Interval = TimeSpan.FromSeconds(HoldSeconds > 0 ? HoldSeconds : 0.1);
                _timer.Start();
            }
            else
            {
                _timer.Stop();
            }
        }

        protected override void OnLostMouseCapture(MouseEventArgs e)
        {
            base.OnLostMouseCapture(e);
            _timer.Stop();
        }

        // Kısa dokunuş hiçbir şey yapmaz; işlem yalnızca HoldCompleted ile.
        protected override void OnClick()
        {
        }

        private void Timer_Tick(object sender, EventArgs e)
        {
            _timer.Stop();
            if (!IsPressed)
                return;

            // Süre doldu: önce basılı durumu bitir (yakalamayı bırak), sonra
            // işlemi başlat. Açılan onay penceresinde parmağın kalkması
            // tıklama sayılmaz.
            ReleaseMouseCapture();
            Dispatcher.BeginInvoke(new Action(() =>
                RaiseEvent(new RoutedEventArgs(HoldCompletedEvent, this))), DispatcherPriority.Input);
        }
    }
}
