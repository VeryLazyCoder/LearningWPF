using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using GalaSoft.MvvmLight.Command;
using LearningWPF.Data.Services;
using LearningWPF.Infrastructure;
using LearningWPF.Models.DBData;
using LearningWPF.ViewModels.ViewModelBase;
using LearningWPF.Views;

namespace LearningWPF.ViewModels
{
    internal class RegisterWindowViewModel : ViewModel
    {
        private readonly IAuthService _authService;
        private string _userName = string.Empty;
        private string _password = string.Empty;
        private string _userLogin = string.Empty;
        private bool _isRegisterMode;
        private bool _isAuthorizationMode;
        private bool _isStartMode = true;

        public string UserName
        {
            get => _userName;
            set => Set(ref _userName, value);
        }

        public string Password
        {
            get => _password;
            set => Set(ref _password, value);
        }

        public string UserLogin
        {
            get => _userLogin;
            set => Set(ref _userLogin, value);
        }

        public bool IsRegisterMode
        {
            get => _isRegisterMode;
            set => Set(ref _isRegisterMode, value);
        }

        public bool IsAuthorizationMode
        {
            get => _isAuthorizationMode;
            set => Set(ref _isAuthorizationMode, value);
        }

        public bool IsStartMode
        {
            get => _isStartMode;
            set => Set(ref _isStartMode, value);
        }

        public ICommand SignInCommand { get; }
        public ICommand SignUpCommand { get; }
        public ICommand ToAuthorizationGridCommand { get; }
        public ICommand ToRegistrationGridCommand { get; }
        public ICommand ToStartGridCommand { get; }
        public ICommand MoveFocusCommand { get; }

        public RegisterWindowViewModel() : this(AppServices.AuthService)
        {
        }

        public RegisterWindowViewModel(IAuthService authService)
        {
            _authService = authService;

            ToRegistrationGridCommand = new RelayCommand(() =>
            {
                IsStartMode = false;
                IsRegisterMode = true;
                if (Application.Current.MainWindow?.FindName("NameBox") is TextBox nameBox)
                    nameBox.Focus();
            });

            ToAuthorizationGridCommand = new RelayCommand(() =>
            {
                IsStartMode = false;
                IsAuthorizationMode = true;
                if (Application.Current.MainWindow?.FindName("LoginBox") is TextBox loginBox)
                    loginBox.Focus();
            });

            ToStartGridCommand = new RelayCommand(() =>
            {
                IsAuthorizationMode = false;
                IsRegisterMode = false;
                IsStartMode = true;
            });

            SignInCommand = new RelayCommand(async () =>
            {
                try
                {
                    var user = await _authService.SignInAsync(UserLogin, Password);
                    CurrentUser.UserID = user.Id;
                    await SwitchToUserAccountsWindowAsync();
                }
                catch (Exception e)
                {
                    new ShowMessageBoxCommand().Execute(e.Message);
                }
            });

            SignUpCommand = new RelayCommand(async () =>
            {
                try
                {
                    var user = await _authService.SignUpAsync(UserName, UserLogin, Password);
                    CurrentUser.UserID = user.Id;
                    new ShowMessageBoxCommand().Execute("Вы успешно зарегистрировались");
                    await SwitchToUserAccountsWindowAsync();
                }
                catch (Exception e)
                {
                    new ShowMessageBoxCommand().Execute(e.Message);
                }
            });

            MoveFocusCommand = new RelayCommand<KeyEventArgsInfo>((e) =>
            {
                if (e is null || e.PressedKey != Key.Enter)
                    return;

                var window = Application.Current.MainWindow;
                if (window is null)
                    return;

                switch (e.Source)
                {
                    case "LoginBox":
                    {
                        if (window.FindName("PasswordBox") is TextBox passwordTextBox)
                            passwordTextBox.Focus();
                        break;
                    }
                    case "PasswordBox":
                        SignInCommand.Execute(null);
                        break;
                    case "RegistrationPasswordBox":
                        SignUpCommand.Execute(null);
                        break;
                    case "NameBox":
                    {
                        if (window.FindName("RegistrationLoginBox") is TextBox nameTextBox)
                            nameTextBox.Focus();
                        break;
                    }
                    case "RegistrationLoginBox":
                    {
                        if (window.FindName("RegistrationPasswordBox") is TextBox passwordTextBox)
                            passwordTextBox.Focus();
                        break;
                    }
                }
            });
        }

        private async System.Threading.Tasks.Task SwitchToUserAccountsWindowAsync()
        {
            var accounts = await _authService.GetAccountsAsync(CurrentUser.UserID);
            var viewModel = new UserAccountsWindowViewModel(_authService, accounts);
            var secondWindow = new UserAccountsWindow
            {
                DataContext = viewModel
            };
            foreach (Window window in Application.Current.Windows)
                if (window.DataContext != viewModel)
                    window.Close();
            secondWindow.Show();
        }
    }
}
