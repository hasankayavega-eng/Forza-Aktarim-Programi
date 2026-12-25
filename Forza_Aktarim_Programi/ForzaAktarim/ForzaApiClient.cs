using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Net;
using System.Net.Security;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using TrendyolProduct.Models;

namespace TrendyolProduct
{
    /// <summary>
    /// Forza API HTTP yanıt modeli
    /// </summary>
    public class ForzaApiResponse
    {
        public bool Success { get; set; }
        public int StatusCode { get; set; }
        public string StatusDescription { get; set; }
        public string ResponseBody { get; set; }
        public string ErrorMessage { get; set; }
        public long ElapsedMilliseconds { get; set; }

        public string GetFormattedJson()
        {
            if (string.IsNullOrWhiteSpace(ResponseBody))
                return string.Empty;
            try
            {
                var parsedJson = JsonConvert.DeserializeObject(ResponseBody);
                return JsonConvert.SerializeObject(parsedJson, Formatting.Indented);
            }
            catch
            {
                return ResponseBody;
            }
        }
    }

    /// <summary>
    /// Forza API Login yanıt modeli
    /// </summary>
    public class ForzaLoginResult
    {
        public bool Success { get; set; }
        public string Token { get; set; }
        public DateTime? Expiration { get; set; }
        public string Message { get; set; }
        public string RawResponse { get; set; }
        public long ElapsedMilliseconds { get; set; }
    }

    /// <summary>
    /// Forza Şube Modeli (Branches DTO)
    /// </summary>
    public class ForzaBranchDto
    {
        public string Id { get; set; }
        public string Name { get; set; }
        public string Code { get; set; }
        public bool Status { get; set; }
        public override string ToString() { return Name ?? Id; }
    }

    /// <summary>
    /// FORA TEST Postman Koleksiyonu baz alınarak hazırlanmış Forza Web API İstemcisi
    /// </summary>
    public class ForzaApiClient
    {
        private static ForzaApiClient _instance;
        private readonly object _loginLock = new object();
        private DateTime _lastLoginUtc = DateTime.MinValue;

        public static ForzaApiClient Instance
        {
            get
            {
                if (_instance == null)
                    _instance = new ForzaApiClient();
                return _instance;
            }
        }

        public string BaseUrl { get; set; }
        public string Username { get; set; }
        public string Password { get; set; }
        public string Token { get; set; }
        public DateTime? TokenExpiration { get; set; }
        public string CurrentBranchId { get; set; }
        public string CurrentBranchName { get; set; }

        public bool IsAuthenticated
        {
            get { return !string.IsNullOrEmpty(Token); }
        }

        static ForzaApiClient()
        {
            ConfigureSecurityProtocol();
        }

        public ForzaApiClient()
        {
            BaseUrl = "https://forza.vegayazilim.com.tr:8805";
            Username = "Admin";
            Password = "123";
        }

        public ForzaApiClient(string baseUrl, string username, string password)
        {
            BaseUrl = NormalizeUrl(baseUrl);
            Username = username;
            Password = password;
        }

        private static void ConfigureSecurityProtocol()
        {
            try
            {
                // Paralel API isteklerinde .NET ThreadPool'un saniyede 1 thread gibi yavas buyumesini onle
                int minWorker, minIocp;
                System.Threading.ThreadPool.GetMinThreads(out minWorker, out minIocp);
                if (minWorker < 64 || minIocp < 64)
                {
                    System.Threading.ThreadPool.SetMinThreads(Math.Max(minWorker, 64), Math.Max(minIocp, 64));
                }

                // .NET 4.5 için düşük gecikmeli HTTP havuzu, GZip ve TLS 1.2+ ayarları
                ServicePointManager.Expect100Continue = false;
                ServicePointManager.UseNagleAlgorithm = false;
                ServicePointManager.DefaultConnectionLimit = 128;
                ServicePointManager.MaxServicePointIdleTime = 90000;
                ServicePointManager.CheckCertificateRevocationList = false;
                ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls12 | (SecurityProtocolType)3072 | (SecurityProtocolType)12288;

                // Geliştirme/test sunucuları için SSL sertifika doğrulamasını esnek tut
                ServicePointManager.ServerCertificateValidationCallback = 
                    delegate(object sender, X509Certificate cert, X509Chain chain, SslPolicyErrors sslErrors) 
                    { 
                        return true; 
                    };
            }
            catch { }
        }

