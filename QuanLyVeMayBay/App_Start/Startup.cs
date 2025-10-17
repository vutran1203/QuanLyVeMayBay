// File: App_Start/Startup.cs
using Owin;
using Microsoft.Owin;

[assembly: OwinStartup(typeof(QuanLyVeMayBay.Startup))]
namespace QuanLyVeMayBay
{
    public class Startup
    {
        public void Configuration(IAppBuilder app)
        {
            // Bật CORS cho phép các domain khác (hoặc ứng dụng di động) kết nối
            app.UseCors(Microsoft.Owin.Cors.CorsOptions.AllowAll);

            // BẬT SIGNALR VÀ MAP HUB
            app.MapSignalR();
        }
    }
}