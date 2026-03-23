using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;
using System.Web;
using Microsoft.AspNet.Identity;
using Microsoft.AspNet.Identity.EntityFramework;
using Microsoft.AspNet.Identity.Owin;
using Microsoft.Owin;
using Microsoft.Owin.Security;
using OnlineStore.Models;

namespace OnlineStore
{
    public class EmailService : IIdentityMessageService
    {
        public Task SendAsync(IdentityMessage message)
        {
            // Plug in your email service here to send an email.
            return Task.FromResult(0);
        }
    }

    public class SmsService : IIdentityMessageService
    {
        public Task SendAsync(IdentityMessage message)
        {
            // Plug in your SMS service here to send a text message.
            return Task.FromResult(0);
        }
    }

    // Configure the application user manager used in this application. UserManager is defined in ASP.NET Identity and is used by the application.
    public class ApplicationUserManager : UserManager<ApplicationUser>
    {
        public ApplicationUserManager(IUserStore<ApplicationUser> store)
            : base(store)
        {
        }

        public static ApplicationUserManager Create(IdentityFactoryOptions<ApplicationUserManager> options, IOwinContext context)
        {
            var manager = new ApplicationUserManager(new UserStore<ApplicationUser>(context.Get<ApplicationDbContext>()));
            // Configure validation logic for usernames
            manager.UserValidator = new UserValidator<ApplicationUser>(manager)
            {
                AllowOnlyAlphanumericUserNames = false,
                RequireUniqueEmail = true
            };

            // Configure validation logic for passwords
            manager.PasswordValidator = new PasswordValidator
            {
                RequiredLength = 6,
                RequireNonLetterOrDigit = false,
                RequireDigit = true,
                RequireLowercase = true,
                RequireUppercase = true,
            };

            // Configure user lockout defaults
            manager.UserLockoutEnabledByDefault = true;
            manager.DefaultAccountLockoutTimeSpan = TimeSpan.FromMinutes(5);
            manager.MaxFailedAccessAttemptsBeforeLockout = 5;

            // Register two factor authentication providers. This application uses Phone and Emails as a step of receiving a code for verifying the user
            // You can write your own provider and plug it in here.
            manager.RegisterTwoFactorProvider("Phone Code", new PhoneNumberTokenProvider<ApplicationUser>
            {
                MessageFormat = "Your security code is {0}"
            });
            manager.RegisterTwoFactorProvider("Email Code", new EmailTokenProvider<ApplicationUser>
            {
                Subject = "Security Code",
                BodyFormat = "Your security code is {0}"
            });
            manager.EmailService = new EmailService();
            manager.SmsService = new SmsService();
            var dataProtectionProvider = options.DataProtectionProvider;
            if (dataProtectionProvider != null)
            {
                manager.UserTokenProvider =
                    new DataProtectorTokenProvider<ApplicationUser>(dataProtectionProvider.Create("ASP.NET Identity"));
            }
            return manager;
        }
    }

    // Configure the application sign-in manager which is used in this application.
    public class ApplicationSignInManager : SignInManager<ApplicationUser, string>
    {
        public ApplicationSignInManager(ApplicationUserManager userManager, IAuthenticationManager authenticationManager)
            : base(userManager, authenticationManager)
        {
        }

        public override Task<ClaimsIdentity> CreateUserIdentityAsync(ApplicationUser user)
        {
            return user.GenerateUserIdentityAsync((ApplicationUserManager)UserManager);
        }

        public static ApplicationSignInManager Create(IdentityFactoryOptions<ApplicationSignInManager> options, IOwinContext context)
        {
            return new ApplicationSignInManager(context.GetUserManager<ApplicationUserManager>(), context.Authentication);
        }
    }

    // Database Initializer to Seed Admin User
    public class ApplicationDbInitializer : CreateDatabaseIfNotExists<ApplicationDbContext>
    {
        protected override void Seed(ApplicationDbContext context)
        {
            // Create Role Manager
            var roleManager = new RoleManager<IdentityRole>(new RoleStore<IdentityRole>(context));

            // Create Admin Role if it doesn't exist
            if (!roleManager.RoleExists("Admin"))
            {
                var role = new IdentityRole("Admin");
                roleManager.Create(role);
            }

            // Create User Manager
            var userManager = new UserManager<ApplicationUser>(new UserStore<ApplicationUser>(context));

            // Create Admin User
            var adminEmail = "admin@vusi.com";
            var adminPassword = "Vusi123@";

            var adminUser = userManager.FindByEmail(adminEmail);

            if (adminUser == null)
            {
                adminUser = new ApplicationUser
                {
                    UserName = adminEmail,
                    Email = adminEmail,
                    FullName = "System Administrator",
                    DateOfBirth = new DateTime(1980, 1, 1),
                    SecurityQuestion1 = "What is your favorite color?",
                    SecurityAnswer1 = "Blue",
                    SecurityQuestion2 = "What city were you born in?",
                    SecurityAnswer2 = "Johannesburg"
                };

                var result = userManager.Create(adminUser, adminPassword);

                if (result.Succeeded)
                {
                    // Add user to Admin role
                    userManager.AddToRole(adminUser.Id, "Admin");
                }
            }

            // Seed products if none exist
            if (!context.Products.Any())
            {
                context.Products.AddRange(new[]
                {
                    new Product
                    {
                        Model = "iPhone 8",
                        Storage = "64GB",
                        Color = "Black",
                        Price = 2799,
                        InStock = true,
                        Quantity = 10,
                        Description = "iPhone 8 64GB in excellent condition. Includes original box and charger.",
                        Condition = "Pre-owned - Excellent"
                    },
                    new Product
                    {
                        Model = "iPhone 8",
                        Storage = "64GB",
                        Color = "Silver",
                        Price = 2799,
                        InStock = true,
                        Quantity = 8,
                        Description = "iPhone 8 64GB in excellent condition. Includes original box and charger.",
                        Condition = "Pre-owned - Excellent"
                    },
                    new Product
                    {
                        Model = "iPhone XR",
                        Storage = "64GB",
                        Color = "Black",
                        Price = 3699,
                        InStock = true,
                        Quantity = 15,
                        Description = "iPhone XR 64GB with Face ID. Excellent battery health.",
                        Condition = "Pre-owned - Excellent"
                    },
                    new Product
                    {
                        Model = "iPhone XR",
                        Storage = "64GB",
                        Color = "White",
                        Price = 3699,
                        InStock = true,
                        Quantity = 12,
                        Description = "iPhone XR 64GB with Face ID. Excellent battery health.",
                        Condition = "Pre-owned - Excellent"
                    },
                    new Product
                    {
                        Model = "iPhone XR",
                        Storage = "128GB",
                        Color = "White",
                        Price = 4299,
                        InStock = true,
                        Quantity = 12,
                        Description = "iPhone XR 128GB with Face ID. Excellent battery health.",
                        Condition = "Pre-owned - Excellent"
                    },
                    new Product
                    {
                        Model = "iPhone XS",
                        Storage = "64GB",
                        Color = "Gold",
                        Price = 4199,
                        InStock = true,
                        Quantity = 7,
                        Description = "iPhone XS 64GB with OLED display. Premium condition.",
                        Condition = "Pre-owned - Premium"
                    },
                    new Product
                    {
                        Model = "iPhone XS",
                        Storage = "64GB",
                        Color = "Space Gray",
                        Price = 4199,
                        InStock = true,
                        Quantity = 5,
                        Description = "iPhone XS 64GB with OLED display. Premium condition.",
                        Condition = "Pre-owned - Premium"
                    }
                });

                context.SaveChanges();
            }

            base.Seed(context);
        }
    }
}