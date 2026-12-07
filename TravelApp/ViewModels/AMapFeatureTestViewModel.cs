using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using Microsoft.Maui.Controls;
using TravelApp.Models;
using TravelApp.Services;

namespace TravelApp.ViewModels
{
    /// <summary>
    /// TEMPORARY (AMap full-capability test branch): runs the AMap feature tests and lists the results.
    /// </summary>
    public class AMapFeatureTestViewModel : INotifyPropertyChanged
    {
        private readonly IAMapFeatureTestService _testService;
        private string _status = "Tap Run all to call each AMap search feature once (mainland-China test inputs).";
        private bool _isBusy;

        public AMapFeatureTestViewModel(IAMapFeatureTestService testService)
        {
            _testService = testService;
            RunAllCommand = new Command(async () => await RunAllAsync(), () => !IsBusy);
        }

        public ObservableCollection<AMapFeatureTestResult> Results { get; } = new();

        public Command RunAllCommand { get; }

        public string Status
        {
            get => _status;
            private set
            {
                if (_status == value)
                    return;

                _status = value;
                OnPropertyChanged();
            }
        }

        public bool IsBusy
        {
            get => _isBusy;
            private set
            {
                if (_isBusy == value)
                    return;

                _isBusy = value;
                OnPropertyChanged();
                RunAllCommand.ChangeCanExecute();
            }
        }

        private async Task RunAllAsync()
        {
            IsBusy = true;
            Results.Clear();
            Status = "Running AMap feature tests...";

            try
            {
                // Progress<T> posts each result back to the UI thread as it completes.
                var progress = new Progress<AMapFeatureTestResult>(Results.Add);
                var results = await _testService.RunAllAsync(progress);

                var counts = results
                    .GroupBy(r => r.Outcome)
                    .OrderBy(g => g.Key)
                    .Select(g => $"{g.Key}: {g.Count()}");
                Status = $"Finished {results.Count} test(s). " + string.Join(", ", counts) + ".";
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"AMapFeatureTestViewModel: {ex.GetType().Name}");
                Status = $"Test run stopped: {ex.GetType().Name}.";
            }
            finally
            {
                IsBusy = false;
            }
        }

        public event PropertyChangedEventHandler? PropertyChanged;

        private void OnPropertyChanged([CallerMemberName] string? propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }
}
