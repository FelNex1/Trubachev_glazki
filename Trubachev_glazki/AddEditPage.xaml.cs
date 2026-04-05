using Microsoft.Win32;
using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Linq;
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
    public class SaleHistoryItem
    {
        public Product Product { get; set; }
        public int ProductCount { get; set; }
        public DateTime SaleDate { get; set; }

        // Для отображения в ListView
        public string ProductName => Product?.Title ?? "Неизвестный продукт";
    }
    public partial class AddEditPage : Page
    {
        private Agent _currentAgent = new Agent();
        private List<SaleHistoryItem> salesHistory = new List<SaleHistoryItem>();
        private List<Product> products = new List<Product>();
        public AddEditPage(Agent SelectedAgent)
        {
            InitializeComponent();

            if (SelectedAgent != null)
                _currentAgent = SelectedAgent;

            DataContext = _currentAgent;
            DelBtn.Visibility = (SelectedAgent != null && SelectedAgent.ID != 0) ? Visibility.Visible : Visibility.Collapsed;

            // Загрузка списка продуктов
            LoadProducts();

            // Загрузка истории продаж, если агент существует
            if (_currentAgent.ID != 0)
            {
                LoadSalesHistory();
            }

            // Установка текущей даты в DatePicker по умолчанию
            SaleDatePicker.SelectedDate = DateTime.Today;
        }
        private void LoadProducts()
        {
            try
            {
                products = Trubachev_glazkiEntities.GetContext().Product.ToList();
                ProductComboBox.ItemsSource = products;

                // Настройка поиска в ComboBox
                ProductComboBox.IsTextSearchEnabled = false; // Отключаем стандартный поиск
                ProductComboBox.StaysOpenOnEdit = true;
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка загрузки продуктов: " + ex.Message);
            }
        }
        private void ProductComboBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            var comboBox = sender as ComboBox;
            string searchText = comboBox.Text;

            if (string.IsNullOrWhiteSpace(searchText))
            {
                comboBox.ItemsSource = products;
            }
            else
            {
                var filteredProducts = products
                    .Where(p => p.Title.ToLower().Contains(searchText.ToLower()))
                    .ToList();
                comboBox.ItemsSource = filteredProducts;
            }

            comboBox.IsDropDownOpen = true;
        }
        private void LoadSalesHistory()
        {
            try
            {
                var context = Trubachev_glazkiEntities.GetContext();

                // Загружаем историю продаж для текущего агента
                var sales = context.ProductSale
                    .Where(ps => ps.AgentID == _currentAgent.ID)
                    .Include(ps => ps.Product)
                    .ToList();

                salesHistory.Clear();
                foreach (var sale in sales)
                {
                    salesHistory.Add(new SaleHistoryItem
                    {
                        Product = sale.Product,
                        ProductCount = sale.ProductCount,
                        SaleDate = sale.SaleDate
                    });
                }

                SalesListView.ItemsSource = null;
                SalesListView.ItemsSource = salesHistory;
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка загрузки истории продаж: " + ex.Message);
            }
        }
        private void ChangePicBtn_Click(object sender, RoutedEventArgs e)
        {
            OpenFileDialog myOpenFileDialog = new OpenFileDialog();
            if (myOpenFileDialog.ShowDialog() == true)
            {
                string selectedPath = myOpenFileDialog.FileName;
                Logo.Source = new BitmapImage(new Uri(selectedPath));

                try
                {
                    var baseDir = AppDomain.CurrentDomain.BaseDirectory;
                    if (!baseDir.EndsWith(System.IO.Path.DirectorySeparatorChar.ToString()))
                        baseDir += System.IO.Path.DirectorySeparatorChar;

                    var baseUri = new Uri(baseDir);
                    var fileUri = new Uri(selectedPath);
                    string relative = Uri.UnescapeDataString(baseUri.MakeRelativeUri(fileUri).ToString())
                                         .Replace('/', System.IO.Path.DirectorySeparatorChar);

                    var segments = relative
                        .Split(new[] { System.IO.Path.DirectorySeparatorChar }, StringSplitOptions.RemoveEmptyEntries)
                        .Where(s => s != ".." && s != ".")
                        .ToArray();

                    string cleaned;
                    if (segments.Length == 0)
                        cleaned = System.IO.Path.DirectorySeparatorChar.ToString() + relative.TrimStart(System.IO.Path.DirectorySeparatorChar);
                    else
                        cleaned = System.IO.Path.DirectorySeparatorChar + string.Join(System.IO.Path.DirectorySeparatorChar.ToString(), segments);

                    _currentAgent.Logo = cleaned;
                }
                catch
                {
                    _currentAgent.Logo = selectedPath;
                }
            }
        }

        private void SaveBtn_Click(object sender, RoutedEventArgs e)
        {
            StringBuilder errors = new StringBuilder();

            if (string.IsNullOrWhiteSpace(_currentAgent.Title))
                errors.AppendLine("Укажите наименование агента");
            if (string.IsNullOrWhiteSpace(_currentAgent.Address))
                errors.AppendLine("Укажите адрес агента");
            if (string.IsNullOrWhiteSpace(_currentAgent.DirectorName))
                errors.AppendLine("Укажите ФИО директора");
            if (ComboTypeAgent.SelectedItem == null)
                errors.AppendLine("Укажите тип агента");
            else
            {
                // Получаем выбранный элемент ComboBoxItem
                var selectedItem = ComboTypeAgent.SelectedItem as ComboBoxItem;
                if (selectedItem != null && selectedItem.Tag != null)
                {
                    _currentAgent.AgentTypeID = int.Parse(selectedItem.Tag.ToString());
                }
                else
                {
                    _currentAgent.AgentTypeID = ComboTypeAgent.SelectedIndex+1;
                }
            }

            if (string.IsNullOrWhiteSpace(_currentAgent.Priority.ToString()))
                errors.AppendLine("Укажите приоритет агента");
            if (_currentAgent.Priority <= 0)
                errors.AppendLine("Укажите положительный приоритет агента");
            if (string.IsNullOrWhiteSpace(_currentAgent.INN))
                errors.AppendLine("Укажите ИНН агента");
            if (string.IsNullOrWhiteSpace(_currentAgent.KPP))
                errors.AppendLine("Укажите КПП агента");
            if (string.IsNullOrWhiteSpace(_currentAgent.Phone))
                errors.AppendLine("Укажите телефон агента");
            else
            {
                string ph = _currentAgent.Phone.Replace("(", "").Replace("-", "").Replace("+", "");
                if (((ph[1] == '9' || ph[1] == '4' || ph[1] == '8') && ph.Length != 11) || (ph[1] == '3' && ph.Length != 12))
                    errors.AppendLine("Укажите ПРАВИЛЬНЫЙ телефон");
            }
            if (string.IsNullOrWhiteSpace(_currentAgent.Email))
                errors.AppendLine("Укажите почту агента");

            if (errors.Length > 0)
            {
                MessageBox.Show(errors.ToString());
                return;
            }

            var context = Trubachev_glazkiEntities.GetContext();

            try
            {
                // Сначала сохраняем агента
                if (_currentAgent.ID == 0)
                    context.Agent.Add(_currentAgent);

                context.SaveChanges(); // Сохраняем агента, чтобы получить ID

                // Теперь сохраняем продажи
                SaveSalesHistory(context);

                MessageBox.Show("Информация сохранена");
                Manager.MainFrame.Navigate(new AgentsPage());
            }
            catch (Exception ex)
            {
                // Получаем полную информацию об ошибке
                string fullErrorMessage = ex.Message;

                // Рекурсивно получаем все внутренние исключения
                Exception currentException = ex;
                while (currentException.InnerException != null)
                {
                    currentException = currentException.InnerException;
                    fullErrorMessage += "\n\n" + currentException.Message;


                    if (currentException is System.Data.SqlClient.SqlException sqlEx)
                    {
                        fullErrorMessage += $"\nНомер ошибки SQL: {sqlEx.Number}";
                        fullErrorMessage += $"\nСтрока: {sqlEx.LineNumber}";
                        fullErrorMessage += $"\nПроцедура: {sqlEx.Procedure}";
                    }
                }

                MessageBox.Show(fullErrorMessage, "Ошибка сохранения", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void DelBtn_Click(object sender, RoutedEventArgs e)
        {
            var currentAgent = Trubachev_glazkiEntities.GetContext();
            var selectedAgent = (Agent)DataContext;
            if (selectedAgent.ProductSale != null && selectedAgent.ProductSale.Any())
            {
                MessageBox.Show("Нельзя удалить: есть информация о реализации продукции");
                return;
            }
            if (MessageBox.Show("вы хотите удалить агента?", "", MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes)
                return;
            if (currentAgent.AgentPriorityHistory != null)
            {
                foreach (var item in currentAgent.AgentPriorityHistory.ToList())
                {
                    Trubachev_glazkiEntities.GetContext().AgentPriorityHistory.Remove(item);
                }
            }
            if (currentAgent.Shop != null)
            {
                foreach (var shop in currentAgent.Shop.ToList())
                {
                    Trubachev_glazkiEntities.GetContext().Shop.Remove(shop);
                }
            }
            // currentAgent.Agent.Remove(currentAgent);
            try
            {
                currentAgent.SaveChanges();
                MessageBox.Show("Агент удалён.");
                Manager.MainFrame.Navigate(new AgentsPage());
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка при удалении: " + ex.Message);
            }
        }
        private void SaveSalesHistory(Trubachev_glazkiEntities context)
        {
            try
            {
                // Получаем существующие продажи для агента
                var existingSales = context.ProductSale.Where(ps => ps.AgentID == _currentAgent.ID).ToList();

                // Удаляем старые продажи
                foreach (var sale in existingSales)
                {
                    context.ProductSale.Remove(sale);
                }

                // Получаем максимальный ID из всех записей
                int maxId = 0;
                if (context.ProductSale.Any())
                {
                    maxId = context.ProductSale.Max(ps => ps.ID);
                }

                // Добавляем новые продажи
                foreach (var saleItem in salesHistory)
                {
                    maxId++;

                    var newSale = new ProductSale
                    {
                        ID = maxId,
                        ProductID = saleItem.Product.ID,
                        AgentID = _currentAgent.ID,
                        SaleDate = saleItem.SaleDate,
                        ProductCount = saleItem.ProductCount
                    };
                    context.ProductSale.Add(newSale);
                }

                context.SaveChanges();
            }
            catch (Exception ex)
            {
                throw new Exception($"Ошибка при сохранении истории продаж: {ex.Message}", ex);
            }
        }

        private void DeleteSaleBtn_Click(object sender, RoutedEventArgs e)
        {
            var button = sender as Button;
            var saleToRemove = button?.Tag as SaleHistoryItem;

            if (saleToRemove != null)
            {
                if (MessageBox.Show($"Удалить продажу продукта \"{saleToRemove.Product?.Title}\" от {saleToRemove.SaleDate:dd.MM.yyyy}?",
                    "Подтверждение удаления", MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes)
                {
                    salesHistory.Remove(saleToRemove);
                    RefreshListView();
                }
            }
        }

        private void AddSaleBtn_Click(object sender, RoutedEventArgs e)
        {
            {
                // Проверка выбранного продукта
                if (ProductComboBox.SelectedItem == null)
                {
                    MessageBox.Show("Выберите продукт!", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                // Проверка количества
                if (string.IsNullOrWhiteSpace(CountTextBox.Text))
                {
                    MessageBox.Show("Введите количество!", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                if (!int.TryParse(CountTextBox.Text, out int count) || count <= 0)
                {
                    MessageBox.Show("Введите корректное количество (положительное число)!", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                // Проверка даты
                if (SaleDatePicker.SelectedDate == null)
                {
                    MessageBox.Show("Выберите дату продажи!", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                DateTime saleDate = SaleDatePicker.SelectedDate.Value;

                var selectedProduct = (Product)ProductComboBox.SelectedItem;

                // Проверка на дублирование (опционально)
                var existingSale = salesHistory.FirstOrDefault(s => s.Product.ID == selectedProduct.ID && s.SaleDate.Date == saleDate.Date);
                if (existingSale != null)
                {
                    if (MessageBox.Show("Продажа этого продукта на выбранную дату уже существует. Обновить количество?",
                        "Подтверждение", MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes)
                    {
                        existingSale.ProductCount = count;
                        RefreshListView();
                        ClearSaleForm();
                        return;
                    }
                }

                // Добавление новой продажи
                salesHistory.Add(new SaleHistoryItem
                {
                    Product = selectedProduct,
                    ProductCount = count,
                    SaleDate = saleDate
                });

                RefreshListView();
                ClearSaleForm();

                MessageBox.Show("Продажа добавлена в список. Не забудьте сохранить изменения!",
                    "Информация", MessageBoxButton.OK, MessageBoxImage.Information);
            }
        }
        private void RefreshListView()
        {
            SalesListView.ItemsSource = null;
            SalesListView.ItemsSource = salesHistory;
        }

        private void ClearSaleForm()
        {
            ProductComboBox.SelectedItem = null;
            ProductComboBox.Text = string.Empty;
            CountTextBox.Text = string.Empty;
            SaleDatePicker.SelectedDate = DateTime.Today;
        }

        private void ProductComboBox_KeyUp(object sender, KeyEventArgs e)
        {
            var comboBox = sender as ComboBox;
            string searchText = comboBox.Text;

            if (string.IsNullOrWhiteSpace(searchText))
            {
                comboBox.ItemsSource = products;
            }
            else
            {
                var filteredProducts = products
                    .Where(p => p.Title.ToLower().Contains(searchText.ToLower()))
                    .ToList();
                comboBox.ItemsSource = filteredProducts;
            }

            comboBox.IsDropDownOpen = true;

        }
    }
}
