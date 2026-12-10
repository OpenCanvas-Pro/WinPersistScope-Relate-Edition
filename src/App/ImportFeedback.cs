using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;
namespace RelatePreview;
public partial class MainWindow
{
    bool importing;
    void SetImportFeedback(bool active)
    {
        importing=active;
        ImportProgress.Visibility=active?Visibility.Visible:Visibility.Collapsed;
        ImportButton.Content=active?"Importing…":"Import and Build Graph";
        ImportSpinnerRotation.BeginAnimation(RotateTransform.AngleProperty,null);
        ImportSpinnerRotation.Angle=0;
        if(active&&SystemParameters.ClientAreaAnimation)
            ImportSpinnerRotation.BeginAnimation(RotateTransform.AngleProperty,
                new DoubleAnimation(0,360,TimeSpan.FromMilliseconds(850)){RepeatBehavior=RepeatBehavior.Forever});
        Availability();
    }
    async Task Import()
    {
        if(importing||busy)throw new InvalidOperationException("Another operation is running.");
        if(blocked)throw new InvalidOperationException("Session blocked: stop not confirmed.");
        if(offlineGraphPreview)throw new InvalidOperationException("Offline graph interaction preview: bridge and model operations are disabled.");
        SetImportFeedback(true);
        try
        {
            // Allow WPF to paint the busy state before local validation/process startup.
            // No artificial loading delay and no fabricated percentage.
            await Dispatcher.Yield(DispatcherPriority.Background);
            await ImportCore();
        }
        finally {SetImportFeedback(false);}
    }
}