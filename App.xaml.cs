using Microsoft.Maui.Controls;
using Ex_labs.Views;

namespace Ex_labs
{
  public partial class App : Application
  {
        private readonly IServiceProvider _services;

        public App(IServiceProvider services)
        {
            _services = services;
            InitializeComponent();
        }

        protected override Window CreateWindow(IActivationState? activationState)
        {
            var startPage = _services.GetRequiredService<LoginPage>();
            return new Window(new NavigationPage(startPage));
        }
    }
}
