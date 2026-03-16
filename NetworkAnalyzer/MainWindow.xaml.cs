using System;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Windows;

namespace NetworkAnalyzer
{
    public partial class MainWindow : Window
    {
        public MainWindow()
        {
            InitializeComponent();
            LoadInterfaces();
        }

        // Загрузка сетевых интерфейсов
        private void LoadInterfaces()
        {
            var interfaces = NetworkInterface.GetAllNetworkInterfaces();

            foreach (var ni in interfaces)
            {
                InterfacesList.Items.Add(ni);
            }
        }

        // Выбор интерфейса
        private void InterfacesList_SelectionChanged(object sender, System.Windows.Controls.SelectionChangedEventArgs e)
        {
            var ni = InterfacesList.SelectedItem as NetworkInterface;

            if (ni == null) return;

            var ipProps = ni.GetIPProperties();

            string ip = "";
            string mask = "";

            foreach (var addr in ipProps.UnicastAddresses)
            {
                if (addr.Address.AddressFamily == AddressFamily.InterNetwork)
                {
                    ip = addr.Address.ToString();
                    mask = addr.IPv4Mask?.ToString();
                }
            }

            InterfaceInfo.Text =
                $"Имя: {ni.Name}\n" +
                $"IP: {ip}\n" +
                $"Маска: {mask}\n" +
                $"MAC: {ni.GetPhysicalAddress()}\n" +
                $"Состояние: {ni.OperationalStatus}\n" +
                $"Скорость: {ni.Speed / 1000000} Mbps\n" +
                $"Тип: {ni.NetworkInterfaceType}";
        }

        // Анализ URL
        private async void AnalyzeUrl_Click(object sender, RoutedEventArgs e)
        {
            string input = UrlTextBox.Text;

            if (string.IsNullOrWhiteSpace(input))
            {
                MessageBox.Show("Введите URL", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (!Uri.TryCreate(input, UriKind.Absolute, out Uri uri))
            {
                MessageBox.Show("Неверный формат URL",
                    "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            ResultText.Text =
                $"Схема: {uri.Scheme}\n" +
                $"Хост: {uri.Host}\n" +
                $"Порт: {uri.Port}\n" +
                $"Путь: {uri.AbsolutePath}\n" +
                $"Параметры запроса: {uri.Query}\n" +
                $"Фрагмент: {uri.Fragment}\n";

            HistoryList.Items.Add(uri.ToString());

            await PingHost(uri.Host);

            GetDnsInfo(uri.Host);
        }

        // Ping
        private async System.Threading.Tasks.Task PingHost(string host)
        {
            Ping ping = new Ping();

            try
            {
                PingReply reply = await ping.SendPingAsync(host);

                ResultText.Text +=
                    $"\nPing статус: {reply.Status}" +
                    $"\nВремя: {reply.RoundtripTime} ms\n";
            }
            catch
            {
                ResultText.Text += "\nPing ошибка\n";
            }
        }

        // DNS
        private void GetDnsInfo(string host)
        {
            try
            {
                var addresses = Dns.GetHostAddresses(host);

                ResultText.Text += "\nDNS адреса:\n";

                foreach (var addr in addresses)
                {
                    ResultText.Text += addr.ToString();

                    ResultText.Text += $" ({GetAddressType(addr)})\n";
                }
            }
            catch
            {
                ResultText.Text += "\nОшибка DNS\n";
            }
        }

        // Тип адреса
        private string GetAddressType(IPAddress address)
        {
            if (IPAddress.IsLoopback(address))
                return "Loopback";

            byte[] bytes = address.GetAddressBytes();

            if (bytes[0] == 10 ||
                (bytes[0] == 172 && bytes[1] >= 16 && bytes[1] <= 31) ||
                (bytes[0] == 192 && bytes[1] == 168))
                return "Локальный";

            return "Публичный";
        }

        private void HistoryList_SelectionChanged(object sender, System.Windows.Controls.SelectionChangedEventArgs e)
        {
            if (HistoryList.SelectedItem != null)
            {
                UrlTextBox.Text = HistoryList.SelectedItem.ToString();
            }
        }
    }
}