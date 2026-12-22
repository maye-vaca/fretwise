using System;
using System.Threading.Tasks;
using GuitarCoach.Services;
using GuitarCoach.Core;
using Windows.UI.Xaml.Automation;
using Windows.UI.Xaml.Automation.Peers;
using Windows.UI;
using Windows.UI.Xaml;
using Windows.UI.Xaml.Controls;
using Windows.UI.Xaml.Media;

namespace GuitarCoach
{
    public sealed partial class MainPage : Page
    {
        private readonly ProgressStore store = new ProgressStore();
        private bool progressAvailable;
        private string currentPage = "Home";
        public MainPage()
        {
            InitializeComponent();
            Loaded += async (s, e) =>
            {
                try { await store.LoadAsync(); progressAvailable = true; }
                catch (Exception ex) { StorageStatus.Visibility = Visibility.Visible; SetStatus(StorageStatus, "Progress could not be loaded: " + ex.Message + " Practice remains available; saving is disabled to preserve your file."); }
                AttachNavigationInput();
                if (history.Current == null) Navigate("Home");
                else RenderPage(history.Current);
            };
            Unloaded += (s, e) => { StopMicrophone(); StopMetronome(); DetachNavigationInput(); };
            Windows.UI.Xaml.Window.Current.VisibilityChanged += (s, e) =>
            {
                if (!e.Visible) { StopMicrophone(); StopMetronome(); }
            };
        }
        private async Task SaveProgress()
        {
            if (!progressAvailable) return;
            try { await store.SaveAsync(); StorageStatus.Visibility = Visibility.Collapsed; }
            catch (Exception ex) { StorageStatus.Visibility = Visibility.Visible; SetStatus(StorageStatus, "Progress save failed: " + ex.Message + ". Your current session is still available in memory."); }
        }
        private void NavigationInvoked(NavigationView sender, NavigationViewItemInvokedEventArgs args)
        {
            var item = args.InvokedItemContainer as NavigationViewItem;
            if (item != null && !syncingNavigation && currentPage != (string)item.Tag) Navigate((string)item.Tag);
        }
        private void Navigate(string page)
        {
            scrollPositions[currentPage] = PageScroll.VerticalOffset;
            history.Visit(page);
            RenderPage(page);
        }
        private void RenderPage(string page, bool restoreScroll = false)
        {
            StopMicrophone();
            StopMetronome();
            currentPage = page;
            bool lesson = page.StartsWith("Lesson:"), practice = page.StartsWith("Practice:");
            string section = lesson || practice ? "Learn" : page;
            syncingNavigation = true;
            foreach (NavigationViewItem item in Navigation.MenuItems)
                if ((string)item.Tag == section) { Navigation.SelectedItem = item; break; }
            syncingNavigation = false;
            Navigation.IsBackEnabled = history.CanGoBack;
            PageTitle.Text = lesson ? "Lesson" : practice ? "Random practice" : page;
            PageContent.Children.Clear();
            if (lesson || practice)
            {
                var parts = page.Split(':');
                var content = Array.Find(Lessons.All, l => l.Topic == parts[1]);
                if (content == null) throw new ArgumentException("Unknown lesson route: " + page);
                if (practice) ShowLessonPractice(content, parts[2]); else ShowLesson(content);
            }
            switch (page)
            {
                case "Home": ShowHome(); break;
                case "Learn": ShowLearn(); break;
                case "Theory lab": ShowTheory(); break;
                case "Quiz me": ShowQuiz(); break;
                case "Tuner": ShowTuner(); break;
                case "Progress": ShowProgress(); break;
            }
            double offset;
            PageScroll.ChangeView(null, restoreScroll && scrollPositions.TryGetValue(page, out offset) ? offset : 0, null, true);
        }
        private static SolidColorBrush Brush(byte r, byte g, byte b) { return new SolidColorBrush(Color.FromArgb(255, r, g, b)); }
        private static TextBlock Label(string text, double size = 15)
        {
            return new TextBlock { Text = text, FontSize = size, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 12) };
        }
        private static Button ActionButton(string text, Action action, string help = null)
        {
            var button = new Button { Content = new TextBlock { Text = text, TextWrapping = TextWrapping.Wrap, TextAlignment = TextAlignment.Center } };
            AutomationProperties.SetName(button, text);
            if (help != null) SupplementalHelp(button, help);
            button.Click += (s, e) => action();
            return button;
        }
        private static Button PrimaryButton(string text, Action action)
        {
            var button = ActionButton(text, action);
            button.Background = (Brush)Application.Current.Resources["AccentBrush"];
            button.Foreground = (Brush)Application.Current.Resources["PageBrush"];
            return button;
        }
        private static void SupplementalHelp(FrameworkElement control, string text)
        {
            AutomationProperties.SetHelpText(control, text);
            ToolTipService.SetToolTip(control, new ToolTip
            {
                Content = new TextBlock { Text = text, TextWrapping = TextWrapping.Wrap, MaxWidth = 280 }
            });
        }
        private static TextBlock StatusLabel(string text, double size = 15)
        {
            var label = Label(text, size);
            AutomationProperties.SetLiveSetting(label, AutomationLiveSetting.Polite);
            return label;
        }
        private static void SetStatus(TextBlock target, string text, bool announce = true)
        {
            if (target.Text == text) return;
            target.Text = text;
            if (announce) Announce(target);
        }
        private static void Announce(TextBlock target)
        {
            if (!AutomationPeer.ListenerExists(AutomationEvents.LiveRegionChanged)) return;
            var peer = FrameworkElementAutomationPeer.FromElement(target) ?? FrameworkElementAutomationPeer.CreatePeerForElement(target);
            if (peer != null) peer.RaiseAutomationEvent(AutomationEvents.LiveRegionChanged);
        }
        private StackPanel Card(string heading, string description)
        {
            var panel = new StackPanel();
            var title = Label(heading, 23);
            AutomationProperties.SetHeadingLevel(title, AutomationHeadingLevel.Level2);
            panel.Children.Add(title);
            if (!string.IsNullOrEmpty(description))
            {
                var subtitle = Label(description);
                subtitle.Foreground = Brush(177, 197, 208);
                panel.Children.Add(subtitle);
            }
            PageContent.Children.Add(new Border { Background = Brush(26, 45, 56), CornerRadius = new CornerRadius(12), Padding = new Thickness(22), Margin = new Thickness(0, 0, 0, 18), Child = panel });
            return panel;
        }
    }
}
