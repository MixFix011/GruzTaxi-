using System;
using System.Collections.Generic;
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
using System.Windows.Shapes;
using System.Data.SqlClient;

namespace GruzTaxi.DispatcherPages
{
    /// <summary>
    /// Логика взаимодействия для ChangePasswordPage.xaml
    /// </summary>

    public partial class ChangePasswordPage : Page
    {
        private const string ConnStr = "Server=stud-mssql.sttec.yar.ru,38325;Database=user47_db;User Id=user47_db;Password=user47;TrustServerCertificate=true;";
        private readonly DispatcherWindow _win;

        public ChangePasswordPage(DispatcherWindow win)
        {
            InitializeComponent();
            _win = win;
        }

        private void Save_Click(object sender, RoutedEventArgs e)
        {
            string oldPass = TxtOldPassword.Password;
            string newPass = TxtNewPassword.Password;
            string confirmPass = TxtConfirmPassword.Password;

            if (string.IsNullOrWhiteSpace(oldPass) || string.IsNullOrWhiteSpace(newPass) || string.IsNullOrWhiteSpace(confirmPass))
            {
                TxtError.Text = "Заполните все поля";
                return;
            }

            // Валидация
            if (newPass.Length < 6)
            {
                TxtError.Text = "Пароль должен быть не менее 6 символов";
                return;
            }
            if (!newPass.Any(char.IsDigit) || !newPass.Any(char.IsLetter))
            {
                TxtError.Text = "Пароль должен содержать хотя бы одну букву и одну цифру";
                return;
            }

            if (newPass != confirmPass)
            {
                TxtError.Text = "Новые пароли не совпадают";
                return;
            }

            using (var conn = new SqlConnection(ConnStr))
            {
                conn.Open();
                string storedHash = null;
                using (var cmd = new SqlCommand("SELECT PasswordHash FROM grus_Users WHERE ID_User = @u", conn))
                {
                    cmd.Parameters.AddWithValue("@u", _win.CurrentUserId);
                    object o = cmd.ExecuteScalar();
                    if (o != null) storedHash = o.ToString();
                }

                if (storedHash == null) { TxtError.Text = "Пользователь не найден"; return; }

                bool ok;
                if (storedHash.Contains(":"))
                    ok = PasswordHelper.Verify(oldPass, storedHash);
                else
                    ok = (storedHash == oldPass);

                if (!ok) { TxtError.Text = "Старый пароль введен неверно"; return; }

                string newHash = PasswordHelper.Hash(newPass);
                using (var cmd = new SqlCommand("UPDATE grus_Users SET PasswordHash = @p WHERE ID_User = @u", conn))
                {
                    cmd.Parameters.AddWithValue("@p", newHash);
                    cmd.Parameters.AddWithValue("@u", _win.CurrentUserId);
                    cmd.ExecuteNonQuery();
                }
            }

            MessageBox.Show("Пароль успешно изменен!");
            TxtOldPassword.Clear(); TxtNewPassword.Clear(); TxtConfirmPassword.Clear();
            TxtError.Text = "";
        }
    }
}