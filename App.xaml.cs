using Microsoft.Maui.Controls;
using Ex_labs.Views;

namespace Ex_labs
{
  public partial class App : Application
  {
    public App()
    {
      InitializeComponent();

            //LoginPage();
            //DoctorsPage();
            //Appointments_Doctor();
            //PatientPage():
            MainPage = new NavigationPage(new PatientPage());
        }
  }
}
