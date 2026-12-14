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
    /// Логика взаимодействия для DriversPage.xaml
    /// </summary>

    public partial class DriversPage : Page
    {
        private const string ConnStr = "Server=stud-mssql.sttec.yar.ru,38325;Database=user47_db;User Id=user47_db;Password=user47;TrustServerCertificate=true;";
        private readonly DispatcherWindow _win;

        public DriversPage(DispatcherWindow win)
        {
            InitializeComponent();
            _win = win;
            Load();
        }

        private void Load()
        {
            string sql = @"SELECT d.ID_Driver, d.PolnoeImya AS [ФИО], d.Telefon, d.NomerPrav AS [Права], 
                                  d.PasportnyeDannye AS [Паспорт], d.Staj AS [Стаж],
                                  ISNULL(c.Marka + ' (' + c.GosNomer + ')', 'Не назначено') AS [Автомобиль]
                           FROM grus_Drivers d LEFT JOIN grus_Cars c ON c.ID_Car = d.ID_Car";
            using (var conn = new SqlConnection(ConnStr))
            using (var cmd = new SqlCommand(sql, conn))
            {
                conn.Open();
                var dt = new DataTable();
                new SqlDataAdapter(cmd).Fill(dt);
                GridDrivers.ItemsSource = dt.DefaultView;
            }
        }

        private void Add_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(TxtName.Text)) { MessageBox.Show("Введите ФИО водителя"); return; }
            
            using (var conn = new SqlConnection(ConnStr))
            {
                conn.Open();
                int userId;
                
                using (var cmd = new SqlCommand("INSERT INTO grus_Users (Login, PasswordHash, RoleId, PolnoeImya) OUTPUT INSERTED.ID_User VALUES (@l, @p, 3, @f)", conn))
                {
                    cmd.Parameters.AddWithValue("@l", "driver_" + DateTime.Now.Ticks.ToString().Substring(10));
                    cmd.Parameters.AddWithValue("@p", PasswordHelper.Hash("123")); 
                    cmd.Parameters.AddWithValue("@f", TxtName.Text);
                    userId = (int)cmd.ExecuteScalar();
                }
                
                using (var cmd = new SqlCommand("INSERT INTO grus_Drivers (ID_User, PolnoeImya, Telefon, NomerPrav, PasportnyeDannye, Staj) VALUES (@u, @n, @t, @p, @pas, @st)", conn))
                {
                    cmd.Parameters.AddWithValue("@u", userId);
                    cmd.Parameters.AddWithValue("@n", TxtName.Text);
                    cmd.Parameters.AddWithValue("@t", TxtPhone.Text);
                    cmd.Parameters.AddWithValue("@p", TxtPrava.Text);
                    cmd.Parameters.AddWithValue("@pas", string.IsNullOrWhiteSpace(TxtPasport.Text) ? (object)DBNull.Value : TxtPasport.Text);
                    
                    if (int.TryParse(TxtStaj.Text, out int staj))
                        cmd.Parameters.AddWithValue("@st", staj);
                    else
                        cmd.Parameters.AddWithValue("@st", DBNull.Value);

                    cmd.ExecuteNonQuery();
                }
            }
            
            TxtName.Clear(); TxtPhone.Clear(); TxtPrava.Clear(); TxtPasport.Clear(); TxtStaj.Clear();
            Load();
        }
    }
}