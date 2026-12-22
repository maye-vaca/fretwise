using System;
using System.Collections.Generic;

namespace GuitarCoach.Core
{
    public struct FlowSize
    {
        public double Width, Height;
        public FlowSize(double width, double height) { Width = width; Height = height; }
    }
    public struct FlowSlot
    {
        public double X, Y, Width, Height;
    }
    public sealed class FlowLayout
    {
        public FlowSlot[] Slots;
        public double Width, Height;
        public static FlowLayout Create(double availableWidth, IEnumerable<FlowSize> children)
        {
            double x = 0, y = 0, rowHeight = 0, extentWidth = 0;
            var slots = new List<FlowSlot>();
            foreach (var size in children)
            {
                if (x > 0 && x + size.Width > availableWidth)
                {
                    x = 0; y += rowHeight; rowHeight = 0;
                }
                slots.Add(new FlowSlot { X = x, Y = y, Width = size.Width, Height = size.Height });
                x += size.Width; rowHeight = Math.Max(rowHeight, size.Height);
                extentWidth = Math.Max(extentWidth, x);
            }
            return new FlowLayout { Slots = slots.ToArray(), Width = extentWidth, Height = y + rowHeight };
        }
    }
}
