namespace SpaceInvaders.Views.Panels
{
    // Жизненный цикл встроенной панели, выезжающей снизу поверх космоса или меню паузы
    public interface IHostedPanel
    {
        void OnPanelAppearing();
        void OnPanelDisappearing();
        bool OnBackButtonPressed();
    }
}
