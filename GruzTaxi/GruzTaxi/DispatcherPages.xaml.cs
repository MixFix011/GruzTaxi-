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
using GruzTaxi.DispatcherPages;

namespace GruzTaxi
{
    /// <summary>
    /// Логика взаимодействия для DispatcherWindow.xaml
    /// </summary>
    public partial class DispatcherWindow : Window
    {
        public int CurrentUserId { get; }
        public string CurrentUserName { get; }

        public DispatcherWindow(int userId, string userName)
        {
            InitializeComponent();
            CurrentUserId = userId;
            CurrentUserName = userName;
            TxtUserName.Text = userName;

            BtnOrders.Tag = "Active";

            // ИЗМЕНЕНО: Теперь при входе открывается WelcomePage
            MainFrame.Navigate(new WelcomePage(this));
        }

        private void Nav_Click(object sender, RoutedEventArgs e)
        {
            BtnOrders.Tag = "Orders";
            BtnDrivers.Tag = "Drivers";
            BtnCars.Tag = "Cars";
            BtnTariffs.Tag = "Tariffs";
            BtnCargoTypes.Tag = "CargoTypes";
            BtnReports.Tag = "Reports";
            BtnAudit.Tag = "Audit";
            BtnChangePass.Tag = "ChangePass";

            Button btn = sender as Button;
            string originalTag = btn.Tag.ToString();

            if (originalTag != "Logout")
                btn.Tag = "Active";

            switch (originalTag)
            {
                case "Orders": MainFrame.Navigate(new OrdersPage(this)); break;
                case "Drivers": MainFrame.Navigate(new DriversPage(this)); break;
                case "Cars": MainFrame.Navigate(new CarsPage(this)); break;
                case "Tariffs": MainFrame.Navigate(new TariffsPage(this)); break;
                case "CargoTypes": MainFrame.Navigate(new CargoTypesPage(this)); break;
                case "Reports": MainFrame.Navigate(new ReportsPage(this)); break;
                case "Audit": MainFrame.Navigate(new AuditPage(this)); break;
                case "ChangePass": MainFrame.Navigate(new ChangePasswordPage(this)); break;
                case "Logout": new MainWindow().Show(); Close(); break;
            }
        }
    }
}