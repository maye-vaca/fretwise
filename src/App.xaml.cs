using System;
using System.IO;
using Windows.ApplicationModel;
using Windows.ApplicationModel.Activation;
using Windows.UI.Xaml;
using Windows.UI.Xaml.Controls;

namespace GuitarCoach
{
    sealed partial class App : Application
    {
        public App()
        {
            UnhandledException += (s, e) =>
            {
                ShowStartupError(e.Exception);
                e.Handled = true;
            };
            InitializeComponent();
            Suspending += OnSuspending;
        }
        protected override void OnLaunched(LaunchActivatedEventArgs args)
        {
            try
            {
                var frame = Window.Current.Content as Frame;
                if (frame == null) { frame = new Frame(); Window.Current.Content = frame; }
                if (frame.Content == null) frame.Navigate(typeof(MainPage));
            }
            catch (Exception ex) { ShowStartupError(ex); }
            Window.Current.Activate();
        }
        private static void ShowStartupError(Exception exception)
        {
            string detail = exception.ToString();
            try { File.WriteAllText(Path.Combine(Windows.Storage.ApplicationData.Current.LocalFolder.Path, "startup-error.txt"), detail); }
            catch (Exception logError) { detail += "\nCould not save error details: " + logError.Message; }
            Window.Current.Content = new ScrollViewer
            {
                Content = new TextBlock { Text = "Fretwise could not continue.\n\n" + detail, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(30) }
            };
            Window.Current.Activate();
        }
        private void OnSuspending(object sender, SuspendingEventArgs e)
        {
            var frame = Window.Current.Content as Frame;
            var page = frame == null ? null : frame.Content as MainPage;
            if (page != null) { page.StopMicrophone(); page.StopMetronome(); }
        }
    }
}
