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
    /// Логика взаимодействия для AuditPage.xaml
    /// </summary>
    public partial class AuditPage : Page
    {
        private const string ConnStr = "Server=stud-mssql.sttec.yar.ru,38325;Database=user47_db;User Id=user47_db;Password=user47;TrustServerCertificate=true;";
        private readonly DispatcherWindow _win;

        public AuditPage(DispatcherWindow win)
        {
            InitializeComponent();
            _win = win;
            Load();
        }

        private void Load()
        {
            string sql = @"SELECT a.ID_AuditLog, u.PolnoeImya AS [Кто], a.Dejstvie, a.Detali, a.SozdanoV 
                           FROM grus_AuditLog a JOIN grus_Users u ON u.ID_User = a.ID_User ORDER BY a.SozdanoV DESC";
            using (var conn = new SqlConnection(ConnStr))
            using (var cmd = new SqlCommand(sql, conn))
            {
                conn.Open();
                var dt = new DataTable();
                new SqlDataAdapter(cmd).Fill(dt);
                GridLog.ItemsSource = dt.DefaultView;
            }
        }
    }
}