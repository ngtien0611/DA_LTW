using DoAn_CauLong.Models;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using System;
using System.Configuration;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Web.Mvc;

namespace DoAn_CauLong.Controllers
{
    public class ChatbotController : Controller
    {
        private QLDN_CAULONGEntities db = new QLDN_CAULONGEntities();
        private readonly string groqUrl = "https://api.groq.com/openai/v1/chat/completions";
        private readonly string model = ConfigurationManager.AppSettings["Groq:Model"] ?? "openai/gpt-oss-120b";

        [HttpPost]
        public async Task<ActionResult> Ask(string message)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(message))
                    return Json(new { success = false, reply = "Bạn nhập câu hỏi trước nhé." });

                string apiKey = Environment.GetEnvironmentVariable("GROQ_API_KEY");
                if (string.IsNullOrWhiteSpace(apiKey))
                    apiKey = ConfigurationManager.AppSettings["Groq:ApiKey"];

                ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls12;

                string messageLower = message.ToLower();
                decimal? maxPrice = null;
                decimal? minPrice = null;

                // --- BƯỚC 1: PHÂN TÍCH GIÁ ---

                // Bắt "dưới / tầm / khoảng X triệu" → lọc <= X
                var matchDuoi = Regex.Match(messageLower, @"(dưới|tầm|khoảng)\s*(\d+)\s*(triệu|tr)");
                if (matchDuoi.Success && decimal.TryParse(matchDuoi.Groups[2].Value, out decimal pDuoi))
                {
                    maxPrice = pDuoi * 1000000;
                }

                // Bắt "trên X triệu" → lọc >= X
                var matchTren = Regex.Match(messageLower, @"trên\s*(\d+)\s*(triệu|tr)");
                if (matchTren.Success && decimal.TryParse(matchTren.Groups[1].Value, out decimal pTren))
                {
                    minPrice = pTren * 1000000;
                }

                // Bắt "từ X đến Y triệu" → lọc >= X và <= Y
                var matchKhoang = Regex.Match(messageLower, @"từ\s*(\d+)\s*(triệu|tr)?\s*đến\s*(\d+)\s*(triệu|tr)");
                if (matchKhoang.Success)
                {
                    if (decimal.TryParse(matchKhoang.Groups[1].Value, out decimal pMin))
                        minPrice = pMin * 1000000;
                    if (decimal.TryParse(matchKhoang.Groups[3].Value, out decimal pMax))
                        maxPrice = pMax * 1000000;
                }

                // --- BƯỚC 2: LỌC DỮ LIỆU SẢN PHẨM ---
                var query = db.SanPhams.Where(p => !p.TrangThai).AsEnumerable();

                if (maxPrice.HasValue)
                    query = query.Where(p => p.GiaGoc.HasValue && p.GiaGoc.Value <= maxPrice.Value);

                if (minPrice.HasValue)
                    query = query.Where(p => p.GiaGoc.HasValue && p.GiaGoc.Value >= minPrice.Value);

