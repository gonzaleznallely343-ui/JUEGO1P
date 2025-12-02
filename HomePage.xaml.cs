namespace JUEGO1P;

public partial class HomePage : ContentPage
{
    public Command<string> GoToLevelsCommand { get; }

    public HomePage()
    {
        InitializeComponent();

        GoToLevelsCommand = new Command<string>(OpenPage);
        BindingContext = this;
    }

  
    private async void OpenPage(string pageName)
    {
        Page? page = pageName switch
        {
            "LevelsPage" => new LevelsPage(),
            "NumerosPage" => new Level2(),
            "MedidasPage" => new level3(),
            "SustracPage" => new juego4n1(),
            _ => null
        };

        if (page != null)
            await Navigation.PushAsync(page);
    }
}
