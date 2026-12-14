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


namespace GruzTaxi.DispatcherPages
{
    /// <summary>
    /// Логика взаимодействия для CarsPage.xaml
    /// </summary>
    public partial class CarsPage : Page
    {
        private const string ConnStr = "Server=stud-mssql.sttec.yar.ru,38325;Database=user47_db;User Id=user47_db;Password=user47;TrustServerCertificate=true;";
        private readonly DispatcherWindow _win;

        public CarsPage(DispatcherWindow win)
        {
            InitializeComponent();
            _win = win;
            Load();
        }

        private void Load()
        {
            string sql = "SELECT ID_Car, Marka AS [Марка], GosNomer AS [Госномер], Gruzopodemnost AS [Грузоподъемность], TipKuzova AS [Тип кузова] FROM grus_Cars";
            using (var conn = new SqlConnection(ConnStr))
            using (var cmd = new SqlCommand(sql, conn))
            {
                conn.Open();
                var dt = new DataTable();
                new SqlDataAdapter(cmd).Fill(dt);
                GridCars.ItemsSource = dt.DefaultView;
            }
        }

        private void Add_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(TxtMarka.Text) || string.IsNullOrWhiteSpace(TxtGosNomer.Text) || !decimal.TryParse(TxtCap.Text, out decimal cap))
            {
                MessageBox.Show("Заполните обязательные поля (Марка, Госномер, Грузоподъемность) корректно");
                return;
            }
            using (var conn = new SqlConnection(ConnStr))
            using (var cmd = new SqlCommand("INSERT INTO grus_Cars (Marka, GosNomer, Gruzopodemnost, TipKuzova) VALUES (@m, @g, @c, @t)", conn))
            {
                cmd.Parameters.AddWithValue("@m", TxtMarka.Text);
                cmd.Parameters.AddWithValue("@g", TxtGosNomer.Text);
                cmd.Parameters.AddWithValue("@c", cap);
                cmd.Parameters.AddWithValue("@t", string.IsNullOrWhiteSpace(TxtTipKuzova.Text) ? (object)DBNull.Value : TxtTipKuzova.Text);
                conn.Open();
                cmd.ExecuteNonQuery();
            }
            TxtMarka.Clear(); TxtGosNomer.Clear(); TxtCap.Clear(); TxtTipKuzova.Clear();
            Load();
        }
    }
}