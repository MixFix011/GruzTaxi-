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
    /// Логика взаимодействия для OrdersPage.xaml
    /// </summary>

    public partial class OrdersPage : Page
    {
        private const string ConnStr = "Server=stud-mssql.sttec.yar.ru,38325;Database=user47_db;User Id=user47_db;Password=user47;TrustServerCertificate=true;";
        private readonly DispatcherWindow _win;

        public OrdersPage(DispatcherWindow win)
        {
            InitializeComponent();
            _win = win;
            LoadCombos();
            Load();
        }

        private void LoadCombos()
        {
            using (var conn = new SqlConnection(ConnStr))
            {
                conn.Open();
                using (var cmd = new SqlCommand("SELECT ID_Status, Name FROM grus_Statuses", conn))
                {
                    var dt = new DataTable();
                    new SqlDataAdapter(cmd).Fill(dt);
                    DataRow allRow = dt.NewRow();
                    allRow["ID_Status"] = DBNull.Value;
                    allRow["Name"] = "Все";
                    dt.Rows.InsertAt(allRow, 0);
                    CmbStatus.ItemsSource = dt.DefaultView;
                    CmbStatus.SelectedIndex = 0;
                }
                using (var cmd = new SqlCommand("SELECT ID_Driver, PolnoeImya FROM grus_Drivers", conn))
                {
                    var dt = new DataTable();
                    new SqlDataAdapter(cmd).Fill(dt);
                    CmbDriver.ItemsSource = dt.DefaultView;
                }
                using (var cmd = new SqlCommand("SELECT ID_Status, Name FROM grus_Statuses", conn))
                {
                    var dt = new DataTable();
                    new SqlDataAdapter(cmd).Fill(dt);
                    CmbNewStatus.ItemsSource = dt.DefaultView;
                }
            }
        }

        private void Load()
        {
            string sql = @"SELECT o.ID_Order, u.PolnoeImya AS [Заказчик], d.PolnoeImya AS [Водитель], 
                                  c.GosNomer AS [Авто], o.AdresPodachi, o.AdresNaznacheniya, 
                                  o.VesGruza, o.DataVremya, o.Stoimost, s.Name AS [Статус],
                                  o.ID_Status
                           FROM grus_Orders o
                           JOIN grus_Customers u ON u.ID_Customer = o.ID_Customer
                           LEFT JOIN grus_Drivers d ON d.ID_Driver = o.ID_Driver
                           LEFT JOIN grus_Cars c ON c.ID_Car = o.ID_Car
                           JOIN grus_Statuses s ON s.ID_Status = o.ID_Status
                           WHERE 1=1 ";

            if (!string.IsNullOrWhiteSpace(TxtSearch.Text))
                sql += " AND (u.PolnoeImya LIKE @s OR o.AdresPodachi LIKE @s OR o.AdresNaznacheniya LIKE @s) ";

            if (CmbStatus.SelectedValue != null && CmbStatus.SelectedValue != DBNull.Value)
                sql += " AND o.ID_Status = @st ";

            sql += " ORDER BY o.ID_Order DESC ";

            using (var conn = new SqlConnection(ConnStr))
            using (var cmd = new SqlCommand(sql, conn))
            {
                cmd.Parameters.AddWithValue("@s", "%" + TxtSearch.Text + "%");
                if (CmbStatus.SelectedValue != null && CmbStatus.SelectedValue != DBNull.Value)
                    cmd.Parameters.AddWithValue("@st", CmbStatus.SelectedValue);
                conn.Open();
                var dt = new DataTable();
                new SqlDataAdapter(cmd).Fill(dt);
                GridOrders.ItemsSource = dt.DefaultView;
            }
        }

        private void Search_Click(object sender, RoutedEventArgs e) => Load();

        private void Reset_Click(object sender, RoutedEventArgs e)
        {
            TxtSearch.Clear();
            CmbStatus.SelectedIndex = 0;
            Load();
        }

        private void GridOrders_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (GridOrders.SelectedItem == null) return;
            DataRowView row = (DataRowView)GridOrders.SelectedItem;
            TxtOrderId.Text = row["ID_Order"].ToString();
            CmbFreeCars.ItemsSource = null;
        }

        private void CmbDriver_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (CmbDriver.SelectedValue == null) return;
            
            using (var conn = new SqlConnection(ConnStr))
            using (var cmd = new SqlCommand("SELECT ID_Car, Marka + ' (' + GosNomer + ')' AS DisplayName FROM grus_Cars WHERE ID_Car = (SELECT ID_Car FROM grus_Drivers WHERE ID_Driver = @d)", conn))
            {
                cmd.Parameters.AddWithValue("@d", CmbDriver.SelectedValue);
                conn.Open();
                var dt = new DataTable();
                new SqlDataAdapter(cmd).Fill(dt);
                
                if (dt.Rows.Count > 0) 
                {
                    CmbFreeCars.ItemsSource = dt.DefaultView;
                    CmbFreeCars.SelectedIndex = 0;
                }
            }
        }

        private void FindFreeCars_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(TxtOrderId.Text)) 
            { 
                MessageBox.Show("Сначала выберите заявку из таблицы!"); 
                return; 
            }
            int orderId = int.Parse(TxtOrderId.Text);

            using (var conn = new SqlConnection(ConnStr))
            {
                conn.Open();

                DateTime targetDate;
                using (var cmd = new SqlCommand("SELECT DataVremya FROM grus_Orders WHERE ID_Order = @id", conn))
                {
                    cmd.Parameters.AddWithValue("@id", orderId);
                    object o = cmd.ExecuteScalar();
                    if (o == null) { MessageBox.Show("Заявка не найдена"); return; }
                    targetDate = (DateTime)o;
                }

                string sql = @"
                    SELECT c.ID_Car, c.Marka + ' (' + c.GosNomer + ') - ' + CAST(c.Gruzopodemnost AS NVARCHAR) + ' кг' AS DisplayName
                    FROM grus_Cars c
                    WHERE NOT EXISTS (
                        SELECT 1 
                        FROM grus_Orders o
                        JOIN grus_Statuses s ON s.ID_Status = o.ID_Status
                        WHERE o.ID_Car = c.ID_Car 
                          AND s.Name NOT IN (N'выполнена', N'отменена')
                          AND ABS(DATEDIFF(MINUTE, o.DataVremya, @dt)) < 120
                    )";

                using (var cmd = new SqlCommand(sql, conn))
                {
                    cmd.Parameters.AddWithValue("@dt", targetDate);
                    var dt = new DataTable();
                    new SqlDataAdapter(cmd).Fill(dt);
                    
                    if (dt.Rows.Count == 0)
                    {
                        CmbFreeCars.ItemsSource = null;
                        MessageBox.Show($"На {targetDate:dd.MM.yyyy HH:mm} свободных машин не найдено (все заняты).", "Поиск", MessageBoxButton.OK, MessageBoxImage.Information);
                    }
                    else
                    {
                        CmbFreeCars.ItemsSource = dt.DefaultView;
                        CmbFreeCars.SelectedIndex = 0;
                        MessageBox.Show($"Найдено свободных машин: {dt.Rows.Count}", "Успех", MessageBoxButton.OK, MessageBoxImage.Information);
                    }
                }
            }
        }

        private void SaveChanges_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(TxtOrderId.Text)) { MessageBox.Show("Выберите заявку"); return; }
            int id = int.Parse(TxtOrderId.Text);
            
            int? driverId = CmbDriver.SelectedValue as int?;
            int? statusId = CmbNewStatus.SelectedValue as int?;
            int? carId = CmbFreeCars.SelectedValue as int?;

            using (var conn = new SqlConnection(ConnStr))
            {
                conn.Open();

                if (statusId != null)
                {
                    string currentStatus;
                    using (var cmd = new SqlCommand("SELECT s.Name FROM grus_Orders o JOIN grus_Statuses s ON s.ID_Status = o.ID_Status WHERE o.ID_Order = @id", conn))
                    {
                        cmd.Parameters.AddWithValue("@id", id);
                        currentStatus = cmd.ExecuteScalar()?.ToString();
                    }

                    string newStatus;
                    using (var cmd = new SqlCommand("SELECT Name FROM grus_Statuses WHERE ID_Status = @sid", conn))
                    {
                        cmd.Parameters.AddWithValue("@sid", statusId);
                        newStatus = cmd.ExecuteScalar()?.ToString();
                    }

                    if ((currentStatus == "выполнена" || currentStatus == "отменена") && newStatus == "новая")
                    {
                        MessageBox.Show("Нельзя вернуть заявку в статус 'новая', если она уже выполнена или отменена!", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                        return;
                    }
                }

                if (driverId != null || carId != null)
                {
                    decimal ves = 0, gruz = 0;
                    
                    int checkCarId = carId ?? 0;
                    if (driverId != null && carId == null)
                    {
                        using (var cmd = new SqlCommand("SELECT ID_Car FROM grus_Drivers WHERE ID_Driver = @d", conn))
                        {
                            cmd.Parameters.AddWithValue("@d", driverId);
                            object o = cmd.ExecuteScalar();
                            if (o != null && o != DBNull.Value) checkCarId = (int)o;
                        }
                    }

                    if (checkCarId > 0)
                    {
                        using (var cmd = new SqlCommand("SELECT o.VesGruza, c.Gruzopodemnost FROM grus_Orders o CROSS JOIN grus_Cars c WHERE o.ID_Order = @id AND c.ID_Car = @cid", conn))
                        {
                            cmd.Parameters.AddWithValue("@id", id);
                            cmd.Parameters.AddWithValue("@cid", checkCarId);
                            using (var r = cmd.ExecuteReader())
                            {
                                if (r.Read())
                                {
                                    ves = r["VesGruza"] != DBNull.Value ? Convert.ToDecimal(r["VesGruza"]) : 0;
                                    gruz = r["Gruzopodemnost"] != DBNull.Value ? Convert.ToDecimal(r["Gruzopodemnost"]) : 0;
                                    if (ves > gruz)
                                    {
                                        MessageBox.Show($"Вес груза ({ves} кг) превышает грузоподъемность автомобиля ({gruz} кг)!", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                                        return;
                                    }
                                }
                            }
                        }
                    }
                }

                if (driverId != null)
                {
                    int activeOrders;
                    using (var cmd = new SqlCommand(@"
                        SELECT COUNT(*) FROM grus_Orders o
                        JOIN grus_Statuses s ON s.ID_Status = o.ID_Status
                        WHERE o.ID_Driver = @drv AND o.ID_Order != @id 
                          AND s.Name NOT IN (N'выполнена', N'отменена')", conn))
                    {
                        cmd.Parameters.AddWithValue("@drv", driverId);
                        cmd.Parameters.AddWithValue("@id", id);
                        activeOrders = (int)cmd.ExecuteScalar();
                    }
                    if (activeOrders > 0)
                    {
                        MessageBox.Show("Этот водитель уже назначен на другую активную заявку!", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                        return;
                    }
                }

                using (var cmd = new SqlCommand("UPDATE grus_Orders SET ID_Driver = @d, ID_Status = @s, ID_Car = @c WHERE ID_Order = @id", conn))
                {
                    cmd.Parameters.AddWithValue("@d", (object)driverId ?? DBNull.Value);
                    cmd.Parameters.AddWithValue("@s", (object)statusId ?? DBNull.Value);
                    cmd.Parameters.AddWithValue("@c", (object)carId ?? DBNull.Value);
                    cmd.Parameters.AddWithValue("@id", id);
                    cmd.ExecuteNonQuery();
                }

                using (var cmd = new SqlCommand("INSERT INTO grus_AuditLog (ID_User, Dejstvie, Detali) VALUES (@u, N'изменение_заявки', @det)", conn))
                {
                    cmd.Parameters.AddWithValue("@u", _win.CurrentUserId);
                    cmd.Parameters.AddWithValue("@det", $"Order {id}, Driver {driverId}, Car {carId}, Status {statusId}");
                    cmd.ExecuteNonQuery();
                }
            }
            MessageBox.Show("Заявка обновлена");
            Load();
        }
    }
}