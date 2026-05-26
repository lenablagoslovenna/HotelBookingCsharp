using System;
using System.Windows;
using System.Windows.Media.Imaging;

namespace HotelBooking
{
    public partial class App : Application
    {
        protected override void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);

            var icon = new BitmapImage(new Uri(
                "https://vvrxgzxuolhnpqlerixf.supabase.co/storage/v1/object/public/hotel-images/icon%20mobileapp.ico"));

            EventManager.RegisterClassHandler(
                typeof(Window),
                Window.LoadedEvent,
                new RoutedEventHandler((s, _) =>
                {
                    if (s is Window w) w.Icon = icon;
                }));
        }
    }
}
