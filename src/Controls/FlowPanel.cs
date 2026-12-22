using System.Linq;
using GuitarCoach.Core;
using Windows.Foundation;
using Windows.UI.Xaml.Controls;

namespace GuitarCoach.Controls
{
    public sealed class FlowPanel : Panel
    {
        protected override Size MeasureOverride(Size availableSize)
        {
            foreach (var child in Children)
                child.Measure(new Size(availableSize.Width, double.PositiveInfinity));
            var layout = Layout(availableSize.Width);
            return new Size(layout.Width, layout.Height);
        }
        protected override Size ArrangeOverride(Size finalSize)
        {
            var layout = Layout(finalSize.Width);
            for (int i = 0; i < Children.Count; i++)
            {
                var slot = layout.Slots[i];
                Children[i].Arrange(new Rect(slot.X, slot.Y, slot.Width, slot.Height));
            }
            return finalSize;
        }
        private FlowLayout Layout(double width)
        {
            return FlowLayout.Create(width, Children.Select(child => new FlowSize(child.DesiredSize.Width, child.DesiredSize.Height)));
        }
    }
}