        public static string NormalizeUrl(string url)
        {
            if (string.IsNullOrWhiteSpace(url)) return string.Empty;
            url = url.Trim();
            if (!url.StartsWith("http://", StringComparison.OrdinalIgnoreCase) &&
                !url.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
            {
                url = "https://" + url;
            }
            return url.TrimEnd('/');
        }

        /// <summary>
        /// POST /api/auth/login endpointine kullanıcı adı ve şifre göndererek JWT Bearer token alır
        /// </summary>
        public ForzaLoginResult Login(string baseUrl = null, string username = null, string password = null)
        {
            if (!string.IsNullOrEmpty(baseUrl)) BaseUrl = NormalizeUrl(baseUrl);
            if (!string.IsNullOrEmpty(username)) Username = username.Trim();
            if (!string.IsNullOrEmpty(password)) Password = password.Trim();

            var result = new ForzaLoginResult();
            var sw = Stopwatch.StartNew();

            if (string.IsNullOrWhiteSpace(BaseUrl))
            {
                result.Success = false;
                result.Message = "Base URL belirtilmedi.";
                return result;
            }

            string loginUrl = BaseUrl + "/api/auth/login";
            var loginObj = new { Email = Username, Password = Password };
            string jsonBody = JsonConvert.SerializeObject(loginObj);

            var apiResp = SendRaw(loginUrl, "POST", jsonBody, useAuth: false);
            sw.Stop();
            result.ElapsedMilliseconds = sw.ElapsedMilliseconds;
            result.RawResponse = apiResp.ResponseBody;

            if (apiResp.StatusCode == 200)
            {
                try
                {
                    JObject obj = JObject.Parse(apiResp.ResponseBody);
                    string tok = (string)obj["token"] ?? (string)obj["Token"];
                    if (string.IsNullOrEmpty(tok) && obj["data"] != null)
                    {
                        tok = (string)obj["data"]["token"] ?? (string)obj["data"]["Token"];
                    }

                    if (!string.IsNullOrEmpty(tok))
                    {
                        Token = tok;
                        _lastLoginUtc = DateTime.UtcNow;
                        result.Token = tok;
                        result.Success = true;
                        result.Message = "Giriş Başarılı (Token Alındı)";

                        string expStr = (string)obj["expiration"] ?? (string)obj["Expiration"];
                        DateTime dt;
                        if (!string.IsNullOrEmpty(expStr) && DateTime.TryParse(expStr, out dt))
                        {
                            TokenExpiration = dt;
                            result.Expiration = dt;
                        }
                        return result;
                    }
                }
                catch (Exception ex)
                {
                    result.Message = "Token ayrıştırma hatası: " + ex.Message;
                }
            }

            result.Success = false;
            try
            {
                JObject obj = JObject.Parse(apiResp.ResponseBody);
                result.Message = (string)obj["message"] ?? (string)obj["Message"] ?? ("Hata Kodu: " + apiResp.StatusCode);
            }
            catch
            {
                result.Message = !string.IsNullOrEmpty(apiResp.ErrorMessage) 
                    ? apiResp.ErrorMessage 
                    : (!string.IsNullOrEmpty(apiResp.ResponseBody) ? apiResp.ResponseBody : ("HTTP " + apiResp.StatusCode));
            }

            return result;
        }

        /// <summary>
        /// Forza API'ye HTTP POST gönderir
        /// </summary>
        public ForzaApiResponse Post(string endpoint, string jsonPayload)
        {
            return Send(endpoint, "POST", jsonPayload);
        }

        /// <summary>
        /// Forza API'ye HTTP GET gönderir
        /// </summary>
        public ForzaApiResponse Get(string endpoint)
        {
            return Send(endpoint, "GET", null);
        }

        /// <summary>
        /// Paralel isteklerde 401 alındığında aynı anda birden fazla login atılmasını önler.
        /// </summary>
        public ForzaLoginResult EnsureReauthenticated(string expiredToken)
        {
            lock (_loginLock)
            {
                if (!string.IsNullOrEmpty(Token) && Token != expiredToken && (DateTime.UtcNow - _lastLoginUtc).TotalSeconds < 30)
                {
                    return new ForzaLoginResult { Success = true, Token = Token };
                }
                return Login();
            }
        }

        /// <summary>
        /// Oturum kontrolü yaparak belirtilen endpoint ve metot ile istek gönderir
        /// </summary>
        public ForzaApiResponse Send(string endpoint, string method, string jsonPayload)
        {
            if (string.IsNullOrWhiteSpace(BaseUrl))
            {
                return new ForzaApiResponse
                {
                    Success = false,
                    ErrorMessage = "Base URL belirtilmedi."
                };
            }

            // Token yoksa ve kullanıcı adı/şifre varsa otomatik login dene (thread-safe)
            if (string.IsNullOrEmpty(Token))
            {
                lock (_loginLock)
                {
                    if (string.IsNullOrEmpty(Token))
                    {
                        if (!string.IsNullOrEmpty(Username) && !string.IsNullOrEmpty(Password))
                        {
                            var logRes = Login();
                            if (!logRes.Success)
                            {
                                return new ForzaApiResponse
                                {
                                    Success = false,
                                    ErrorMessage = "Otomatik giriş yapılamadı: " + logRes.Message
                                };
                            }
                        }
                        else
                        {
                            return new ForzaApiResponse
                            {
                                Success = false,
                                ErrorMessage = "Giriş yapılmamış (Token yok). Lütfen önce kullanıcı adı ve şifre girip bağlanın."
                            };
                        }
                    }
                }
            }

            if (!endpoint.StartsWith("/"))
                endpoint = "/" + endpoint;

            string fullUrl = BaseUrl + endpoint;
            return SendRaw(fullUrl, method, jsonPayload, useAuth: true);
        }

        /// <summary>
        /// Düşük seviyeli HTTP isteği
        /// </summary>
        public ForzaApiResponse SendRaw(string fullUrl, string method, string jsonPayload, bool useAuth)
        {
            var response = new ForzaApiResponse();
            var sw = Stopwatch.StartNew();

            try
            {
                var request = (HttpWebRequest)WebRequest.Create(fullUrl);
                request.Method = (method ?? "GET").ToUpper();
                request.Accept = "application/json";
                request.KeepAlive = true;
                request.AutomaticDecompression = DecompressionMethods.GZip | DecompressionMethods.Deflate;
                request.Proxy = null;
                request.Timeout = 60000;
                request.ReadWriteTimeout = 60000;
                if (request.ServicePoint != null)
                {
                    request.ServicePoint.Expect100Continue = false;
                    request.ServicePoint.UseNagleAlgorithm = false;
                    if (request.ServicePoint.ConnectionLimit < 128)
                        request.ServicePoint.ConnectionLimit = 128;
                }

                if (useAuth && !string.IsNullOrEmpty(Token))
                {
                    request.Headers["Authorization"] = "Bearer " + Token;
                }

                if (!string.IsNullOrEmpty(jsonPayload) && 
                    (request.Method == "POST" || request.Method == "PUT" || request.Method == "PATCH"))
                {
                    request.ContentType = "application/json; charset=utf-8";
                    byte[] data = Encoding.UTF8.GetBytes(jsonPayload);
                    request.ContentLength = data.Length;
                    using (var stream = request.GetRequestStream())
                    {
                        stream.Write(data, 0, data.Length);
                    }
                }

                using (var httpResp = (HttpWebResponse)request.GetResponse())
                {
                    sw.Stop();
                    response.StatusCode = (int)httpResp.StatusCode;
                    response.StatusDescription = httpResp.StatusDescription;
                    response.Success = (response.StatusCode >= 200 && response.StatusCode < 300);
                    using (var reader = new StreamReader(httpResp.GetResponseStream(), Encoding.UTF8))
                    {
                        response.ResponseBody = reader.ReadToEnd();
                    }
                }
            }
            catch (WebException webEx)
            {
                sw.Stop();
                HttpWebResponse errResp = webEx.Response as HttpWebResponse;
                if (errResp != null)
                {
                    response.StatusCode = (int)errResp.StatusCode;
                    response.StatusDescription = errResp.StatusDescription;
                    response.Success = false;
                    try
                    {
                        using (var reader = new StreamReader(errResp.GetResponseStream(), Encoding.UTF8))
                        {
                            response.ResponseBody = reader.ReadToEnd();
                        }
                    }
                    catch { }
                }
                else
                {
                    response.ErrorMessage = webEx.Message;
                }
            }
            catch (Exception ex)
            {
                sw.Stop();
                response.ErrorMessage = ex.Message;
            }

            response.ElapsedMilliseconds = sw.ElapsedMilliseconds;
            return response;
        }

        #region Varlık Aktarım Metotları (Entity Transfer Helpers)

        public ForzaApiResponse AddWarehouse(string name, string groupCode = "1", string address = "")
        {
            var payload = new
            {
                name = name,
                groupCode = string.IsNullOrEmpty(groupCode) ? "1" : groupCode,
                address = address ?? "",
                status = true
            };
            return Post("/api/Warehouses/add", JsonConvert.SerializeObject(payload));
        }

        public ForzaApiResponse AddCustomer(string name, string code, string taxOffice = "", string vkn = "", string phone = "", string email = "", string shortName = "")
        {
            var payload = new
            {
                Name = name,
                ShortName = string.IsNullOrEmpty(shortName) ? (name != null && name.Length > 20 ? name.Substring(0, 20) : name) : shortName,
                CustomerNumber = code,
                TaxOffice = taxOffice ?? "",
                Vkn = vkn ?? "",
                Phone = phone ?? "",
                Email = email ?? "",
                IsCompany = true,
                Status = true
            };
            return Post("/api/Customers/add", JsonConvert.SerializeObject(payload));
        }

        public List<ForzaBranchDto> GetBranches()
        {
            var list = new List<ForzaBranchDto>();
            try
            {
                var resp = Get("/api/branches/getall");
                if (resp.Success && !string.IsNullOrWhiteSpace(resp.ResponseBody))
                {
                    var arr = JArray.Parse(resp.ResponseBody);
                    foreach (var item in arr)
                    {
                        list.Add(new ForzaBranchDto
                        {
                            Id = item["id"] != null ? item["id"].ToString() : "",
                            Name = item["name"] != null ? item["name"].ToString() : "",
                            Status = item["status"] != null && item["status"].ToObject<bool>()
                        });
                    }
                }
            }
            catch { }
            return list;
        }

        public string GetDefaultBranchId()
        {
            if (!string.IsNullOrEmpty(CurrentBranchId))
                return CurrentBranchId;

            var branches = GetBranches();
            if (branches != null && branches.Count > 0)
            {
                var b = branches.Find(x => x.Status && x.Name != null && x.Name.ToLower().Contains("merkez"))
                     ?? branches.Find(x => x.Status)
                     ?? branches[0];
                CurrentBranchId = b.Id;
                CurrentBranchName = b.Name;
                return CurrentBranchId;
            }
            return null;
        }

        public ForzaApiResponse AddBranchProduct(string branchId, string productId)
        {
            var payload = new
            {
                branchId = branchId,
                productId = productId
            };
            return Post("/api/BranchProducts/add", JsonConvert.SerializeObject(payload));
        }

        public ForzaApiResponse AddProduct(string code, string name, string shortName = "", int typeNo = 1, double vatRate = 20.0, string branchId = null)
        {
            string safeShortName = string.IsNullOrEmpty(shortName) ? (name ?? code) : shortName;
            if (safeShortName.Length > 20) safeShortName = safeShortName.Substring(0, 20);

            var payload = new
            {
                code = code,
                name = name,
                shortName = safeShortName,
                typeNo = typeNo,
                isInventoryTrack = true,
                valueAddedTaxRate = vatRate,
                purchaseValueAddedTaxRate = vatRate,
                status = true
            };
            var resp = Post("/api/Products/add", JsonConvert.SerializeObject(payload));

            // Ürün eklendiğinde veya mevcut olduğunda Forza'da görünmesi için şubeye de bağla (BranchProducts)
            if (resp.Success && !string.IsNullOrWhiteSpace(resp.ResponseBody))
            {
                try
                {
                    var jObj = JObject.Parse(resp.ResponseBody);
                    string prodId = jObj["data"] != null && jObj["data"]["id"] != null ? jObj["data"]["id"].ToString() : null;
                    string targetBranch = !string.IsNullOrEmpty(branchId) ? branchId : GetDefaultBranchId();
                    if (!string.IsNullOrEmpty(prodId) && !string.IsNullOrEmpty(targetBranch))
                    {
                        AddBranchProduct(targetBranch, prodId);
                    }
                }
                catch { }
            }

            return resp;
        }

        public ForzaApiResponse AddBusiness(string name, string code, string shortName = "")
        {
            var payload = new
            {
                Name = name,
                Code = code,
                ShortName = string.IsNullOrEmpty(shortName) ? code : shortName,
                IsCompany = true,
                Status = true
            };
            return Post("/api/Businesses/add", JsonConvert.SerializeObject(payload));
        }

        public ForzaApiResponse AddBranch(string name)
        {
            var payload = new
            {
                name = name,
                status = true
            };
            var resp = Post("/api/branches/add", JsonConvert.SerializeObject(payload));
            if (resp.Success && !string.IsNullOrWhiteSpace(resp.ResponseBody))
            {
                try
                {
                    var jObj = JObject.Parse(resp.ResponseBody);
                    string id = jObj["data"] != null && jObj["data"]["id"] != null ? jObj["data"]["id"].ToString() : null;
                    if (!string.IsNullOrEmpty(id))
                    {
                        CurrentBranchId = id;
                        CurrentBranchName = name;
                    }
                }
                catch { }
            }
            return resp;
        }

        public ForzaApiResponse AddCashier(string name)
        {
            var payload = new
            {
                Name = name,
                Status = true
            };
            return Post("/api/Cashiers/add", JsonConvert.SerializeObject(payload));
        }

        public ForzaApiResponse AddBank(string name)
        {
            var payload = new
            {
                name = name,
                status = true
            };
            return Post("/api/Banks/add", JsonConvert.SerializeObject(payload));
        }

        public ForzaApiResponse AddPayment(string payNumber, DateTime date, double grandTotal, string specialCode1 = "")
        {
            var payload = new
            {
                payNumber = payNumber,
                date = date.ToString("yyyy-MM-ddTHH:mm:ss"),
                grandTotal = grandTotal,
                specialCode1 = specialCode1 ?? ""
            };
            return Post("/api/Payments/add", JsonConvert.SerializeObject(payload));
        }

        public ForzaApiResponse AddDocument(string number, DateTime date, string customerName, double grandTotal, string description = "")
        {
            var payload = new
            {
                number = number,
                date = date.ToString("yyyy-MM-ddTHH:mm:ss"),
                customerName = customerName,
                grandTotal = grandTotal,
                documentDescription = description ?? ""
            };
            return Post("/api/Documents/add", JsonConvert.SerializeObject(payload));
        }

        #endregion

        #region Postman Koleksiyonu Hazır Şablonları

        public static Dictionary<string, EndpointTemplate> GetPostmanTemplates()
        {
            var dict = new Dictionary<string, EndpointTemplate>();

            dict["1. Giriş / Token Al (Login)"] = new EndpointTemplate
            {
                Name = "Giriş (Auth Login)",
                Endpoint = "/api/auth/login",
                Method = "POST",
                Payload = "{\r\n  \"Email\": \"Admin\",\r\n  \"Password\": \"1233\"\r\n}"
            };

            dict["2. Depo Ekle (Warehouses Add)"] = new EndpointTemplate
            {
                Name = "Depo Ekle",
                Endpoint = "/api/Warehouses/add",
                Method = "POST",
                Payload = "{\r\n  \"name\": \"MERKEZ DEPO\",\r\n  \"groupCode\": \"1\",\r\n  \"address\": \"Sanayi Cad. No:10\",\r\n  \"postCode\": \"06730\",\r\n  \"buildingName\": \"Blok A\",\r\n  \"doorNumber\": \"1\",\r\n  \"buildingNumber\": \"10\"\r\n}"
            };

            dict["3. Cari / Müşteri Ekle (Customers Add)"] = new EndpointTemplate
            {
                Name = "Cari Ekle",
                Endpoint = "/api/Customers/add",
                Method = "POST",
                Payload = "{\r\n  \"Name\": \"Örnek Cari Ltd. Şti.\",\r\n  \"ShortName\": \"Örnek Cari\",\r\n  \"CustomerNumber\": \"120.01.001\",\r\n  \"IsCompany\": true,\r\n  \"Vkn\": \"290514533\",\r\n  \"TaxOffice\": \"Çankaya VD\",\r\n  \"Email\": \"ornek@firma.com\",\r\n  \"Phone\": \"05551234567\"\r\n}"
            };

            dict["4. Stok / Ürün Ekle (Products Add)"] = new EndpointTemplate
            {
                Name = "Stok Ekle",
                Endpoint = "/api/Products/add",
                Method = "POST",
                Payload = "{\r\n  \"code\": \"STK-001\",\r\n  \"name\": \"Örnek Ürün\",\r\n  \"shortName\": \"Örnek\",\r\n  \"typeNo\": 1,\r\n  \"isInventoryTrack\": true,\r\n  \"valueAddedTaxRate\": 20.0,\r\n  \"purchaseValueAddedTaxRate\": 20.0\r\n}"
            };

            dict["5. Belge / Fatura Ekle (Documents Add)"] = new EndpointTemplate
            {
                Name = "Belge / Fatura Ekle",
                Endpoint = "/api/Documents/add",
                Method = "POST",
                Payload = "{\r\n  \"number\": \"FAT2026-00001\",\r\n  \"date\": \"2026-10-24T00:00:00\",\r\n  \"customerName\": \"Örnek Cari\",\r\n  \"grandTotal\": 1500.00,\r\n  \"documentDescription\": \"Forza API Aktarım Testi\"\r\n}"
            };

            dict["6. Ödeme / Kasa Hareketi (Payments Add)"] = new EndpointTemplate
            {
                Name = "Ödeme Ekle",
                Endpoint = "/api/Payments/add",
                Method = "POST",
                Payload = "{\r\n  \"payNumber\": \"KAS-2026-0001\",\r\n  \"date\": \"2026-10-24T00:00:00\",\r\n  \"grandTotal\": 500.00,\r\n  \"specialCode1\": \"NAKIT\"\r\n}"
            };

            dict["7. Depoları Listele (Warehouses GetAll)"] = new EndpointTemplate
            {
                Name = "Depoları Listele",
                Endpoint = "/api/Warehouses/getall",
                Method = "GET",
                Payload = ""
            };

            dict["8. Kategorileri Listele (Categories GetAll)"] = new EndpointTemplate
            {
                Name = "Kategorileri Listele",
                Endpoint = "/api/Categories/getall",
                Method = "GET",
                Payload = ""
            };

            dict["9. Şubeleri Listele (Branches GetAll)"] = new EndpointTemplate
            {
                Name = "Şubeleri Listele",
                Endpoint = "/api/branches/getall",
                Method = "GET",
                Payload = ""
            };

            dict["10. Şube-Ürün İlişkilendir (BranchProducts Add)"] = new EndpointTemplate
            {
                Name = "Şube-Ürün Ekle",
                Endpoint = "/api/BranchProducts/add",
                Method = "POST",
                Payload = "{\r\n  \"branchId\": \"5235deff-f111-43cc-1661-08da9c6ab47e\",\r\n  \"productId\": \"3ad4f3ce-87cf-f111-a604-010101010000\"\r\n}"
            };

            return dict;
        }

        #endregion

        #region Servisten Kontrol Edip JSON Response / Request Oluşturan Tip Güvenli (Typed) Metotlar

        public ForzaCustomerListResponse GetCustomers(int pageNumber = 1, int viewCount = 50, string search = "")
        {
            string url = string.Format("/api/Customers/getlist?pageNumber={0}&viewCount={1}&filterParameters={2}&orderParameters=[]&search={3}",
                pageNumber, viewCount, Uri.EscapeDataString("{}"), Uri.EscapeDataString(search ?? ""));
            var resp = Get(url);
            if (resp.Success && !string.IsNullOrWhiteSpace(resp.ResponseBody))
            {
                return JsonConvert.DeserializeObject<ForzaCustomerListResponse>(resp.ResponseBody);
            }
            return new ForzaCustomerListResponse();
        }

        public ForzaApiResponse SaveCustomer(ForzaCustomerAddOrUpdateRequest request)
        {
            string json = JsonConvert.SerializeObject(request);
            string endpoint = string.IsNullOrEmpty(request.Id) ? "/api/Customers/add" : "/api/Customers/update";
            return Post(endpoint, json);
        }

        public ForzaProductListResponse GetProducts(int pageNumber = 1, int viewCount = 50, string search = "")
        {
            string orderJson = JsonConvert.SerializeObject(new[] { new { ColumnName = "code", OrderType = "Asc" } });
            string url = string.Format("/api/Products/getlist?pageNumber={0}&viewCount={1}&filterParameters={2}&orderParameters={3}&search={4}",
                pageNumber, viewCount, Uri.EscapeDataString("{\"AndOp\":[],\"OrOp\":[]}"), Uri.EscapeDataString(orderJson), Uri.EscapeDataString(search ?? ""));
            var resp = Get(url);
            if (resp.Success && !string.IsNullOrWhiteSpace(resp.ResponseBody))
            {
                return JsonConvert.DeserializeObject<ForzaProductListResponse>(resp.ResponseBody);
            }
            return new ForzaProductListResponse();
        }

        public ForzaApiResponse SaveProduct(ForzaProductAddOrUpdateRequest request)
        {
            string json = JsonConvert.SerializeObject(request);
            string endpoint = string.IsNullOrEmpty(request.Id) ? "/api/Products/add" : "/api/Products/update";
            return Post(endpoint, json);
        }

        public List<ForzaBankAccountDto> GetBankAccounts()
        {
            var resp = Get("/api/bankAccounts/getall");
            if (resp.Success && !string.IsNullOrWhiteSpace(resp.ResponseBody))
            {
                return JsonConvert.DeserializeObject<List<ForzaBankAccountDto>>(resp.ResponseBody);
            }
            return new List<ForzaBankAccountDto>();
        }

        public ForzaApiResponse SaveBankAccount(ForzaBankAccountAddOrUpdateRequest request)
        {
            string json = JsonConvert.SerializeObject(request);
            string endpoint = string.IsNullOrEmpty(request.Id) ? "/api/bankAccounts/add" : "/api/bankAccounts/update";
            return Post(endpoint, json);
        }

        public List<ForzaCashierDto> GetCashiers()
        {
            var resp = Get("/api/Cashiers/getall");
            if (resp.Success && !string.IsNullOrWhiteSpace(resp.ResponseBody))
            {
                return JsonConvert.DeserializeObject<List<ForzaCashierDto>>(resp.ResponseBody);
            }
            return new List<ForzaCashierDto>();
        }

        public ForzaApiResponse SaveCashier(ForzaCashierAddOrUpdateRequest request)
        {
            string json = JsonConvert.SerializeObject(request);
            string endpoint = string.IsNullOrEmpty(request.Id) ? "/api/Cashiers/add" : "/api/Cashiers/update";
            return Post(endpoint, json);
        }

        public List<ForzaBranchDetailDto> GetAllBranches()
        {
            var resp = Get("/api/branches/getall");
            if (resp.Success && !string.IsNullOrWhiteSpace(resp.ResponseBody))
            {
                return JsonConvert.DeserializeObject<List<ForzaBranchDetailDto>>(resp.ResponseBody);
            }
            return new List<ForzaBranchDetailDto>();
        }

        public ForzaApiResponse SaveBranch(ForzaBranchAddOrUpdateRequest request)
        {
            string json = JsonConvert.SerializeObject(request);
            string endpoint = string.IsNullOrEmpty(request.Id) ? "/api/branches/add" : "/api/branches/update";
            return Post(endpoint, json);
        }

        public ForzaDocumentListResponse GetDocuments(int pageNumber = 1, int viewCount = 50, string search = "")
        {
            string url = string.Format("/api/Documents/getlist?pageNumber={0}&viewCount={1}&filterParameters={2}&orderParameters=[]&search={3}",
                pageNumber, viewCount, Uri.EscapeDataString("{}"), Uri.EscapeDataString(search ?? ""));
            var resp = Get(url);
            if (resp.Success && !string.IsNullOrWhiteSpace(resp.ResponseBody))
            {
                return JsonConvert.DeserializeObject<ForzaDocumentListResponse>(resp.ResponseBody);
            }
            return new ForzaDocumentListResponse();
        }

        public ForzaApiResponse SaveDocument(ForzaDocumentAddOrUpdateRequest request)
        {
            string json = JsonConvert.SerializeObject(request);
            string endpoint = string.IsNullOrEmpty(request.Id) ? "/api/Documents/add" : "/api/Documents/update";
            return Post(endpoint, json);
        }

        public ForzaPaymentListResponse GetPayments(int pageNumber = 1, int viewCount = 50, string search = "")
        {
            string orderJson = JsonConvert.SerializeObject(new[] { new { ColumnName = "businessId", OrderType = "Desc" } });
            string url = string.Format("/api/Payments/getlist?pageNumber={0}&viewCount={1}&filterParameters={2}&orderParameters={3}&search={4}",
                pageNumber, viewCount, Uri.EscapeDataString("{\"AndOp\":[],\"OrOp\":[]}"), Uri.EscapeDataString(orderJson), Uri.EscapeDataString(search ?? ""));
            var resp = Get(url);
            if (resp.Success && !string.IsNullOrWhiteSpace(resp.ResponseBody))
            {
                return JsonConvert.DeserializeObject<ForzaPaymentListResponse>(resp.ResponseBody);
            }
            return new ForzaPaymentListResponse();
        }

        public ForzaApiResponse SavePayment(ForzaPaymentAddOrUpdateRequest request)
        {
            string json = JsonConvert.SerializeObject(request);
            string endpoint = string.IsNullOrEmpty(request.Id) ? "/api/Payments/add" : "/api/Payments/update";
            return Post(endpoint, json);
        }

        #endregion
    }

    public class EndpointTemplate
    {
        public string Name { get; set; }
        public string Endpoint { get; set; }
        public string Method { get; set; }
        public string Payload { get; set; }
    }
}
