using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace Pofi.Logic.Services
{
    /// <summary>Sunucudan gelen satır listesi. Tarihe benzeyen yazı yazı kalır (28 Aralık 2026: bir mesajın metni yalnız tarihse başka biçimde görünüyordu).</summary>
    public static class JsonRows
    {
        public static JArray Read(string json)
        {
            using (var reader = new JsonTextReader(new System.IO.StringReader(json ?? "")) { DateParseHandling = DateParseHandling.None })
                return JArray.Load(reader);
        }
    }
}
