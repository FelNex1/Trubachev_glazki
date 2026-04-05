using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Runtime.Remoting.Contexts;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;

namespace Trubachev_glazki
{
    /// <summary>
    /// Логика взаимодействия для AgentsPage.xaml
    /// </summary>
    public partial class AgentsPage : Page
    {
        private List<Agent> selectedAgents = new List<Agent>();
        public AgentsPage()
        {
            InitializeComponent();

            ComboType.SelectedIndex = 0;
            ComboSort.SelectedIndex = 0;

            UpdateAgents();
        }
        public class DiscountToColorConverter : IValueConverter
        {
            public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
            {
                if (value is int discount && discount >= 25)
                {
                    return new SolidColorBrush(Colors.LightGreen);
                }
                return new SolidColorBrush(Colors.Transparent);
            }

            public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
            {
                throw new NotImplementedException();
            }
        }
        private void UpdateAgents()
        {
            var currentAgents = Trubachev_glazkiEntities.GetContext().Agent.ToList();

            // Фильтрация по типу
            if (ComboType.SelectedIndex == 1)
            {
                currentAgents = currentAgents.Where(p => p.AgentType.Title == "МФО").ToList();
            }
            else if (ComboType.SelectedIndex == 2)
            {
                currentAgents = currentAgents.Where(p => p.AgentType.Title == "ООО").ToList();
            }
            else if (ComboType.SelectedIndex == 3)
            {
                currentAgents = currentAgents.Where(p => p.AgentType.Title == "ЗАО").ToList();
            }
            else if (ComboType.SelectedIndex == 4)
            {
                currentAgents = currentAgents.Where(p => p.AgentType.Title == "МКК").ToList();
            }
            else if (ComboType.SelectedIndex == 5)
            {
                currentAgents = currentAgents.Where(p => p.AgentType.Title == "ОАО").ToList();
            }
            else if (ComboType.SelectedIndex == 6)
            {
                currentAgents = currentAgents.Where(p => p.AgentType.Title == "ПАО").ToList();
            }

            // Сортировка
            if (ComboSort.SelectedIndex == 1)
            {
                currentAgents = currentAgents.OrderBy(p => p.Title).ToList();
            }
            else if (ComboSort.SelectedIndex == 2)
            {
                currentAgents = currentAgents.OrderByDescending(p => p.Title).ToList();
            }
            else if (ComboSort.SelectedIndex == 3)
            {
                currentAgents = currentAgents.OrderBy(p => p.Discount).ToList();
            }
            else if (ComboSort.SelectedIndex == 4)
            {
                currentAgents = currentAgents.OrderByDescending(p => p.Discount).ToList();
            }
            else if (ComboSort.SelectedIndex == 5)
            {
                currentAgents = currentAgents.OrderBy(p => p.Priority).ToList();
            }
            else if (ComboSort.SelectedIndex == 6)
            {
                currentAgents = currentAgents.OrderByDescending(p => p.Priority).ToList();
            }

            // Поиск
            string CleanPhoneNumber(string phoneNumber)
            {
                return phoneNumber?.Replace("(", "").Replace(")", "").Replace("-", "").Replace(" ", "") ?? "";
            }

            currentAgents = currentAgents.Where(p =>
                p.Title.ToLower().Contains(TBoxSearch.Text.ToLower()) ||
                CleanPhoneNumber(p.Phone).Contains(CleanPhoneNumber(TBoxSearch.Text)) ||
                (p.Email != null && p.Email.ToLower().Contains(TBoxSearch.Text.ToLower()))).ToList();

            TableList = currentAgents;
            ChangePage(0, 0);
        }

        int CountRecords;//записи
        int CountPage;//страницы
        int CurrentPage = 0;
        int RecordsPage = 10;//все записи
        List<Agent> CurrentPageList = new List<Agent>();
        List<Agent> TableList;