                // Loại stopWords — BỎ "trên" ra khỏi danh sách để không mất từ khóa
                string[] stopWords = { "dưới", "trên", "tầm", "khoảng", "triệu", "tr", "đồng", "giá", "muốn", "tìm", "mua", "cần", "tư", "vấn", "từ", "đến", "cho", "tôi", "mình", "bạn", "có", "không", "nào", "và", "của", "là" };
                var keywords = messageLower.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries)
                                           .Where(w => !stopWords.Contains(w) && !Regex.IsMatch(w, @"^\d+$"))
                                           .ToArray();

                if (keywords.Length > 0)
                {
                    query = query.Where(p => keywords.Any(k => p.TenSanPham.ToLower().Contains(k)));
                }

                var products = query.Take(5)
                                    .Select(p => new
                                    {
                                        Ten = p.TenSanPham,
                                        Gia = p.GiaGoc,
                                        TonKho = p.ChiTietSanPhams != null ? p.ChiTietSanPhams.Sum(ct => ct.SoLuongTon) : 0
                                    }).ToList();

                // Lấy thông tin khuyến mãi
                string promoInfo = "";
                if (messageLower.Contains("khuyến mãi") || messageLower.Contains("giảm giá"))
                {
                    var promos = db.KhuyenMais.Where(k => k.NgayKetThuc >= DateTime.Now).ToList();
                    promoInfo = promos.Count == 0
                        ? "Hiện chưa có chương trình khuyến mãi đang diễn ra."
                        : "Khuyến mãi hiện có: " + string.Join(", ",
                            promos.Select(k => k.TenChuongTrinh + " giảm " + k.PhanTramGiam + "%"));
                }

                // --- BƯỚC 3: TẠO CONTEXT ---
                string priceLabel = "";
                if (minPrice.HasValue && maxPrice.HasValue)
                    priceLabel = $" từ {minPrice:N0} đến {maxPrice:N0} VNĐ";
                else if (minPrice.HasValue)
                    priceLabel = $" trên {minPrice:N0} VNĐ";
                else if (maxPrice.HasValue)
                    priceLabel = $" dưới {maxPrice:N0} VNĐ";

                string contextData;
                if (products.Count > 0)
                {
                    contextData = $"Sản phẩm tìm thấy{priceLabel}:\n";
                    foreach (var p in products)
                        contextData += $"- {p.Ten}: {p.Gia:N0} VNĐ (Tồn kho: {p.TonKho})\n";
                }
                else
                {
                    contextData = $"Không tìm thấy sản phẩm nào{priceLabel} khớp với yêu cầu.";
                }

                if (!string.IsNullOrEmpty(promoInfo))
                    contextData += "\n" + promoInfo;

                // Vẫn cho chatbot tư vấn cơ bản khi máy chưa có khóa Groq.
                // Khi đã cấu hình khóa, phần trả lời AI bên dưới sẽ được dùng như trước.
                if (string.IsNullOrWhiteSpace(apiKey))
                {
                    bool greeting = new[] { "hi", "hello", "xin chào", "chào", "alo" }
                        .Any(word => messageLower.Trim().Equals(word, StringComparison.OrdinalIgnoreCase));
                    var localReply = new StringBuilder();
                    if (greeting)
                    {
                        localReply.Append("Chào bạn! Mình có thể tìm vợt, giày, quần áo và phụ kiện cầu lông theo tên hoặc mức giá. Bạn đang cần tìm sản phẩm nào?");
                    }
                    else
                    {
                        if (products.Count > 0)
                        {
                            localReply.Append("Mình tìm được một số sản phẩm phù hợp:");
                            foreach (var p in products)
                                localReply.AppendFormat("\n• {0} — {1:N0}đ (tồn kho: {2})", p.Ten, p.Gia, p.TonKho);
                        }
                        else
                        {
                            localReply.Append("Mình chưa tìm thấy sản phẩm phù hợp. Bạn thử nhập tên loại hàng (ví dụ: vợt, giày) hoặc mức giá nhé.");
                        }

                        if (!string.IsNullOrEmpty(promoInfo))
                            localReply.Append("\n").Append(promoInfo);
                    }

                    return Json(new { success = true, reply = localReply.ToString() });
                }

                // --- BƯỚC 4: GỌI GROQ API ---
                var payload = new
                {
                    model = model,
                    messages = new[]
                    {
                        new
                        {
                            role = "system",
                            content = "Bạn là Trợ lý AI Cute - nhân viên tư vấn thân thiện của shop cầu lông. " +
                                      "Hãy trả lời ngắn gọn, dễ hiểu, bằng tiếng Việt. " +
                                      "Nếu có sản phẩm phù hợp hãy liệt kê tên và giá rõ ràng. " +
                                      "Nếu không có sản phẩm khớp, hãy thành thật nói không tìm thấy và gợi ý khách liên hệ hotline."
                        },
                        new
                        {
                            role = "user",
                            content = $"Dữ liệu từ hệ thống:\n{contextData}\n\nKhách hỏi: {message}"
                        }
                    },
                    max_tokens = 512,
                    temperature = (double)0.7
                };

                using (var client = new HttpClient())
                {
                    client.DefaultRequestHeaders.Add("Authorization", $"Bearer {apiKey}");

                    var jsonPayload = JsonConvert.SerializeObject(payload);
                    var content = new StringContent(jsonPayload, Encoding.UTF8, "application/json");

                    var response = await client.PostAsync(groqUrl, content);
                    var responseString = await response.Content.ReadAsStringAsync();

                    if (!response.IsSuccessStatusCode)
                    {
                        string errorReply;
                        if (response.StatusCode == HttpStatusCode.NotFound)
                            errorReply = "Model AI hiện không khả dụng. Hãy kiểm tra Groq:Model trong Web.config.";
                        else if (response.StatusCode == HttpStatusCode.Unauthorized
                            || response.StatusCode == HttpStatusCode.Forbidden)
                            errorReply = "Groq không chấp nhận khóa API. Hãy kiểm tra GROQ_API_KEY.";
                        else if ((int)response.StatusCode == 429)
                            errorReply = "Groq đang giới hạn số yêu cầu. Vui lòng thử lại sau ít phút.";
                        else
                            errorReply = "Groq API tạm thời không xử lý được yêu cầu (HTTP "
                                + (int)response.StatusCode + "). Vui lòng thử lại sau.";

                        return Json(new { success = false, reply = errorReply });
                    }

                    JObject jsonResponse = JObject.Parse(responseString);
                    string botReply = jsonResponse["choices"]?[0]?["message"]?["content"]?.ToString();

                    return Json(new { success = true, reply = botReply ?? "Xin lỗi, tôi không tìm thấy thông tin phù hợp." });
                }
            }
            catch (Exception ex)
            {
                return Json(new { success = false, reply = "Lỗi hệ thống: " + ex.Message });
            }
        }
    }
}
