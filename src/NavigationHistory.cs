using System.Collections.Generic;
using GuitarCoach.Core;
using Windows.System;
using Windows.UI.Core;
using Windows.UI.Input;
using Windows.UI.Xaml;
using Windows.UI.Xaml.Controls;

namespace GuitarCoach
{
    public sealed partial class MainPage
    {
        private readonly PageHistory history = new PageHistory();
        private readonly Dictionary<string, double> scrollPositions = new Dictionary<string, double>();
        private bool syncingNavigation;
        private CoreWindow inputWindow;
        private SystemNavigationManager backManager;
        private void AttachNavigationInput()
        {
            if (inputWindow != null) return;
            inputWindow = Window.Current.CoreWindow;
            inputWindow.PointerPressed += MouseNavigation;
            inputWindow.Dispatcher.AcceleratorKeyActivated += KeyboardNavigation;
            backManager = SystemNavigationManager.GetForCurrentView();
            backManager.BackRequested += SystemBackRequested;
        }
        private void DetachNavigationInput()
        {
            if (inputWindow == null) return;
            inputWindow.PointerPressed -= MouseNavigation;
            inputWindow.Dispatcher.AcceleratorKeyActivated -= KeyboardNavigation;
            backManager.BackRequested -= SystemBackRequested;
            inputWindow = null; backManager = null;
        }
        private void MoveHistory(bool forward)
        {
            scrollPositions[currentPage] = PageScroll.VerticalOffset;
            if (forward ? history.Forward() : history.Back()) RenderPage(history.Current, true);
        }
        private void NavigationBackRequested(NavigationView sender, NavigationViewBackRequestedEventArgs args) { MoveHistory(false); }
        private void SystemBackRequested(object sender, BackRequestedEventArgs args)
        {
            args.Handled = true; MoveHistory(false);
        }
        private void MouseNavigation(CoreWindow sender, PointerEventArgs args)
        {
            var kind = args.CurrentPoint.Properties.PointerUpdateKind;
            if (kind == PointerUpdateKind.XButton1Pressed || kind == PointerUpdateKind.XButton2Pressed)
            {
                args.Handled = true; MoveHistory(kind == PointerUpdateKind.XButton2Pressed);
            }
        }
        private void KeyboardNavigation(CoreDispatcher sender, AcceleratorKeyEventArgs args)
        {
            if (args.EventType != CoreAcceleratorKeyEventType.KeyDown && args.EventType != CoreAcceleratorKeyEventType.SystemKeyDown) return;
            bool alt = (inputWindow.GetKeyState(VirtualKey.Menu) & CoreVirtualKeyStates.Down) != 0;
            bool back = args.VirtualKey == VirtualKey.GoBack || alt && args.VirtualKey == VirtualKey.Left;
            bool forward = args.VirtualKey == VirtualKey.GoForward || alt && args.VirtualKey == VirtualKey.Right;
            if (!back && !forward) return;
            args.Handled = true; MoveHistory(forward);
        }
    }
}
