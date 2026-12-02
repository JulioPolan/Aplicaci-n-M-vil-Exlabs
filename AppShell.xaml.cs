namespace Ex_labs
{
  public partial class AppShell : Shell
  {
    public AppShell()
    {
      InitializeComponent();
      Routing.RegisterRoute("doctors", typeof(Views.DoctorsPage));
    }
  }
}
