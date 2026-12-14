using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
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

namespace GruzTaxi.CustomerPages
{
    /// <summary>
    /// Логика взаимодействия для NewOrderPage.xaml
    /// </summary>
    public partial class NewOrderPage : Page
    {
        private const string ConnStr = "Server=stud-mssql.sttec.yar.ru,38325;Database=user47_db;User Id=user47_db;Password=user47;TrustServerCertificate=true;";
        private readonly CustomerWindow _win;

        public NewOrderPage(CustomerWindow win)
        {
            InitializeComponent();
            _win = win;
        }

        private void Create_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(TxtFrom.Text) || string.IsNullOrWhiteSpace(TxtTo.Text) || !decimal.TryParse(TxtWeight.Text, out decimal w) || !decimal.TryParse(TxtDistance.Text, out decimal d) || DpDate.SelectedDate == null)
            {
                MessageBox.Show("Заполните все поля корректно");
                return;
            }

            if (DpDate.SelectedDate.Value <= DateTime.Now)
            {
                MessageBox.Show("Заявка может быть оформлена только на будущую дату и время!", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            using (var conn = new SqlConnection(ConnStr))
            {
                conn.Open();
                int customerId;
                using (var cmd = new SqlCommand("SELECT ID_Customer FROM grus_Customers WHERE ID_User = @u", conn))
                {
                    cmd.Parameters.AddWithValue("@u", _win.CurrentUserId);
                    object o = cmd.ExecuteScalar();
                    if (o == null) { MessageBox.Show("Профиль заказчика не найден"); return; }
                    customerId = (int)o;
                }

                decimal cost = Math.Max(500, d * 25);

                using (var cmd = new SqlCommand(@"INSERT INTO grus_Orders (ID_Customer, ID_Tariff, ID_CargoType, ID_Status, AdresPodachi, AdresNaznacheniya, VesGruza, DataVremya, Rasstoyanie, Stoimost) 
                                                  VALUES (@cust, 1, 1, 1, @from, @to, @w, @dt, @d, @cost)", conn))
                {
                    cmd.Parameters.AddWithValue("@cust", customerId);
                    cmd.Parameters.AddWithValue("@from", TxtFrom.Text);
                    cmd.Parameters.AddWithValue("@to", TxtTo.Text);
                    cmd.Parameters.AddWithValue("@w", w);
                    cmd.Parameters.AddWithValue("@dt", DpDate.SelectedDate.Value);
                    cmd.Parameters.AddWithValue("@d", d);
                    cmd.Parameters.AddWithValue("@cost", cost);
                    cmd.ExecuteNonQuery();
                }
            }
            TxtMsg.Text = "Заявка успешно создана!";
            TxtFrom.Clear(); TxtTo.Clear(); TxtWeight.Clear(); TxtDistance.Clear(); DpDate.SelectedDate = null;
        }
    }
}