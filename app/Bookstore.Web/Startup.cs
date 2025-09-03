using Microsoft.Owin;
using Owin;
using System;
using System.IO;
using System.Collections.Generic;
using Autofac;
using Autofac.Integration.Owin;
using Amazon.SimpleSystemsManagement;
using Amazon.SimpleSystemsManagement.Model;
using Microsoft.Owin.Security.OpenIdConnect;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;
using NLog;
using NLog.Config;
using NLog.Targets;

[assembly: OwinStartup(typeof(Bookstore.Web.Startup))]

namespace Bookstore.Web
{
    public class Startup
    {
        public void Configuration(IAppBuilder app)
        {
            LoggingSetup.ConfigureLogging();

            ConfigurationSetup.ConfigureConfiguration();

            DependencyInjectionSetup.ConfigureDependencyInjection(app);

            AuthenticationConfig.ConfigureAuthentication(app);
        }
    }

    public static class LoggingSetup
    {
        public static void ConfigureLogging()
        {
            try
            {
                var config = new LoggingConfiguration();

                // Create console target for local debugging
                var consoleTarget = new ConsoleTarget("console");
                config.AddTarget(consoleTarget);

                // Set up rules
                config.LoggingRules.Add(new LoggingRule("*", LogLevel.Debug, consoleTarget));

                // Apply config
                LogManager.Configuration = config;

                LogManager.GetCurrentClassLogger().Info("Logging initialized");

// Note: AWS CloudWatch logging can be added here using AWS.Logger.NLog
                // This simplified version uses just the console target to avoid reference issues
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Failed to configure logging: {ex.Message}");
            }
        }
    }

    public static class ConfigurationSetup
    {
        public static Dictionary<string, string> Configuration { get; private set; } = new Dictionary<string, string>();

        public static void ConfigureConfiguration()
        {
            try
            {
                // Load configuration from appsettings.json if exists
                var configPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "appsettings.json");
                if (File.Exists(configPath))
                {
                    // Simple implementation - in a real app you might use IConfiguration
                    Console.WriteLine("Loading configuration from appsettings.json");
                }

                // Load configuration from AWS Parameter Store
using (var ssmClient = new AmazonSimpleSystemsManagementClient())
                {
                    var request = new GetParametersByPathRequest
                    {
                        Path = "/Bookstore/Web/",
                        Recursive = true,
                        WithDecryption = true
                    };

                    var response = ssmClient.GetParametersByPathAsync(request).Result;
                    foreach (var param in response.Parameters)
                    {
                        var key = param.Name.Replace("/Bookstore/Web/", "");
                        Configuration[key] = param.Value;
                    }
                }

                Console.WriteLine("Configuration loaded successfully");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Failed to configure application settings: {ex.Message}");
            }
        }
    }

    public static class DependencyInjectionSetup
    {
        public static void ConfigureDependencyInjection(IAppBuilder app)
        {
            try
            {
                // Create and configure Autofac container
                var builder = new ContainerBuilder();

                // Register services
                // builder.RegisterType<SomeService>().As<ISomeService>();

                // Build container
                var container = builder.Build();

                // Set the dependency resolver
                app.UseAutofacMiddleware(container);

                Console.WriteLine("Dependency injection configured successfully");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Failed to configure dependency injection: {ex.Message}");
            }
        }
    }

    public static class AuthenticationConfig
    {
        public static void ConfigureAuthentication(IAppBuilder app)
        {
            try
            {
                // Configure authentication
                app.UseOpenIdConnectAuthentication(new OpenIdConnectAuthenticationOptions
                {
                    ClientId = ConfigurationSetup.Configuration.TryGetValue("Auth:ClientId", out var clientId)
                        ? clientId : "default-client-id",
                    Authority = ConfigurationSetup.Configuration.TryGetValue("Auth:Authority", out var authority)
                        ? authority : "https://login.microsoftonline.com/common",
                    ResponseType = OpenIdConnectResponseType.CodeIdToken,
                    Scope = "openid profile email",
                    TokenValidationParameters = new Microsoft.IdentityModel.Tokens.TokenValidationParameters
                    {
                        ValidateIssuer = true
                    },
                    Notifications = new OpenIdConnectAuthenticationNotifications
                    {
                        AuthenticationFailed = context =>
                        {
                            context.HandleResponse();
                            context.Response.Redirect("/Error?message=" + context.Exception.Message);
                            return System.Threading.Tasks.Task.CompletedTask;
                        }
                    }
                });

                Console.WriteLine("Authentication configured successfully");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Failed to configure authentication: {ex.Message}");
            }
        }
    }
}