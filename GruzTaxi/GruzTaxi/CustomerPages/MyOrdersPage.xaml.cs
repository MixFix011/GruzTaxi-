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
    /// Логика взаимодействия для MyOrdersPage.xaml
    /// </summary>
    public partial class MyOrdersPage : Page
    {
        private const string ConnStr = "Server=stud-mssql.sttec.yar.ru,38325;Database=user47_db;User Id=user47_db;Password=user47;TrustServerCertificate=true;";
        private readonly CustomerWindow _win;

        public MyOrdersPage(CustomerWindow win)
        {
            InitializeComponent();
            _win = win;
            Load();
        }

        private void Load()
        {
            string sql = @"SELECT o.ID_Order, c.GosNomer AS [Авто], o.AdresPodachi, o.AdresNaznacheniya, o.VesGruza, o.DataVremya, o.Stoimost, s.Name AS [Статус]
                           FROM grus_Orders o
                           LEFT JOIN grus_Cars c ON c.ID_Car = o.ID_Car
                           JOIN grus_Statuses s ON s.ID_Status = o.ID_Status
                           WHERE o.ID_Customer = (SELECT ID_Customer FROM grus_Customers WHERE ID_User = @u)
                           ORDER BY o.ID_Order DESC";
            using (var conn = new SqlConnection(ConnStr))
            using (var cmd = new SqlCommand(sql, conn))
            {
                cmd.Parameters.AddWithValue("@u", _win.CurrentUserId);
                conn.Open();
                var dt = new DataTable();
                new SqlDataAdapter(cmd).Fill(dt);
                GridMyOrders.ItemsSource = dt.DefaultView;
            }
        }
    }
}