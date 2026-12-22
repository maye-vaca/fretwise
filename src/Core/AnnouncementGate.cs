namespace GuitarCoach.Core
{
    public sealed class AnnouncementGate
    {
        private string lastMessage;
        private double lastTime;
        public void Reset() { lastMessage = null; lastTime = 0; }
        public bool ShouldAnnounce(string message, double milliseconds, double minimumInterval)
        {
            if (message == lastMessage || (lastMessage != null && milliseconds - lastTime < minimumInterval)) return false;
            lastMessage = message; lastTime = milliseconds;
            return true;
        }
    }
}
