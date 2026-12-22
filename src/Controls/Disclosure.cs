using Windows.UI.Xaml;
using Windows.UI.Xaml.Automation;
using Windows.UI.Xaml.Automation.Peers;
using Windows.UI.Xaml.Automation.Provider;
using Windows.UI.Xaml.Controls;
using Windows.UI.Xaml.Controls.Primitives;

namespace GuitarCoach.Controls
{
    public sealed class Disclosure : UserControl
    {
        public Disclosure(string heading, UIElement details, string context)
        {
            var header = new DisclosureButton(heading)
            {
                HorizontalAlignment = HorizontalAlignment.Left,
                HorizontalContentAlignment = HorizontalAlignment.Left,
                MinHeight = 44,
                Padding = new Thickness(12, 8, 12, 8),
                Margin = new Thickness(0, 0, 0, 8)
            };
            AutomationProperties.SetName(header, heading + ": " + context);
            var body = new Border
            {
                Child = details, Visibility = Visibility.Collapsed,
                Padding = new Thickness(12, 4, 0, 12),
                MaxWidth = 720, HorizontalAlignment = HorizontalAlignment.Left
            };
            header.Checked += (s, e) => body.Visibility = Visibility.Visible;
            header.Unchecked += (s, e) => body.Visibility = Visibility.Collapsed;
            var panel = new StackPanel();
            panel.Children.Add(header); panel.Children.Add(body);
            Content = panel;
        }
    }

    public sealed class DisclosureButton : ToggleButton
    {
        private readonly string heading;
        public DisclosureButton(string heading)
        {
            this.heading = heading;
            UpdateLabel();
            Checked += (s, e) => Changed(true);
            Unchecked += (s, e) => Changed(false);
        }
        private void UpdateLabel()
        {
            Content = new TextBlock
            {
                Text = (IsChecked == true ? "Hide " : "Show ") + heading,
                TextWrapping = TextWrapping.Wrap
            };
        }
        private void Changed(bool expanded)
        {
            UpdateLabel();
            var peer = FrameworkElementAutomationPeer.FromElement(this) as DisclosureButtonPeer;
            if (peer != null) peer.RaiseExpandedChanged(expanded);
        }
        protected override AutomationPeer OnCreateAutomationPeer() { return new DisclosureButtonPeer(this); }
    }

    public sealed class DisclosureButtonPeer : ToggleButtonAutomationPeer, IExpandCollapseProvider
    {
        private readonly DisclosureButton button;
        public DisclosureButtonPeer(DisclosureButton button) : base(button) { this.button = button; }
        protected override object GetPatternCore(PatternInterface pattern)
        {
            if (pattern == PatternInterface.Toggle) return null;
            return pattern == PatternInterface.ExpandCollapse ? this : base.GetPatternCore(pattern);
        }
        public ExpandCollapseState ExpandCollapseState
        {
            get { return button.IsChecked == true ? ExpandCollapseState.Expanded : ExpandCollapseState.Collapsed; }
        }
        public void Expand()
        {
            if (!IsEnabled()) throw new ElementNotEnabledException();
            button.IsChecked = true;
        }
        public void Collapse()
        {
            if (!IsEnabled()) throw new ElementNotEnabledException();
            button.IsChecked = false;
        }
        public void RaiseExpandedChanged(bool expanded)
        {
            RaisePropertyChangedEvent(ExpandCollapsePatternIdentifiers.ExpandCollapseStateProperty,
                expanded ? ExpandCollapseState.Collapsed : ExpandCollapseState.Expanded,
                expanded ? ExpandCollapseState.Expanded : ExpandCollapseState.Collapsed);
        }
    }
}
