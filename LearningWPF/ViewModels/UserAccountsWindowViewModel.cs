using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Windows.Input;
using GalaSoft.MvvmLight.Command;
using LearningWPF.Data.Models;
using LearningWPF.Data.Services;
using LearningWPF.Infrastructure;
using LearningWPF.Models.DBData;
using LearningWPF.ViewModels.ViewModelBase;

namespace LearningWPF.ViewModels
{
    internal class UserAccountsWindowViewModel : ViewModel
    {
        public ObservableCollection<UserAccount> Accounts { get; } = new();

        private bool _isCreatingAccountMode;
        private bool _isAnyAccountAvailable;
        private string _nickName = string.Empty;
        private UserAccount? _chosenAccount;
        private readonly IAuthService _authService;

        public UserAccount? ChosenAccount
        {
            get => _chosenAccount;
            set => Set(ref _chosenAccount, value);
        }

        public bool IsCreatingAccountMode
        {
            get => _isCreatingAccountMode;
            set => Set(ref _isCreatingAccountMode, value);
        }

        public bool IsAnyAccountAvailable
        {
            get => _isAnyAccountAvailable;
            set => Set(ref _isAnyAccountAvailable, value);
        }

        public string NickName
        {
            get => _nickName;
            set => Set(ref _nickName, value);
        }

        public ICommand ConfirmChosenAccountCommand { get; }
        public ICommand CreateNewAccountCommand { get; }
        public ICommand BackToAccountsCommand { get; }
        public ICommand ConfirmNewAccountCommand { get; }
        public ICommand SwitchToMenuScreenCommand { get; }

        public UserAccountsWindowViewModel(
            IAuthService authService,
            IReadOnlyList<GameAccountDto> existingAccounts)
        {
            _authService = authService;

            foreach (var dto in existingAccounts)
            {
                Accounts.Add(new UserAccount(dto.Id, dto.NickName, dto.Level));
            }

            if (Accounts.Any())
            {
                ChosenAccount = Accounts[0];
                IsAnyAccountAvailable = true;
            }

            ConfirmChosenAccountCommand = new RelayCommand(() =>
            {
                if (!IsAnyAccountAvailable || ChosenAccount is null) return;
                ChosenAccount.Register();
                new SwitchToMenuWindowCommand().Execute(null);
            });

            CreateNewAccountCommand = new RelayCommand(() => IsCreatingAccountMode = true);
            BackToAccountsCommand = new RelayCommand(() => IsCreatingAccountMode = false);

            ConfirmNewAccountCommand = new RelayCommand(async () =>
            {
                try
                {
                    var created = await _authService.CreateAccountAsync(CurrentUser.UserID, NickName);
                    new UserAccount(created.Id, created.NickName, created.Level).Register();
                    new SwitchToMenuWindowCommand().Execute(null);
                }
                catch (Exception e)
                {
                    new ShowMessageBoxCommand().Execute(e.Message);
                }
            });

            SwitchToMenuScreenCommand = new RelayCommand(() =>
            {
                if (IsCreatingAccountMode)
                    ConfirmNewAccountCommand.Execute(null);
                else
                    ConfirmChosenAccountCommand.Execute(null);
            });
        }

        public UserAccountsWindowViewModel() : this(AppServices.AuthService, Array.Empty<GameAccountDto>())
        {
        }
    }
}
