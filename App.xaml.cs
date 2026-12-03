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
            // Cambia a LoginPage o DoctorsPage si quieres probar otro inicio
            var startPage = _services.GetRequiredService<PatientPage>();
            return new Window(new NavigationPage(startPage));
        }
    }
}
