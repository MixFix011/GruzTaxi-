using System;
using System.Collections.Generic;
using System.Data.SqlClient;
using System.IO;
using System.Net;
using System.Text;
using System.Threading.Tasks;
using System.Web.Script.Serialization;

namespace GruzTaxi
{
    public static class ApiServer
    {
        private const string ConnStr = "Server=stud-mssql.sttec.yar.ru,38325;Database=user47_db;User Id=user47_db;Password=user47;TrustServerCertificate=true;";
        private static HttpListener _listener;

        public static void Start()
        {
            _listener = new HttpListener();
            _listener.Prefixes.Add("http://localhost:8080/");
            _listener.Start();
            _ = Task.Run(() => Loop());
        }

        private static async Task Loop()
        {
            while (true)
            {
                var ctx = await _listener.GetContextAsync();
                _ = Task.Run(() => Handle(ctx));
            }
        }

        private static void Handle(HttpListenerContext ctx)
        {
            var req = ctx.Request;
            var res = ctx.Response;
            res.ContentEncoding = Encoding.UTF8;

            bool isBrowser = req.UserAgent != null && (req.UserAgent.Contains("Mozilla") || req.UserAgent.Contains("Chrome"));
            string sessionUser = GetCookie(req, "session_user");

            string json = "{\"error\":\"not found\"}";
            int status = 404;

            try
            {
                if (isBrowser && req.HttpMethod == "GET" && req.Url.AbsolutePath == "/login")
                {
                    res.ContentType = "text/html";
                    res.StatusCode = 200;
                    byte[] htmlBytes = Encoding.UTF8.GetBytes(GetLoginFormHtml());
                    res.OutputStream.Write(htmlBytes, 0, htmlBytes.Length);
                    res.Close();
                    return;
                }

                if (isBrowser && req.HttpMethod == "POST" && req.Url.AbsolutePath == "/login")
                {
                    string body;
                    using (var reader = new StreamReader(req.InputStream, req.ContentEncoding))
                        body = reader.ReadToEnd();

                    var dict = new Dictionary<string, string>();
                    foreach (var pair in body.Split('&'))
                    {
                        var parts = pair.Split('=');
                        if (parts.Length == 2)
                            dict[Uri.UnescapeDataString(parts[0])] = Uri.UnescapeDataString(parts[1].Replace("+", " "));
                    }

                    string login = dict.ContainsKey("login") ? dict["login"] : "";
                    string password = dict.ContainsKey("password") ? dict["password"] : "";

                    var user = FindUserByLogin(login);
                    if (user != null && (user.Value.hash.Contains(":") ? PasswordHelper.Verify(password, user.Value.hash) : user.Value.hash == password))
                    {
                        res.Headers.Add("Set-Cookie", $"session_user={login}; Path=/");
                        res.StatusCode = 302;
                        res.Redirect("/order");
                        res.Close();
                        return;
                    }
                    else
                    {
                        res.ContentType = "text/html";
                        byte[] htmlBytes = Encoding.UTF8.GetBytes(GetLoginFormHtml("Неверный логин или пароль"));
                        res.OutputStream.Write(htmlBytes, 0, htmlBytes.Length);
                        res.Close();
                        return;
                    }
                }

                if (isBrowser && req.HttpMethod == "GET" && req.Url.AbsolutePath == "/register")
                {
                    res.ContentType = "text/html";
                    res.StatusCode = 200;
                    byte[] htmlBytes = Encoding.UTF8.GetBytes(GetRegisterFormHtml());
                    res.OutputStream.Write(htmlBytes, 0, htmlBytes.Length);
                    res.Close();
                    return;
                }

                if (isBrowser && req.HttpMethod == "POST" && req.Url.AbsolutePath == "/register")
                {
                    string body;
                    using (var reader = new StreamReader(req.InputStream, req.ContentEncoding))
                        body = reader.ReadToEnd();

                    var dict = new Dictionary<string, string>();
                    foreach (var pair in body.Split('&'))
                    {
                        var parts = pair.Split('=');
                        if (parts.Length == 2)
                            dict[Uri.UnescapeDataString(parts[0])] = Uri.UnescapeDataString(parts[1].Replace("+", " "));
                    }

                    string fullName = dict.ContainsKey("fullname") ? dict["fullname"] : "";
                    string phone = dict.ContainsKey("phone") ? dict["phone"] : "";
                    string email = dict.ContainsKey("email") ? dict["email"] : "";
                    string address = dict.ContainsKey("address") ? dict["address"] : "";
                    string login = dict.ContainsKey("login") ? dict["login"] : "";
                    string password = dict.ContainsKey("password") ? dict["password"] : "";

                    if (string.IsNullOrWhiteSpace(login) || string.IsNullOrWhiteSpace(password) || string.IsNullOrWhiteSpace(fullName))
                    {
                        res.ContentType = "text/html";
                        byte[] err = Encoding.UTF8.GetBytes(GetRegisterFormHtml("Заполните ФИО, логин и пароль"));
                        res.OutputStream.Write(err, 0, err.Length);
                        res.Close();
                        return;
                    }

                    if (FindUserByLogin(login) != null)
                    {
                        res.ContentType = "text/html";
                        byte[] err = Encoding.UTF8.GetBytes(GetRegisterFormHtml("Пользователь с таким логином уже существует"));
                        res.OutputStream.Write(err, 0, err.Length);
                        res.Close();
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
                                if (o == null) throw new Exception("Роль не найдена");
                                roleId = (int)o;
                            }

                            int userId;
                            using (var cmd = new SqlCommand("INSERT INTO grus_Users (Login, PasswordHash, RoleId, PolnoeImya) OUTPUT INSERTED.ID_User VALUES (@l, @p, @r, @f)", conn))
                            {
                                cmd.Parameters.AddWithValue("@l", login);
                                cmd.Parameters.AddWithValue("@p", PasswordHelper.Hash(password));
                                cmd.Parameters.AddWithValue("@r", roleId);
                                cmd.Parameters.AddWithValue("@f", fullName);
                                userId = (int)cmd.ExecuteScalar();
                            }

                            using (var cmd = new SqlCommand("INSERT INTO grus_Customers (ID_User, PolnoeImya, Telefon, Email, Adres) VALUES (@u, @f, @t, @e, @a)", conn))
                            {
                                cmd.Parameters.AddWithValue("@u", userId);
                                cmd.Parameters.AddWithValue("@f", fullName);
                                cmd.Parameters.AddWithValue("@t", string.IsNullOrWhiteSpace(phone) ? (object)DBNull.Value : phone);
                                cmd.Parameters.AddWithValue("@e", string.IsNullOrWhiteSpace(email) ? (object)DBNull.Value : email);
                                cmd.Parameters.AddWithValue("@a", string.IsNullOrWhiteSpace(address) ? (object)DBNull.Value : address);
                                cmd.ExecuteNonQuery();
                            }
                        }

                        res.Headers.Add("Set-Cookie", $"session_user={login}; Path=/");
                        res.StatusCode = 302;
                        res.Redirect("/order");
                        res.Close();
                        return;
                    }
                    catch (Exception ex)
                    {
                        res.ContentType = "text/html";
                        byte[] err = Encoding.UTF8.GetBytes(GetRegisterFormHtml("Ошибка: " + ex.Message));
                        res.OutputStream.Write(err, 0, err.Length);
                        res.Close();
                        return;
                    }
                }