        private void ChangePage(int direction, int? selectedPage)
        {
            CurrentPageList.Clear();
            CountRecords = TableList.Count;
            CountPage = (CountRecords + RecordsPage - 1) / RecordsPage;

            if (selectedPage.HasValue && selectedPage >= 0 && selectedPage < CountPage)
            {
                CurrentPage = selectedPage.Value;
            }
            else
            {
                if (direction == 1 && CurrentPage > 0)
                {
                    CurrentPage--;
                }
                else if (direction == 2 && CurrentPage < CountPage - 1)
                {
                    CurrentPage++;
                }
                else
                {
                    return;
                }
            }

            int startIndex = CurrentPage * RecordsPage;
            int endIndex = Math.Min(startIndex + RecordsPage, CountRecords);

            for (int i = startIndex; i < endIndex; i++)
            {
                CurrentPageList.Add(TableList[i]);
            }

            PageListBox.Items.Clear();
            for (int i = 1; i <= CountPage; i++)
            {
                PageListBox.Items.Add(i);
            }
            PageListBox.SelectedIndex = CurrentPage;
            AgentsListView.ItemsSource = CurrentPageList;  // Только здесь устанавливаем ItemsSource
            AgentsListView.Items.Refresh();
        }


        private void TBoxSearch_TextChanged(object sender, TextChangedEventArgs e)
        {
            UpdateAgents();
        }

        private void ComboType_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            UpdateAgents();
        }

        private void ComboSort_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            UpdateAgents();
        }

        private void RightDirButton_Click(object sender, RoutedEventArgs e)
        {
            ChangePage(2, null);
        }

        private void LeftDirButton_Click(object sender, RoutedEventArgs e)
        {
            ChangePage(1, null);
        }

        private void PageListBox_MouseUp(object sender, MouseButtonEventArgs e)
        {
            ChangePage(0, Convert.ToInt32(PageListBox.SelectedItem.ToString()) - 1);
        }

        private void AddButton_Click(object sender, RoutedEventArgs e)
        {
            Manager.MainFrame.Navigate(new AddEditPage(null));
        }

        private void EditBtn_Click(object sender, RoutedEventArgs e)
        {
            Manager.MainFrame.Navigate(new AddEditPage((sender as Button).DataContext as Agent));
        }

        private void AgentsListView_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            int selectedCount = AgentsListView.SelectedItems.Count;
            if (selectedCount > 1)
            {
                ChangePriorityBtn.Visibility = Visibility.Visible;
            }
            else
            {
                ChangePriorityBtn.Visibility = Visibility.Collapsed;
            }
        }

        private async void ChangePriorityBtn_Click(object sender, RoutedEventArgs e)
        {
            var selectedAgents = AgentsListView.SelectedItems.Cast<Agent>().ToList();

            if (selectedAgents.Count == 0)
            {
                MessageBox.Show("Выберите хотя бы одного агента!", "Внимание", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            int maxPriority = 0;
            foreach (var agent in selectedAgents)
            {
                if (agent.Priority > maxPriority)
                {
                    maxPriority = agent.Priority;
                }
            }

            // Создаем модальное окно для ввода нового приоритета
            var inputDialog = new ChangePriorityDialog($"Введите новый приоритет для {selectedAgents.Count} агентов:", maxPriority);

            if (inputDialog.ShowDialog() == true)
            {
                int newPriority = inputDialog.Result;

                if (newPriority < 0)
                {
                    MessageBox.Show("Приоритет не может быть отрицательным!", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                    return;
                }

                try
                {
                    var context = Trubachev_glazkiEntities.GetContext();

                    foreach (var agent in selectedAgents)
                    {
                        var agentToUpdate = context.Agent.FirstOrDefault(a => a.ID == agent.ID);
                        if (agentToUpdate != null)
                        {
                            agentToUpdate.Priority = newPriority;


                            var priorityHistory = new AgentPriorityHistory
                            {
                                AgentID = agentToUpdate.ID,

                                PriorityValue = newPriority,

                                ChangeDate = DateTime.Now
                            };

                            // Добавляем в контекст
                            context.AgentPriorityHistory.Add(priorityHistory);
                        }
                    }

                    await context.SaveChangesAsync();

                    // Обновляем интерфейс
                    UpdateAgents();
                    MessageBox.Show($"Приоритет {selectedAgents.Count} агентов успешно изменен на {newPriority}!",
                        "Успех", MessageBoxButton.OK, MessageBoxImage.Information);
                    AgentsListView.SelectedItems.Clear();
                    selectedAgents.Clear();
                    ChangePriorityBtn.Visibility=Visibility.Collapsed;
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Ошибка при сохранении: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }
    }
}
