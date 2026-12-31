using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Input;
using GalaSoft.MvvmLight.Command;
using LearningWPF.Data.Models;
using LearningWPF.Data.Services;
using LearningWPF.Infrastructure;
using LearningWPF.Models;
using LearningWPF.Models.DBData;
using LearningWPF.ViewModels.ViewModelBase;

namespace LearningWPF.ViewModels
{
    internal class RecordsWindowViewModel : ViewModel
    {
        private static readonly Dictionary<string, RecordFilterScope> FilterMap = new()
        {
            ["Показывать рекорды только этого аккаунта"] = RecordFilterScope.CurrentAccount,
            ["Показывать все ваши рекорды"] = RecordFilterScope.AllUserAccounts,
            ["Показывать рекорды других пользователей"] = RecordFilterScope.Global
        };

        private readonly IRecordsService _recordsService;

        public ObservableCollection<string> Filters { get; } = new(FilterMap.Keys);

        private string _title = "Нажмите кнопку и здесь будут рекорды";
        private string _chosenFilter;

        public string Title
        {
            get => _title;
            set => Set(ref _title, value);
        }

        public string ChosenFilter
        {
            get => _chosenFilter;
            set => Set(ref _chosenFilter, value);
        }

        public ICommand ShowRecordsCommand { get; }

        public RecordsWindowViewModel() : this(AppServices.RecordsService)
        {
        }

        public RecordsWindowViewModel(IRecordsService recordsService)
        {
            _recordsService = recordsService;
            _chosenFilter = Filters[0];
            ShowRecordsCommand =
                new RelayCommand<string>(async mapParam =>
                {
                    if (int.TryParse(mapParam, out var mapId))
                        await ShowRecordsAsync(mapId);
                });
        }

        private async Task ShowRecordsAsync(int mapId)
        {
            Title = "Подождите, рекорды загружаются...";

            try
            {
                var scope = FilterMap.TryGetValue(ChosenFilter, out var parsed)
                    ? parsed
                    : RecordFilterScope.Global;

                var records = await _recordsService.GetTopRecordsAsync(
                    mapNumber: mapId,
                    scope: scope,
                    userId: CurrentUser.UserID,
                    accountId: CurrentUser.Account?.ID);

                if (records.Count == 0)
                {
                    Title = "Рекордов для выбранной карты и фильтра пока нет.";
                    return;
                }

                Title = string.Join(
                    Environment.NewLine,
                    records.Select(dto => UserData.FromDto(dto).ToString()));
            }
            catch (Exception ex)
            {
                Title = $"Ошибка загрузки рекордов: {ex.Message}";
            }
        }
    }
}
