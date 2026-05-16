namespace Utils
{
    public static class BlurToggle
    {
        private static int _refCount;
        public static bool IsOn => _refCount > 0;

        public static void SetBlur(bool active)
        {
            _refCount += active ? 1 : -1;
            if (_refCount < 0) _refCount = 0;
        }
    }
}