                if (isBrowser && req.HttpMethod == "GET" && (req.Url.AbsolutePath == "/order" || req.Url.AbsolutePath == "/"))
                {
                    if (string.IsNullOrEmpty(sessionUser))
                    {
                        res.StatusCode = 302;
                        res.Redirect("/login");
                        res.Close();
                        return;
                    }
                    res.ContentType = "text/html";
                    res.StatusCode = 200;
                    byte[] htmlBytes = Encoding.UTF8.GetBytes(GetOrderFormHtml());
                    res.OutputStream.Write(htmlBytes, 0, htmlBytes.Length);
                    res.Close();
                    return;
                }

                if (isBrowser && req.HttpMethod == "POST" && req.Url.AbsolutePath == "/order")
                {
                    if (string.IsNullOrEmpty(sessionUser))
                    {
                        res.StatusCode = 302;
                        res.Redirect("/login");
                        res.Close();
                        return;
                    }

                    string body;
                    using (var reader = new StreamReader(req.InputStream, req.ContentEncoding))
                        body = reader.ReadToEnd();

                    var dict = new Dictionary<string, string>();
                    foreach (var pair in body.Split('&'))
                    {
                        var parts = pair.Split('=');
                        if (parts.Length == 2)
                            dict[Uri.UnescapeDataString(parts[0])] = Uri.UnescapeDataString(parts[1].Replace("+", " "));
                    }

                    string from = dict["from"];
                    string to = dict["to"];
                    decimal weight = decimal.Parse(dict["weight"]);
                    decimal distance = decimal.Parse(dict["distance"]);
                    string dateStr = dict["datetime"];

                    if (DateTime.TryParse(dateStr, out DateTime dt) && dt > DateTime.Now)
                    {
                        int customerId;
                        using (var conn = new SqlConnection(ConnStr))
                        {
                            conn.Open();
                            using (var cmd = new SqlCommand("SELECT ID_Customer FROM grus_Customers c JOIN grus_Users u ON u.ID_User = c.ID_User WHERE u.Login = @l", conn))
                            {
                                cmd.Parameters.AddWithValue("@l", sessionUser);
                                object o = cmd.ExecuteScalar();
                                if (o == null) { res.StatusCode = 500; res.Close(); return; }
                                customerId = (int)o;
                            }
                        }

                        decimal cost = Math.Max(500, distance * 25);

                        using (var conn = new SqlConnection(ConnStr))
                        {
                            conn.Open();
                            using (var cmd = new SqlCommand(
                                "INSERT INTO grus_Orders (ID_Customer, ID_Tariff, ID_CargoType, ID_Status, " +
                                "AdresPodachi, AdresNaznacheniya, VesGruza, DataVremya, Rasstoyanie, Stoimost) " +
                                "VALUES (@c, 1, 1, 1, @from, @to, @w, @dt, @d, @cost)", conn))
                            {
                                cmd.Parameters.AddWithValue("@c", customerId);
                                cmd.Parameters.AddWithValue("@from", from);
                                cmd.Parameters.AddWithValue("@to", to);
                                cmd.Parameters.AddWithValue("@w", weight);
                                cmd.Parameters.AddWithValue("@dt", dt);
                                cmd.Parameters.AddWithValue("@d", distance);
                                cmd.Parameters.AddWithValue("@cost", cost);
                                cmd.ExecuteNonQuery();
                            }
                        }

                        res.ContentType = "text/html";
                        byte[] successBytes = Encoding.UTF8.GetBytes(GetSuccessHtml(cost));
                        res.OutputStream.Write(successBytes, 0, successBytes.Length);
                    }
                    else
                    {
                        res.ContentType = "text/html";
                        byte[] errorBytes = Encoding.UTF8.GetBytes(GetErrorHtml("Дата должна быть в будущем!"));
                        res.OutputStream.Write(errorBytes, 0, errorBytes.Length);
                    }
                    res.Close();
                    return;
                }

