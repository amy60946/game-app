using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using Newtonsoft.Json;
using NUnit.Framework;
using Pofi.Logic.Data;
using Pofi.Logic.Services;
using Pofi.Logic.Services.Supabase;
using Pofi.Logic.State;

namespace Pofi.Tests.Logic
{
    /// <summary>
    /// Zorlama (27 Aralık 2026, Oguz: "her fonksiyon en az bir kez tetiklensin, sonucu okunsun"): sunucu servisinin HER işlevi bozuk, boş, yarım ve
    /// yanlış türde yanıtlarla çağrılır. Oyunu düşürecek türde hata (boş başvuru, dizin, dönüşüm) çıkmamalı; yanıtı anlaşılmayan satın alma geri alınmamalı.
    /// </summary>
    public class ReplyFuzzTests
    {
        private static readonly string[] Bodies =
        {
            null, "", " ", "null", "true", "0", "\"\"", "[]", "{}", "[null]", "[[]]", "[{}]", "[1,\"a\",null,{}]", "{\"ok\":null}", "{\"ok\":\"evet\"}", "{\"ok\":true}", "{\"ok\":false}",
            "{\"ok\":true,\"balance\":null,\"coins\":null}", "{\"error\":{\"code\":1}}", "<html><body>Giriş yapın</body></html>", "{\"balance\":12,", "[{\"task_id\":null,\"date\":null}]",
            "[{\"task_id\":\"t\",\"date\":\"2026\"}]", "{\"code\":\"PGRST202\",\"message\":null,\"hint\":null}", "{\"access_token\":null,\"user\":null}", "\u0000\ufffd", "[" + "{\"id\":1},",
        };

        private sealed class Junk : IHttp
        {
            public int Status; public string Body; public int Calls;
            public Task<HttpReply> SendAsync(string method, string url, IDictionary<string, string> headers, string body, CancellationToken ct)
            { Calls++; return Task.FromResult(new HttpReply { Status = Status, Body = Body }); }
        }

        /// <summary>Çağıranların yakalayıp "sonra yeniden dene" saydığı hatalar; ötekiler kodun kendi hatasıdır.</summary>
        private static bool Expected(Exception e) => e is OperationCanceledException || e is JsonException || e is InvalidCastException && e.StackTrace.Contains("Newtonsoft");

        private static object Sample(ParameterInfo p)
        {
            var t = p.ParameterType;
            if (t == typeof(string)) return p.Name.IndexOf("key", StringComparison.OrdinalIgnoreCase) >= 0 ? "t1|2026-12-27" : p.Name.IndexOf("date", StringComparison.OrdinalIgnoreCase) >= 0 ? "2026-12-27" : p.Name == "code" ? "ABC123" : "x1";
            if (t == typeof(CancellationToken)) return CancellationToken.None;
            if (t.IsValueType) return Activator.CreateInstance(t);
            if (t.IsArray) return Array.CreateInstance(t.GetElementType(), 0);
            if (t.IsGenericType && typeof(IEnumerable).IsAssignableFrom(t)) return Activator.CreateInstance(typeof(List<>).MakeGenericType(t.GetGenericArguments()[0]));
            return t.GetConstructor(Type.EmptyTypes) != null ? Activator.CreateInstance(t) : null;
        }

        [Test]
        public async Task Sunucunun_her_islevi_bozuk_yanitta_oyunu_dusurmez()
        {
            var bad = new List<string>(); var tried = new HashSet<string>();
            foreach (var status in new[] { 0, 200, 204, 400, 401, 403, 404, 408, 409, 429, 500, 503 })
                foreach (var body in Bodies)
                {
                    var http = new Junk { Status = status, Body = body };
                    var targets = new object[] { new SupabaseGameService("https://p.supabase.co", "ANON", http, () => "TOKEN", new MemorySecureStore()) };
                    foreach (var svc in targets)
                        foreach (var m in svc.GetType().GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly).Where(x => typeof(Task).IsAssignableFrom(x.ReturnType)))
                        {
                            tried.Add(m.Name);
                            try { await (Task)m.Invoke(svc, m.GetParameters().Select(Sample).ToArray()); }
                            catch (Exception e)
                            {
                                var real = e is TargetInvocationException && e.InnerException != null ? e.InnerException : e;
                                if (!Expected(real)) bad.Add($"{m.Name} {status} {body}: {real.GetType().Name} {real.Message}");
                            }
                        }
                }
            Assert.Greater(tried.Count, 20, string.Join(",", tried));
            Assert.IsEmpty(bad, string.Join("\n", bad.GroupBy(x => x.Split(' ')[0]).Select(g => g.Count() + "× " + g.First())));
        }

        /// <summary>Otel ya da okul ağının araya soktuğu sayfa "reddedildi" sayılmaz: alınan eşya ve hoş geldin incisi kaybolmaz.</summary>
        [Test]
        public async Task Yaniti_anlasilmayan_satin_alma_kuyrukta_kalir()
        {
            foreach (var body in Bodies.Where(b => b == null || !b.Contains("\"ok\":true") && !b.Contains("\"ok\":false")))
            {
                var svc = new SupabaseGameService("https://p.supabase.co", "ANON", new Junk { Status = 200, Body = body }, () => "TOKEN", new MemorySecureStore());
                Assert.AreEqual(ServiceError.Network, (await svc.SpendAsync("tx", "hat_straw", 1)).Error, body);
                Assert.AreEqual(ServiceError.Network, (await svc.ClaimWelcomeAsync()).Error, body);
            }
        }
    }
}
