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
    /// Логика взаимодействия для ReportsPage.xaml
    /// </summary>
    public partial class ReportsPage : Page
    {
        private const string ConnStr = "Server=stud-mssql.sttec.yar.ru,38325;Database=user47_db;User Id=user47_db;Password=user47;TrustServerCertificate=true;";
        private readonly DispatcherWindow _win;

        public ReportsPage(DispatcherWindow win)
        {
            InitializeComponent();
            _win = win;
        }

        private void Report1_Click(object sender, RoutedEventArgs e)
        {
            string sql = @"SELECT o.ID_Order, c.PolnoeImya AS [Заказчик], o.AdresNaznacheniya, o.Stoimost, o.DataVremya
                           FROM grus_Orders o
                           JOIN grus_Customers c ON c.ID_Customer = o.ID_Customer
                           JOIN grus_Statuses s ON s.ID_Status = o.ID_Status
                           WHERE s.Name = N'выполнена'";
            ExecuteReport(sql);
        }

        private void Report2_Click(object sender, RoutedEventArgs e)
        {
            string sql = @"SELECT d.PolnoeImya AS [Водитель], COUNT(o.ID_Order) AS [Выполнено заявок], ISNULL(SUM(o.Stoimost), 0) AS [Выручка]
                           FROM grus_Drivers d
                           LEFT JOIN grus_Orders o ON o.ID_Driver = d.ID_Driver
                           LEFT JOIN grus_Statuses s ON s.ID_Status = o.ID_Status AND s.Name = N'выполнена'
                           GROUP BY d.PolnoeImya ORDER BY [Выручка] DESC";
            ExecuteReport(sql);
        }

        private void Report3_Click(object sender, RoutedEventArgs e)
        {
            string sql = @"SELECT t.Name AS [Тип груза], COUNT(o.ID_Order) AS [Количество], ISNULL(SUM(o.Stoimost), 0) AS [Общая выручка]
                           FROM grus_CargoTypes t
                           LEFT JOIN grus_Orders o ON o.ID_CargoType = t.ID_CargoType
                           LEFT JOIN grus_Statuses s ON s.ID_Status = o.ID_Status AND s.Name = N'выполнена'
                           GROUP BY t.Name";
            ExecuteReport(sql);
        }

        private void ExecuteReport(string sql)
        {
            using (var conn = new SqlConnection(ConnStr))
            using (var cmd = new SqlCommand(sql, conn))
            {
                conn.Open();
                var dt = new DataTable();
                new SqlDataAdapter(cmd).Fill(dt);
                GridReport.ItemsSource = dt.DefaultView;
            }
        }
    }
}