                if (isBrowser && req.HttpMethod == "GET" && (req.Url.AbsolutePath == "/api/cars" || req.Url.AbsolutePath == "/api/orders"))
                {
                    if (string.IsNullOrEmpty(sessionUser))
                    {
                        res.StatusCode = 302;
                        res.Redirect("/login");
                        res.Close();
                        return;
                    }

                    res.ContentType = "text/html";
                    res.StatusCode = 200;
                    byte[] htmlBytes = Encoding.UTF8.GetBytes(req.Url.AbsolutePath == "/api/cars" ? GetCarsHtml() : GetOrdersHtml(sessionUser));
                    res.OutputStream.Write(htmlBytes, 0, htmlBytes.Length);
                    res.Close();
                    return;
                }

                if (req.Url.AbsolutePath.StartsWith("/api/"))
                {
                    res.ContentType = "application/json";

                    // ========== POST /api/login — выдача JWT ==========
                    if (req.HttpMethod == "POST" && req.Url.AbsolutePath == "/api/login")
                    {
                        string body;
                        using (var reader = new StreamReader(req.InputStream, req.ContentEncoding))
                            body = reader.ReadToEnd();

                        var js = new JavaScriptSerializer();
                        var dto = js.Deserialize<Dictionary<string, object>>(body);
                        string login = dto.ContainsKey("login") ? dto["login"]?.ToString() : null;
                        string password = dto.ContainsKey("password") ? dto["password"]?.ToString() : null;

                        if (string.IsNullOrWhiteSpace(login) || string.IsNullOrWhiteSpace(password))
                        {
                            json = "{\"error\":\"login and password required\"}";
                            status = 400;
                        }
                        else
                        {
                            var user = FindUserByLogin(login);
                            if (user == null || !(user.Value.hash.Contains(":") ? PasswordHelper.Verify(password, user.Value.hash) : user.Value.hash == password))
                            {
                                json = "{\"error\":\"invalid credentials\"}";
                                status = 401;
                            }
                            else
                            {
                                string token = JwtHelper.CreateToken(user.Value.id, login, user.Value.role);
                                json = "{\"token\":\"" + token + "\",\"userId\":" + user.Value.id + ",\"role\":\"" + user.Value.role + "\"}";
                                status = 200;
                            }
                        }
                    }
                    // ========== GET /api/orders/{id}/status ==========
                    else if (req.HttpMethod == "GET" && req.Url.AbsolutePath.StartsWith("/api/orders/") && req.Url.AbsolutePath.EndsWith("/status"))
                    {
                        if (!TryAuthorize(req, out int uid, out string role, out string err))
                        {
                            json = "{\"error\":\"" + err + "\"}";
                            status = 401;
                        }
                        else
                        {
                            var segments = req.Url.AbsolutePath.Split(new[] { '/' }, StringSplitOptions.RemoveEmptyEntries);
                            if (segments.Length == 4 && int.TryParse(segments[2], out int orderId))
                            {
                                json = GetOrderStatusJson(orderId);
                                status = json.Contains("\"error\"") ? 404 : 200;
                            }
                            else
                            {
                                json = "{\"error\":\"invalid order id\"}";
                                status = 400;
                            }
                        }
                    }
                    else if (!TryAuthorize(req, out int authUid, out string authRole, out string err))
                    {
                        json = "{\"error\":\"" + err + "\"}";
                        status = 401;
                    }
                    else if (req.HttpMethod == "GET" && req.Url.AbsolutePath == "/api/orders")
                    {
                        json = GetOrdersJson();
                        status = 200;
                    }
                    else if (req.HttpMethod == "GET" && req.Url.AbsolutePath == "/api/statuses")
                    {
                        json = GetStatusesJson();
                        status = 200;
                    }
                    else if (req.HttpMethod == "GET" && req.Url.AbsolutePath == "/api/cars")
                    {
                        json = GetCarsJson();
                        status = 200;
                    }
                    else if (req.HttpMethod == "POST" && req.Url.AbsolutePath == "/api/orders")
                    {
                        string body;
                        using (var reader = new StreamReader(req.InputStream, req.ContentEncoding))
                            body = reader.ReadToEnd();

                        var js = new JavaScriptSerializer();
                        var dto = js.Deserialize<Dictionary<string, object>>(body);

                        string from = dto.ContainsKey("from") ? dto["from"]?.ToString() : null;
                        string to = dto.ContainsKey("to") ? dto["to"]?.ToString() : null;
                        decimal weight = dto.ContainsKey("weight") ? Convert.ToDecimal(dto["weight"]) : 0;
                        string dtStr = dto.ContainsKey("datetime") ? dto["datetime"]?.ToString() : null;
                        decimal distance = dto.ContainsKey("distance") ? Convert.ToDecimal(dto["distance"]) : 0;
                        int cargoTypeId = dto.ContainsKey("cargoTypeId") ? Convert.ToInt32(dto["cargoTypeId"]) : 1;

                        if (string.IsNullOrWhiteSpace(from) || string.IsNullOrWhiteSpace(to) || weight <= 0 || string.IsNullOrWhiteSpace(dtStr))
                        {
                            json = "{\"error\":\"from, to, weight, datetime required\"}";
                            status = 400;
                        }
                        else if (!DateTime.TryParse(dtStr, out DateTime dt) || dt <= DateTime.Now)
                        {
                            json = "{\"error\":\"datetime must be in the future\"}";
                            status = 400;
                        }
                        else
                        {
                            try
                            {
                                int orderId = CreateOrder(authUid, from, to, weight, dt, distance, cargoTypeId);
                                json = "{\"id\":" + orderId + ",\"message\":\"created\"}";
                                status = 201;
                            }
                            catch (Exception ex)
                            {
                                json = "{\"error\":\"" + ex.Message.Replace("\"", "'") + "\"}";
                                status = 400;
                            }
                        }
                    }
                    else
                    {
                        json = "{\"error\":\"method not allowed\"}";
                        status = 405;
                    }
                }
            }
            catch (Exception ex)
            {
                json = "{\"error\":\"" + ex.Message.Replace("\"", "'") + "\"}";
                status = 500;
            }

