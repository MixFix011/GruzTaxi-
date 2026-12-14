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
    /// Логика взаимодействия для CargoTypesPage.xaml
    /// </summary>
    public partial class CargoTypesPage : Page
    {
        private const string ConnStr = "Server=stud-mssql.sttec.yar.ru,38325;Database=user47_db;User Id=user47_db;Password=user47;TrustServerCertificate=true;";
        private readonly DispatcherWindow _win;

        public CargoTypesPage(DispatcherWindow win)
        {
            InitializeComponent();
            _win = win;
            Load();
        }

        private void Load()
        {
            string sql = "SELECT ID_CargoType, Name AS [Тип груза] FROM grus_CargoTypes";
            using (var conn = new SqlConnection(ConnStr))
            using (var cmd = new SqlCommand(sql, conn))
            {
                conn.Open();
                var dt = new DataTable();
                new SqlDataAdapter(cmd).Fill(dt);
                GridTypes.ItemsSource = dt.DefaultView;
            }
        }

        private void Add_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(TxtName.Text)) { MessageBox.Show("Введите название"); return; }
            using (var conn = new SqlConnection(ConnStr))
            using (var cmd = new SqlCommand("INSERT INTO grus_CargoTypes (Name) VALUES (@n)", conn))
            {
                cmd.Parameters.AddWithValue("@n", TxtName.Text);
                conn.Open();
                cmd.ExecuteNonQuery();
            }
            TxtName.Clear();
            Load();
        }
    }
}