using TravelApp.ViewModels;

namespace TravelApp.Views;

/// <summary>TEMPORARY (AMap full-capability test branch).</summary>
public partial class AMapFeatureTestPage : ContentPage
{
    public AMapFeatureTestPage(AMapFeatureTestViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
    }
}
