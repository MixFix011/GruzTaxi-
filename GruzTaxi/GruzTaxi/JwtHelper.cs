using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;
using System.Web.Script.Serialization;

namespace GruzTaxi
{
    public static class JwtHelper
    {
        private const string Secret = "GruzTaxi_SuperSecret_Key_2026_ChangeMe";

        public static string CreateToken(int userId, string login, string role, int expiresMinutes = 60)
        {
            var header = new Dictionary<string, object> { { "alg", "HS256" }, { "typ", "JWT" } };
            long exp = DateTimeOffset.UtcNow.AddMinutes(expiresMinutes).ToUnixTimeSeconds();
            var payload = new Dictionary<string, object>
            {
                { "sub", userId }, { "login", login }, { "role", role }, { "exp", exp }
            };

            var js = new JavaScriptSerializer();
            string h = Base64Url(Encoding.UTF8.GetBytes(js.Serialize(header)));
            string p = Base64Url(Encoding.UTF8.GetBytes(js.Serialize(payload)));
            string signature = Sign(h + "." + p);
            return h + "." + p + "." + signature;
        }

        public static bool TryValidate(string token, out int userId, out string role)
        {
            userId = 0; role = null;
            if (string.IsNullOrWhiteSpace(token)) return false;

            var parts = token.Split('.');
            if (parts.Length != 3) return false;

            string expected = Sign(parts[0] + "." + parts[1]);
            if (!SlowEquals(expected, parts[2])) return false;

            try
            {
                var js = new JavaScriptSerializer();
                var payload = js.Deserialize<Dictionary<string, object>>(
                    Encoding.UTF8.GetString(Base64UrlDecode(parts[1])));

                long exp = Convert.ToInt64(payload["exp"]);
                if (DateTimeOffset.UtcNow.ToUnixTimeSeconds() > exp) return false;

                userId = Convert.ToInt32(payload["sub"]);
                role = payload["role"]?.ToString();
                return true;
            }
            catch { return false; }
        }

        private static string Sign(string data)
        {
            using (var hmac = new HMACSHA256(Encoding.UTF8.GetBytes(Secret)))
                return Base64Url(hmac.ComputeHash(Encoding.UTF8.GetBytes(data)));
        }

        private static string Base64Url(byte[] bytes) =>
            Convert.ToBase64String(bytes).TrimEnd('=').Replace('+', '-').Replace('/', '_');

        private static byte[] Base64UrlDecode(string s)
        {
            s = s.Replace('-', '+').Replace('_', '/');
            switch (s.Length % 4)
            {
                case 2: s += "=="; break;
                case 3: s += "="; break;
            }
            return Convert.FromBase64String(s);
        }

        private static bool SlowEquals(string a, string b)
        {
            if (a.Length != b.Length) return false;
            int diff = 0;
            for (int i = 0; i < a.Length; i++) diff |= a[i] ^ b[i];
            return diff == 0;
        }
    }
}