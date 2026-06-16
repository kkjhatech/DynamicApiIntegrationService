using System;
using System.Configuration;
using System.ServiceProcess;

namespace DynamicApiIntegrationService
{
    internal static class Program
    {
        private static void Main()
        {
            var runAsConsole = string.Equals(
                ConfigurationManager.AppSettings["RunAsConsole"],
                "true",
                StringComparison.OrdinalIgnoreCase);

            if (runAsConsole || Environment.UserInteractive)
            {
                RunAsConsole();
            }
            else
            {
                RunAsService();
            }
        }

        private static void RunAsService()
        {
            ServiceBase[] servicesToRun = new ServiceBase[]
            {
                new DynamicApiIntegrationService()
            };
            ServiceBase.Run(servicesToRun);
        }

        private static void RunAsConsole()
        {
            Console.WriteLine("=== Dynamic API Integration Service (Console Mode) ===");
            Console.WriteLine("Press Ctrl+C to stop.\n");

            using (var service = new DynamicApiIntegrationService())
            {
                var exitEvent = new System.Threading.ManualResetEvent(false);
                Console.CancelKeyPress += (sender, e) =>
                {
                    e.Cancel = true;
                    exitEvent.Set();
                };

                service.StartService(new string[] { });

                exitEvent.WaitOne();

                service.StopService();
            }

            Console.WriteLine("\nService stopped. Press any key to exit...");
            Console.ReadKey();
        }
    }
}
