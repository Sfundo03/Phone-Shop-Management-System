using Microsoft.Owin;
using Owin;
using OnlineStore.Models;
using System.Data.Entity;

[assembly: OwinStartupAttribute(typeof(OnlineStore.Startup))]
namespace OnlineStore
{
    public partial class Startup
    {
        public void Configuration(IAppBuilder app)
        {
            ConfigureAuth(app);

            // Initialize database and seed admin user
            Database.SetInitializer(new ApplicationDbInitializer());

            using (var context = new ApplicationDbContext())
            {
                context.Database.Initialize(true);
            }
        }
    }
}