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
    /// Логика взаимодействия для RegisterWindow.xaml
    /// </summary>
    public partial class RegisterWindow : Window
    {
        private const string ConnStr = "Server=stud-mssql.sttec.yar.ru,38325;Database=user47_db;User Id=user47_db;Password=user47;TrustServerCertificate=true;";
        public string RegisteredLogin { get; private set; }

        public RegisterWindow()
        {
            InitializeComponent();
        }

        private void Register_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(TxtLogin.Text) || string.IsNullOrWhiteSpace(TxtPassword.Password) || string.IsNullOrWhiteSpace(TxtFullName.Text))
            {
                TxtError.Text = "Заполните ФИО, логин и пароль";
                return;
            }
            if (TxtPassword.Password.Length < 6)
            {
                TxtError.Text = "Пароль должен быть не менее 6 символов";
                return;
            }
            if (!TxtPassword.Password.Any(char.IsDigit) || !TxtPassword.Password.Any(char.IsLetter))
            {
                TxtError.Text = "Пароль должен содержать хотя бы одну букву и одну цифру";
                return;
            }
            try
            {
                using (var conn = new SqlConnection(ConnStr))
                {
                    conn.Open();

                    int roleId;
                    using (var cmd = new SqlCommand("SELECT RoleId FROM grus_Roles WHERE Name = N'Заказчик'", conn))
                    {
                        object o = cmd.ExecuteScalar();
                        if (o == null) { TxtError.Text = "Роль «Заказчик» не найдена в БД"; return; }
                        roleId = (int)o;
                    }

                    int userId;
                    using (var cmd = new SqlCommand("INSERT INTO grus_Users (Login, PasswordHash, RoleId, PolnoeImya) OUTPUT INSERTED.ID_User VALUES (@l, @p, @r, @f)", conn))
                    {
                        cmd.Parameters.AddWithValue("@l", TxtLogin.Text);
                        cmd.Parameters.AddWithValue("@p", PasswordHelper.Hash(TxtPassword.Password));
                        cmd.Parameters.AddWithValue("@r", roleId);
                        cmd.Parameters.AddWithValue("@f", TxtFullName.Text);
                        userId = (int)cmd.ExecuteScalar();
                    }

                    using (var cmd = new SqlCommand("INSERT INTO grus_Customers (ID_User, PolnoeImya, Telefon, Email, Adres) VALUES (@u, @f, @t, @e, @a)", conn))
                    {
                        cmd.Parameters.AddWithValue("@u", userId);
                        cmd.Parameters.AddWithValue("@f", TxtFullName.Text);
                        cmd.Parameters.AddWithValue("@t", string.IsNullOrWhiteSpace(TxtPhone.Text) ? (object)DBNull.Value : TxtPhone.Text);
                        cmd.Parameters.AddWithValue("@e", string.IsNullOrWhiteSpace(TxtEmail.Text) ? (object)DBNull.Value : TxtEmail.Text);
                        cmd.Parameters.AddWithValue("@a", string.IsNullOrWhiteSpace(TxtAddress.Text) ? (object)DBNull.Value : TxtAddress.Text);
                        cmd.ExecuteNonQuery();
                    }
                }
                RegisteredLogin = TxtLogin.Text;
                MessageBox.Show("Регистрация успешна!");
                Close();
            }
            catch (Exception ex)
            {
                TxtError.Text = "Ошибка: " + ex.Message;
            }
        }

        private void Back_Click(object sender, RoutedEventArgs e) => Close();
    }
}