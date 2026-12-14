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
    /// Логика взаимодействия для TariffsPage.xaml
    /// </summary>
    public partial class TariffsPage : Page
    {
        private const string ConnStr = "Server=stud-mssql.sttec.yar.ru,38325;Database=user47_db;User Id=user47_db;Password=user47;TrustServerCertificate=true;";
        private readonly DispatcherWindow _win;

        public TariffsPage(DispatcherWindow win)
        {
            InitializeComponent();
            _win = win;
            Load();
        }

        private void Load()
        {
            string sql = @"SELECT t.ID_Tariff, c.Name AS [Тип груза], t.CenaZaKm AS [Цена за км], t.MinimalnayaStoimost AS [Мин. стоимость]
                           FROM grus_Tariffs t JOIN grus_CargoTypes c ON c.ID_CargoType = t.ID_CargoType";
            using (var conn = new SqlConnection(ConnStr))
            using (var cmd = new SqlCommand(sql, conn))
            {
                conn.Open();
                var dt = new DataTable();
                new SqlDataAdapter(cmd).Fill(dt);
                GridTariffs.ItemsSource = dt.DefaultView;
            }
        }
    }
}