using System;
using System.Collections.Generic;

namespace GuitarCoach.Core
{
    public sealed class PageHistory
    {
        private readonly List<string> pages = new List<string>();
        private int index = -1;
        public string Current { get { return index < 0 ? null : pages[index]; } }
        public bool CanGoBack { get { return index > 0; } }
        public bool CanGoForward { get { return index >= 0 && index < pages.Count - 1; } }
        public void Visit(string page)
        {
            if (string.IsNullOrWhiteSpace(page)) throw new ArgumentException("A page is required.", nameof(page));
            if (page == Current) return;
            pages.RemoveRange(index + 1, pages.Count - index - 1);
            pages.Add(page); index++;
        }
        public bool Back()
        {
            if (!CanGoBack) return false;
            index--; return true;
        }
        public bool Forward()
        {
            if (!CanGoForward) return false;
            index++; return true;
        }
    }
}