            byte[] finalBuf = Encoding.UTF8.GetBytes(json);
            res.StatusCode = status;
            res.OutputStream.Write(finalBuf, 0, finalBuf.Length);
            res.Close();
        }

        private static string GetOrderStatusJson(int orderId)
        {
            using (var conn = new SqlConnection(ConnStr))
            using (var cmd = new SqlCommand(@"SELECT o.ID_Order, s.Name AS StatusName, o.DataVremya 
                                              FROM grus_Orders o 
                                              JOIN grus_Statuses s ON s.ID_Status = o.ID_Status 
                                              WHERE o.ID_Order = @id", conn))
            {
                cmd.Parameters.AddWithValue("@id", orderId);
                conn.Open();
                using (var r = cmd.ExecuteReader())
                {
                    if (!r.Read()) return "{\"error\":\"order not found\"}";
                    return $"{{\"id\":{r["ID_Order"]},\"status\":\"{r["StatusName"]}\",\"datetime\":\"{((DateTime)r["DataVremya"]):yyyy-MM-ddTHH:mm:ss}\"}}";
                }
            }
        }

        private static string GetCookie(HttpListenerRequest req, string name)
        {
            var cookie = req.Cookies[name];
            return cookie?.Value;
        }

        private static string GetLoginFormHtml(string error = "")
        {
            string errHtml = string.IsNullOrEmpty(error) ? "" : $"<p style='color:red; text-align:center;'>{error}</p>";
            return $@"<html><head><meta charset='utf-8'><title>Вход</title>
<style>body{{font-family:Segoe UI; background:#F3F6FA; padding:40px;}}
.container{{max-width:400px; margin:0 auto; background:white; padding:30px; border-radius:12px; box-shadow:0 4px 15px rgba(0,0,0,0.1);}}
h1{{text-align:center; color:#1B2A41;}} label{{display:block; margin-top:15px;}} 
input{{width:100%; padding:10px; margin-top:5px; border:1px solid #DDD; border-radius:6px;}}
button{{width:100%; margin-top:20px; padding:12px; background:#2563EB; color:white; border:none; border-radius:6px; cursor:pointer;}}
a{{display:block; text-align:center; margin-top:15px; color:#2563EB;}}
</style></head><body><div class='container'><h1>Вход в систему</h1>{errHtml}
<form method='POST' action='/login'>
<label>Логин</label><input type='text' name='login' required>
<label>Пароль</label><input type='password' name='password' required>
<button type='submit'>Войти</button>
</form>
<a href='/register'>Нет аккаунта? Зарегистрироваться</a>
</div></body></html>";
        }

        private static string GetRegisterFormHtml(string error = "")
        {
            string errHtml = string.IsNullOrEmpty(error) ? "" : $"<p style='color:red; text-align:center;'>{error}</p>";
            return $@"<html><head><meta charset='utf-8'><title>Регистрация</title>
<style>body{{font-family:Segoe UI; background:#F3F6FA; padding:40px;}}
.container{{max-width:400px; margin:0 auto; background:white; padding:30px; border-radius:12px; box-shadow:0 4px 15px rgba(0,0,0,0.1);}}
h1{{text-align:center; color:#1B2A41;}} label{{display:block; margin-top:15px;}} 
input{{width:100%; padding:10px; margin-top:5px; border:1px solid #DDD; border-radius:6px;}}
button{{width:100%; margin-top:20px; padding:12px; background:#10B981; color:white; border:none; border-radius:6px; cursor:pointer;}}
a{{display:block; text-align:center; margin-top:15px; color:#2563EB;}}
</style></head><body><div class='container'><h1>Регистрация клиента</h1>{errHtml}
<form method='POST' action='/register'>
<label>ФИО</label><input type='text' name='fullname' required>
<label>Телефон</label><input type='text' name='phone'>
<label>Email</label><input type='email' name='email'>
<label>Адрес</label><input type='text' name='address'>
<label>Логин</label><input type='text' name='login' required>
<label>Пароль</label><input type='password' name='password' required>
<button type='submit'>Зарегистрироваться</button>
</form>
<a href='/login'>Уже есть аккаунт? Войти</a>
</div></body></html>";
        }

        private static string GetSuccessHtml(decimal cost)
        {
            return $@"<html><head><meta charset='utf-8'><style>body{{font-family:Segoe UI; text-align:center; padding-top:100px; background:#F3F6FA;}} h1{{color:#10B981;}} a{{color:#2563EB; text-decoration:none;}}</style></head><body>
<h1>Заказ успешно создан!</h1>
<p>Стоимость перевозки: <b>{cost} руб.</b></p>
<p><a href='/order'>Создать еще один заказ</a></p>
<p><a href='/api/orders'>Посмотреть все заказы</a></p>
<p><a href='/login'>Выйти</a></p>
</body></html>";
        }

        private static string GetErrorHtml(string msg)
        {
            return $@"<html><head><meta charset='utf-8'><style>body{{font-family:Segoe UI; text-align:center; padding-top:100px; background:#F3F6FA;}} h1{{color:#EF4444;}} a{{color:#2563EB; text-decoration:none;}}</style></head><body>
<h1>Ошибка: {msg}</h1><p><a href='/order'>Вернуться назад</a></p></body></html>";
        }

        private static string GetOrderFormHtml()
        {
            return @"<html><head><meta charset='utf-8'><title>Новый заказ</title>
<style>
body { font-family: Segoe UI, sans-serif; background: #F3F6FA; padding: 40px; }
.container { max-width: 500px; margin: 0 auto; background: white; padding: 30px; border-radius: 12px; box-shadow: 0 4px 15px rgba(0,0,0,0.1); }
h1 { text-align: center; color: #1B2A41; margin-bottom: 20px; }
label { display: block; margin-top: 15px; color: #555; font-size: 14px; }
input { width: 100%; padding: 10px; margin-top: 5px; border: 1px solid #DDD; border-radius: 6px; box-sizing: border-box; font-size: 14px; }
button { width: 100%; margin-top: 25px; padding: 12px; background: #2563EB; color: white; border: none; border-radius: 6px; font-size: 16px; cursor: pointer; font-weight: bold; }
button:hover { background: #1D4ED8; }
.nav { text-align: center; margin-top: 20px; }
.nav a { color: #2563EB; text-decoration: none; margin: 0 10px; }
</style></head><body>
<div class='container'>
<h1>Оформление заказа</h1>
<form method='POST' action='/order'>
<label>Адрес подачи</label>
<input type='text' name='from' placeholder='г. Москва, ул. Ленина, 10' required>
<label>Адрес назначения</label>
<input type='text' name='to' placeholder='г. Москва, ул. Гагарина, 5' required>
<label>Вес груза (кг)</label>
<input type='number' name='weight' value='500' required>
<label>Расстояние (км)</label>
<input type='number' name='distance' value='15' required>
<label>Дата и время</label>
<input type='datetime-local' name='datetime' required>
<button type='submit'>Оформить заказ</button>
</form>
<div class='nav'><a href='/api/cars'>Автопарк</a> | <a href='/api/orders'>Мои заказы</a> | <a href='/login'>Выйти</a></div>
</div></body></html>";
        }

        private static string GetCarsHtml()
        {
            var sb = new StringBuilder();
            sb.Append("<html><head><meta charset='utf-8'><title>Автопарк</title><style>body{font-family:Segoe UI; padding:20px; background:#F3F6FA;} table{border-collapse:collapse; width:80%; margin:20px auto; background:white; box-shadow:0 4px 10px rgba(0,0,0,0.1);} th,td{border:1px solid #ddd; padding:12px; text-align:left;} th{background:#1B2A41; color:white;} tr:nth-child(even){background:#f9f9f9;} h1{text-align:center;} a{display:block; text-align:center; margin-top:20px; color:#2563EB;}</style></head><body><h1>Автопарк</h1><table><tr><th>ID</th><th>Марка</th><th>Госномер</th><th>Грузоподъемность</th><th>Тип кузова</th></tr>");
            using (var conn = new SqlConnection(ConnStr))
            using (var cmd = new SqlCommand("SELECT ID_Car, Marka, GosNomer, Gruzopodemnost, ISNULL(TipKuzova, '-') AS TipKuzova FROM grus_Cars", conn))
            {
                conn.Open();
                using (var r = cmd.ExecuteReader())
                {
                    while (r.Read())
                    {
                        sb.AppendFormat("<tr><td>{0}</td><td>{1}</td><td>{2}</td><td>{3}</td><td>{4}</td></tr>", r["ID_Car"], r["Marka"], r["GosNomer"], r["Gruzopodemnost"], r["TipKuzova"]);
                    }
                }
            }
            sb.Append("</table><a href='/order'>← Назад</a></body></html>");
            return sb.ToString();
        }

        private static string GetOrdersHtml(string login)
        {
            var sb = new StringBuilder();
            sb.Append("<html><head><meta charset='utf-8'><title>Мои заявки</title><style>body{font-family:Segoe UI; padding:20px; background:#F3F6FA;} table{border-collapse:collapse; width:90%; margin:20px auto; background:white; box-shadow:0 4px 10px rgba(0,0,0,0.1);} th,td{border:1px solid #ddd; padding:10px; text-align:left; font-size:14px;} th{background:#1B2A41; color:white;} tr:nth-child(even){background:#f9f9f9;} h1{text-align:center;} a{display:block; text-align:center; margin-top:20px; color:#2563EB; text-decoration:none;} .empty{text-align:center; padding:50px; background:white; width:80%; margin:20px auto; border-radius:12px; box-shadow:0 4px 10px rgba(0,0,0,0.1); color:#666; font-size:18px;}</style></head><body><h1>Мои заявки</h1>");

            int rowCount = 0;

            using (var conn = new SqlConnection(ConnStr))
            using (var cmd = new SqlCommand(@"
                SELECT o.ID_Order, o.AdresPodachi, o.AdresNaznacheniya, o.VesGruza, o.Stoimost, o.DataVremya, s.Name AS StatusName
                FROM grus_Orders o
                JOIN grus_Statuses s ON s.ID_Status = o.ID_Status
                JOIN grus_Customers c ON c.ID_Customer = o.ID_Customer
                JOIN grus_Users u ON u.ID_User = c.ID_User
                WHERE u.Login = @login", conn))
            {
                cmd.Parameters.AddWithValue("@login", login);
                conn.Open();
                using (var r = cmd.ExecuteReader())
                {
                    while (r.Read())
                    {
                        if (rowCount == 0)
                        {
                            sb.Append("<table><tr><th>ID</th><th>Откуда</th><th>Куда</th><th>Вес</th><th>Стоимость</th><th>Дата</th><th>Статус</th></tr>");
                        }
                        sb.AppendFormat("<tr><td>{0}</td><td>{1}</td><td>{2}</td><td>{3}</td><td>{4}</td><td>{5:dd.MM.yyyy HH:mm}</td><td>{6}</td></tr>",
                            r["ID_Order"], r["AdresPodachi"], r["AdresNaznacheniya"], r["VesGruza"], r["Stoimost"], r["DataVremya"], r["StatusName"]);
                        rowCount++;
                    }
                }
            }

            if (rowCount > 0)
            {
                sb.Append("</table>");
            }
            else
            {
                sb.Append("<div class='empty'>У вас пока нет заказов. <br><br><a href='/order' style='display:inline-block; padding:10px 20px; background:#2563EB; color:white; border-radius:6px; text-decoration:none;'>Создать первый заказ</a></div>");
            }

            sb.Append("<a href='/order'>← Назад</a></body></html>");
            return sb.ToString();
        }

        private static bool TryAuthorize(HttpListenerRequest req, out int userId, out string role, out string error)
        {
            userId = 0; role = null; error = null;
            string header = req.Headers["Authorization"];
            if (string.IsNullOrWhiteSpace(header) || !header.StartsWith("Bearer "))
            {
                error = "missing or invalid Authorization header";
                return false;
            }
            string token = header.Substring("Bearer ".Length).Trim();
            if (!JwtHelper.TryValidate(token, out userId, out role))
            {
                error = "invalid or expired token";
                return false;
            }
            return true;
        }

        private static (int id, string hash, string role)? FindUserByLogin(string login)
        {
            using (var conn = new SqlConnection(ConnStr))
            using (var cmd = new SqlCommand(
                "SELECT u.ID_User, u.PasswordHash, r.Name AS RoleName FROM grus_Users u JOIN grus_Roles r ON r.RoleId = u.RoleId WHERE u.Login = @l", conn))
            {
                cmd.Parameters.AddWithValue("@l", login);
                conn.Open();
                using (var r = cmd.ExecuteReader())
                {
                    if (!r.Read()) return null;
                    return ((int)r["ID_User"], r["PasswordHash"].ToString(), r["RoleName"].ToString());
                }
            }
        }

        private static int CreateOrder(int userId, string from, string to, decimal weight, DateTime dt, decimal distance, int cargoTypeId)
        {
            using (var conn = new SqlConnection(ConnStr))
            {
                conn.Open();
                int customerId;
                using (var cmd = new SqlCommand("SELECT ID_Customer FROM grus_Customers WHERE ID_User = @u", conn))
                {
                    cmd.Parameters.AddWithValue("@u", userId);
                    object o = cmd.ExecuteScalar();
                    if (o == null) throw new Exception("customer profile not found for this user");
                    customerId = (int)o;
                }

                int tariffId;
                decimal cenaZaKm, minStoimost;
                using (var cmd = new SqlCommand("SELECT TOP 1 ID_Tariff, CenaZaKm, MinimalnayaStoimost FROM grus_Tariffs WHERE ID_CargoType = @ct ORDER BY ID_Tariff", conn))
                {
                    cmd.Parameters.AddWithValue("@ct", cargoTypeId);
                    using (var r = cmd.ExecuteReader())
                    {
                        if (!r.Read()) throw new Exception("tariff not found for cargo type");
                        tariffId = (int)r["ID_Tariff"];
                        cenaZaKm = Convert.ToDecimal(r["CenaZaKm"]);
                        minStoimost = Convert.ToDecimal(r["MinimalnayaStoimost"]);
                    }
                }

                decimal cost = Math.Max(minStoimost, distance * cenaZaKm);

                using (var cmd = new SqlCommand("INSERT INTO grus_Orders (ID_Customer, ID_Tariff, ID_CargoType, ID_Status, AdresPodachi, AdresNaznacheniya, VesGruza, DataVremya, Rasstoyanie, Stoimost) OUTPUT INSERTED.ID_Order VALUES (@c, @t, @ct, 1, @from, @to, @w, @dt, @d, @cost)", conn))
                {
                    cmd.Parameters.AddWithValue("@c", customerId);
                    cmd.Parameters.AddWithValue("@t", tariffId);
                    cmd.Parameters.AddWithValue("@ct", cargoTypeId);
                    cmd.Parameters.AddWithValue("@from", from);
                    cmd.Parameters.AddWithValue("@to", to);
                    cmd.Parameters.AddWithValue("@w", weight);
                    cmd.Parameters.AddWithValue("@dt", dt);
                    cmd.Parameters.AddWithValue("@d", distance);
                    cmd.Parameters.AddWithValue("@cost", cost);
                    return (int)cmd.ExecuteScalar();
                }
            }
        }

        private static string GetOrdersJson()
        {
            var sb = new StringBuilder();
            sb.Append("[");
            bool first = true;
            using (var conn = new SqlConnection(ConnStr))
            using (var cmd = new SqlCommand(@"SELECT o.ID_Order, o.AdresPodachi, o.AdresNaznacheniya, o.VesGruza, o.Stoimost, o.DataVremya, s.Name AS StatusName FROM grus_Orders o JOIN grus_Statuses s ON s.ID_Status = o.ID_Status", conn))
            {
                conn.Open();
                using (var r = cmd.ExecuteReader())
                {
                    while (r.Read())
                    {
                        if (!first) sb.Append(",");
                        first = false;
                        sb.AppendFormat("{{\"id\":{0},\"from\":\"{1}\",\"to\":\"{2}\",\"weight\":{3},\"cost\":{4},\"datetime\":\"{5:yyyy-MM-ddTHH:mm:ss}\",\"status\":\"{6}\"}}", r["ID_Order"], r["AdresPodachi"].ToString().Replace("\"", "'"), r["AdresNaznacheniya"].ToString().Replace("\"", "'"), r["VesGruza"], r["Stoimost"], r["DataVremya"], r["StatusName"]);
                    }
                }
            }
            sb.Append("]");
            return sb.ToString();
        }

        private static string GetStatusesJson()
        {
            var sb = new StringBuilder();
            sb.Append("[");
            bool first = true;
            using (var conn = new SqlConnection(ConnStr))
            using (var cmd = new SqlCommand("SELECT ID_Status, Name FROM grus_Statuses", conn))
            {
                conn.Open();
                using (var r = cmd.ExecuteReader())
                {
                    while (r.Read())
                    {
                        if (!first) sb.Append(",");
                        first = false;
                        sb.AppendFormat("{{\"id\":{0},\"name\":\"{1}\"}}", r["ID_Status"], r["Name"]);
                    }
                }
            }
            sb.Append("]");
            return sb.ToString();
        }

        private static string GetCarsJson()
        {
            var sb = new StringBuilder();
            sb.Append("[");
            bool first = true;
            using (var conn = new SqlConnection(ConnStr))
            using (var cmd = new SqlCommand("SELECT ID_Car, Marka, GosNomer, Gruzopodemnost, ISNULL(TipKuzova, '') AS TipKuzova FROM grus_Cars", conn))
            {
                conn.Open();
                using (var r = cmd.ExecuteReader())
                {
                    while (r.Read())
                    {
                        if (!first) sb.Append(",");
                        first = false;
                        sb.AppendFormat("{{\"id\":{0},\"marka\":\"{1}\",\"gosnomer\":\"{2}\",\"gruzopodemnost\":{3},\"tipKuzova\":\"{4}\"}}", r["ID_Car"], r["Marka"].ToString().Replace("\"", "'"), r["GosNomer"].ToString().Replace("\"", "'"), r["Gruzopodemnost"], r["TipKuzova"].ToString().Replace("\"", "'"));
                    }
                }
            }
            sb.Append("]");
            return sb.ToString();
        }
    }
}