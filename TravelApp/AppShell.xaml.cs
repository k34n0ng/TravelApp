namespace TravelApp
{
    public partial class AppShell : Shell
    {
        public AppShell()
        {
            InitializeComponent();

            // TEMPORARY (AMap full-capability test branch): opened from Live Map Search.
            Routing.RegisterRoute(nameof(Views.AMapFeatureTestPage), typeof(Views.AMapFeatureTestPage));
        }
    }
}
