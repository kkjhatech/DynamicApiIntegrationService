using System;
using System.ComponentModel;
using System.Configuration.Install;
using System.ServiceProcess;

namespace DynamicApiIntegrationService
{
    [RunInstaller(true)]
    public partial class ProjectInstaller : Installer
    {
        private ServiceProcessInstaller _serviceProcessInstaller;
        private ServiceInstaller _serviceInstaller;

        public ProjectInstaller()
        {
            InitializeComponent();
        }

        private void InitializeComponent()
        {
            _serviceProcessInstaller = new ServiceProcessInstaller
            {
                Account = ServiceAccount.LocalSystem
            };

            _serviceInstaller = new ServiceInstaller
            {
                ServiceName = "DynamicApiIntegrationService",
                DisplayName = "Dynamic API Integration Service",
                Description = "Windows Service that dynamically integrates with multiple third-party APIs. " +
                              "Configuration is database-driven for zero-code changes when adding new APIs.",
                StartType = ServiceStartMode.Automatic,
                DelayedAutoStart = true
            };

            Installers.AddRange(new Installer[]
            {
                _serviceProcessInstaller,
                _serviceInstaller
            });
        }
    }
}
