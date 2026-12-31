using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Windows.Input;
using GalaSoft.MvvmLight.Command;
using LearningWPF.Data.Services;
using LearningWPF.Infrastructure;
using LearningWPF.Models.DBData;
using LearningWPF.ViewModels.ViewModelBase;

namespace LearningWPF.ViewModels
{
    internal class WinWindowViewModel : ViewModel
    {
        private static readonly Dictionary<int, double> PercentageOfMovesSpentToUpLevel = new()
        {
            [1] = 0.9,
            [2] = 0.85,
            [3] = 0.8,
            [4] = 0.75,
            [5] = 0.7,
            [6] = 0.6,
            [7] = 0.5,
            [8] = 0.35,
            [9] = 0.2,
        };

        private readonly IRecordsService _recordsService;
        private readonly int _mapVariant;
        private readonly int _score;
        private readonly int _startMovesOnMap;
        private string _textToUser = string.Empty;
        private bool _isLevelUp;

        public ICommand UpdateRecordDbCommand { get; }

        public string ButtonContext => "Записать рекорд";

        public string TextToUser
        {
            get => _textToUser;
            private set => Set(ref _textToUser, value);
        }

        public WinWindowViewModel()
        {
            _recordsService = AppServices.RecordsService;
            UpdateRecordDbCommand = new RelayCommand(() => { });
        }

        public WinWindowViewModel(int mapVariant, int score, int startMovesOnMap)
            : this(AppServices.RecordsService, mapVariant, score, startMovesOnMap)
        {
        }

        public WinWindowViewModel(
            IRecordsService recordsService,
            int mapVariant,
            int score,
            int startMovesOnMap)
        {
            _recordsService = recordsService;
            _mapVariant = mapVariant;
            _score = score;
            _startMovesOnMap = startMovesOnMap;
            UpdateRecordDbCommand = new RelayCommand(async () => await AddRecordToDbAsync());
            FormMessageToPlayer();
        }

        private async Task AddRecordToDbAsync()
        {
            try
            {
                var result = await _recordsService.SaveRecordAsync(
                    accountId: CurrentUser.Account.ID,
                    mapNumber: _mapVariant,
                    score: _score,
                    levelUp: _isLevelUp,
                    scoreDateUtc: DateTime.UtcNow);

                CurrentUser.Account.UpdateLevel(result.UpdatedAccountLevel);
                new SwitchToMenuWindowCommand().Execute(null);
            }
            catch (Exception ex)
            {
                new ShowMessageBoxCommand().Execute($"Не удалось сохранить рекорд: {ex.Message}");
            }
        }

        private void FormMessageToPlayer()
        {
            var percentageOfMovesSpent = (double)_score / _startMovesOnMap;
            var userLevel = CurrentUser.Account.Level;

            if (!PercentageOfMovesSpentToUpLevel.TryGetValue(userLevel, out var maxAllowedRatio))
            {
                _isLevelUp = false;
                TextToUser =
                    $"Вы победили за {_score} ходов! Вы уже достигли максимального {userLevel} уровня. " +
                    $"Нажмите 'Записать рекорд', чтобы сохранить результат в базе.";
                return;
            }

            _isLevelUp = percentageOfMovesSpent <= maxAllowedRatio;

            if (_isLevelUp)
            {
                TextToUser =
                    $"Вы победили за {_score} ходов и повысили свой уровень до {userLevel + 1}. " +
                    $"Нажмите 'Записать рекорд', чтобы обновить информацию в базе.";
            }
            else
            {
                TextToUser =
                    $"Вы победили за {_score} ходов. Чтобы повысить уровень аккаунта, необходимо закончить игру, " +
                    $"используя не более {maxAllowedRatio * 100:F0}% ходов. " +
                    $"Нажмите 'Записать рекорд', чтобы обновить информацию в базе.";
            }
        }
    }
}
