namespace WebApplication1.Services
{
    public static class VnTime
    {
        public static DateTime Now => DateTime.UtcNow.AddHours(7);
        public static DateTime Today => Now.Date;
    }
}
