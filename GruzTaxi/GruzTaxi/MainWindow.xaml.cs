using System;
using System.Collections.Generic;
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

namespace GruzTaxi
{
    /// <summary>
    /// Логика взаимодействия для MainWindow.xaml
    /// </summary>
    public partial class MainWindow : Window
    {
        private const string ConnStr = "Server=stud-mssql.sttec.yar.ru,38325;Database=user47_db;User Id=user47_db;Password=user47;TrustServerCertificate=true;";

        public MainWindow()
        {
            InitializeComponent();
        }

        private void Login_Click(object sender, RoutedEventArgs e)
        {
            using (var conn = new SqlConnection(ConnStr))
            using (var cmd = new SqlCommand(
                "SELECT u.ID_User, u.PolnoeImya, u.PasswordHash, r.Name AS RoleName " +
                "FROM grus_Users u JOIN grus_Roles r ON r.RoleId = u.RoleId WHERE u.Login = @l", conn))
            {
                cmd.Parameters.AddWithValue("@l", TxtLogin.Text);
                conn.Open();
                using (var r = cmd.ExecuteReader())
                {
                    if (!r.Read())
                    {
                        TxtError.Text = "Неверный логин или пароль";
                        return;
                    }

                    int uid = (int)r["ID_User"];
                    string name = r["PolnoeImya"].ToString();
                    string role = r["RoleName"].ToString();
                    string storedHash = r["PasswordHash"].ToString();

                    bool ok;
                    if (storedHash.Contains(":"))
                    {
                        ok = PasswordHelper.Verify(TxtPassword.Password, storedHash);
                    }
                    else
                    {
                        ok = (storedHash == TxtPassword.Password);
                    }

                    if (!ok)
                    {
                        TxtError.Text = "Неверный логин или пароль";
                        return;
                    }

                    r.Close();

                    if (!storedHash.Contains(":"))
                    {
                        using (var upd = new SqlCommand("UPDATE grus_Users SET PasswordHash=@p WHERE ID_User=@u", conn))
                        {
                            upd.Parameters.AddWithValue("@p", PasswordHelper.Hash(TxtPassword.Password));
                            upd.Parameters.AddWithValue("@u", uid);
                            upd.ExecuteNonQuery();
                        }
                    }

                    Window next;
                    if (role == "Диспетчер")
                        next = new DispatcherWindow(uid, name);
                    else
                        next = new CustomerWindow(uid, name);

                    next.Show();
                    Close();
                }
            }
        }

        private void Register_Click(object sender, RoutedEventArgs e)
        {
            var reg = new RegisterWindow();
            reg.Owner = this;
            reg.Closed += (s, args) =>
            {
                Show();
                if (!string.IsNullOrWhiteSpace(reg.RegisteredLogin))
                {
                    TxtLogin.Text = reg.RegisteredLogin;
                    TxtPassword.Focus();
                }
            };
            Hide();
            reg.Show();
        }
    }
}