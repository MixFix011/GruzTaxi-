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
using GruzTaxi.CustomerPages;

namespace GruzTaxi
{
    /// <summary>
    /// Логика взаимодействия для CustomerWindow.xaml
    /// </summary>
    public partial class CustomerWindow : Window
    {
        public int CurrentUserId { get; }
        public string CurrentUserName { get; }

        public CustomerWindow(int userId, string userName)
        {
            InitializeComponent();
            CurrentUserId = userId;
            CurrentUserName = userName;
            TxtUserName.Text = userName;

            BtnMyOrders.Tag = "Active";

            MainFrame.Navigate(new WelcomePage(this));
        }

        private void Nav_Click(object sender, RoutedEventArgs e)
        {
            BtnMyOrders.Tag = "MyOrders";
            BtnNewOrder.Tag = "NewOrder";
            BtnChangePass.Tag = "ChangePass";

            Button btn = sender as Button;
            string originalTag = btn.Tag.ToString();

            if (originalTag != "Logout")
                btn.Tag = "Active";

            switch (originalTag)
            {
                case "MyOrders": MainFrame.Navigate(new MyOrdersPage(this)); break;
                case "NewOrder": MainFrame.Navigate(new NewOrderPage(this)); break;
                case "ChangePass": MainFrame.Navigate(new ChangePasswordPage(this)); break;
                case "Logout": new MainWindow().Show(); Close(); break;
            }
        }
    }
}