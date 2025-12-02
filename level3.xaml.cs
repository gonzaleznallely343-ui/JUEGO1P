using System.Windows.Input;

namespace JUEGO1P;

public partial class level3 : ContentPage
{
    public ICommand GoCommand { get; }

    public level3()
    {
        InitializeComponent();
        GoCommand = new Command<LevelModel>(OnStart);
        BindingContext = this;
    }

    private async void OnStart(LevelModel level)
    {
        Type pageType = Type.GetType($"JUEGO1P.{level.TargetPage}");
        if (pageType != null)
        {
            Page page = (Page)Activator.CreateInstance(pageType);
            await Navigation.PushAsync(page);
        }
    }
}