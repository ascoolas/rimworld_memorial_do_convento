using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Text;

namespace MemorialDirector
{
    /// <summary>
    /// 极简 OBS WebSocket（v5，OBS 28 以上自带）客户端。只连本机，不需要任何额外 Mod 或插件。
    /// 所有调用都是阻塞的，只在后台线程里用。
    /// </summary>
    public class ObsClient : IDisposable
    {
        TcpClient tcp;
        NetworkStream stream;
        int nextId;

        public static ObsClient Connect(string host, int port, string password, int timeoutMs = 3000)
        {
            var c = new ObsClient();
            c.tcp = new TcpClient();
            var ar = c.tcp.BeginConnect(host, port, null, null);
            if (!ar.AsyncWaitHandle.WaitOne(timeoutMs) || !c.tcp.Connected)
            {
                c.Dispose();
                throw new Exception($"连不上 OBS（{host}:{port}）。请确认 OBS 已打开，并在 工具 → WebSocket 服务器设置 里勾选了“开启 WebSocket 服务器”。");
            }
            c.tcp.EndConnect(ar);
            c.tcp.ReceiveTimeout = 10000;
            c.tcp.SendTimeout = 5000;
            c.stream = c.tcp.GetStream();
            c.Handshake(host, port);

            var hello = c.ReadMessage();
            if (Json.Int(hello, "op") != 0) throw new Exception("OBS 返回了意外的消息：" + hello);
            var d = Json.Obj(hello, "d");
            var sb = new StringBuilder("{\"op\":1,\"d\":{\"rpcVersion\":1,\"eventSubscriptions\":0");
            var auth = Json.Obj(d, "authentication");
            if (auth != null)
            {
                if (string.IsNullOrEmpty(password))
                    throw new Exception("OBS 的 WebSocket 设置了密码。请把密码填进 导演面板 → 拍摄模式设置 → OBS 密码。");
                string secret = Sha256B64(password + Json.Str(auth, "salt"));
                string resp = Sha256B64(secret + Json.Str(auth, "challenge"));
                sb.Append(",\"authentication\":").Append(Json.Quote(resp));
            }
            sb.Append("}}");
            c.Send(sb.ToString());
            string identified;
            try { identified = c.ReadMessage(); }
            catch { throw new Exception("OBS 拒绝了连接，多半是密码不对。请核对 OBS 工具 → WebSocket 服务器设置 → 显示连接信息 里的密码。"); }
            if (Json.Int(identified, "op") != 2) throw new Exception("OBS 拒绝了连接（密码不对？）：" + identified);
            return c;
        }

        /// <summary>发一个请求，返回 responseData（可能为 null）。失败抛异常。</summary>
        public Dictionary<string, object> Call(string type, string dataJson = null)
        {
            string id = "md" + (++nextId);
            Send("{\"op\":6,\"d\":{\"requestType\":" + Json.Quote(type) + ",\"requestId\":" + Json.Quote(id)
                 + (dataJson != null ? ",\"requestData\":" + dataJson : "") + "}}");
            while (true)
            {
                var msg = ReadMessage();
                if (Json.Int(msg, "op") != 7) continue; // 忽略事件
                var d = Json.Obj(msg, "d");
                if (Json.Str(d, "requestId") != id) continue;
                var status = Json.Obj(d, "requestStatus");
                if (!(status != null && status.TryGetValue("result", out var r) && r is bool ok && ok))
                    throw new Exception($"OBS 执行 {type} 失败：{Json.Str(status, "comment") ?? "code " + Json.Int(status, "code")}");
                return Json.Obj(d, "responseData");
            }
        }

        public bool TryCall(string type, string dataJson = null)
        {
            try { Call(type, dataJson); return true; } catch { return false; }
        }

        // ---------------- WebSocket ----------------

        void Handshake(string host, int port)
        {
            var key = Convert.ToBase64String(Guid.NewGuid().ToByteArray());
            var req = $"GET / HTTP/1.1\r\nHost: {host}:{port}\r\nUpgrade: websocket\r\nConnection: Upgrade\r\n" +
                      $"Sec-WebSocket-Key: {key}\r\nSec-WebSocket-Version: 13\r\nSec-WebSocket-Protocol: obswebsocket.json\r\n\r\n";
            var bytes = Encoding.ASCII.GetBytes(req);
            stream.Write(bytes, 0, bytes.Length);
            var head = new StringBuilder();
            while (!head.ToString().EndsWith("\r\n\r\n"))
            {
                int b = stream.ReadByte();
                if (b < 0) throw new Exception("OBS 关闭了连接（握手阶段）。");
                head.Append((char)b);
                if (head.Length > 8192) throw new Exception("OBS 握手响应异常。");
            }
            if (!head.ToString().StartsWith("HTTP/1.1 101"))
                throw new Exception("OBS 没有接受 WebSocket 连接：" + head.ToString().Split('\r')[0]);
        }

        void Send(string text) => SendFrame(0x1, Encoding.UTF8.GetBytes(text));

        void SendFrame(int opcode, byte[] payload)
        {
            var ms = new MemoryStream();
            ms.WriteByte((byte)(0x80 | opcode));
            if (payload.Length < 126) ms.WriteByte((byte)(0x80 | payload.Length));
            else if (payload.Length <= 0xFFFF)
            {
                ms.WriteByte(0x80 | 126);
                ms.WriteByte((byte)(payload.Length >> 8));
                ms.WriteByte((byte)payload.Length);
            }
            else
            {
                ms.WriteByte(0x80 | 127);
                for (int i = 7; i >= 0; i--) ms.WriteByte((byte)((long)payload.Length >> (8 * i)));
            }
            var mask = Guid.NewGuid().ToByteArray();
            ms.Write(mask, 0, 4);
            for (int i = 0; i < payload.Length; i++) ms.WriteByte((byte)(payload[i] ^ mask[i % 4]));
            var all = ms.ToArray();
            stream.Write(all, 0, all.Length);
        }

        byte[] ReadExact(int n)
        {
            var buf = new byte[n];
            int got = 0;
            while (got < n)
            {
                int r = stream.Read(buf, got, n - got);
                if (r <= 0) throw new Exception("OBS 关闭了连接。");
                got += r;
            }
            return buf;
        }

        string ReadMessage()
        {
            var data = new MemoryStream();
            while (true)
            {
                var h = ReadExact(2);
                bool fin = (h[0] & 0x80) != 0;
                int op = h[0] & 0x0F;
                bool masked = (h[1] & 0x80) != 0;
                long len = h[1] & 0x7F;
                if (len == 126) { var e = ReadExact(2); len = (e[0] << 8) | e[1]; }
                else if (len == 127) { var e = ReadExact(8); len = 0; for (int i = 0; i < 8; i++) len = (len << 8) | e[i]; }
                byte[] mask = masked ? ReadExact(4) : null;
                var payload = len > 0 ? ReadExact((int)len) : new byte[0];
                if (mask != null) for (int i = 0; i < payload.Length; i++) payload[i] ^= mask[i % 4];

                if (op == 0x8) throw new Exception("OBS 断开了连接" + (payload.Length >= 2 ? $"（代码 {(payload[0] << 8) | payload[1]}）" : "") + "。");
                if (op == 0x9) { SendFrame(0xA, payload); continue; }
                if (op == 0xA) continue;
                data.Write(payload, 0, payload.Length);
                if (fin) return Encoding.UTF8.GetString(data.ToArray());
            }
        }

        static string Sha256B64(string s)
        {
            using (var sha = SHA256.Create())
                return Convert.ToBase64String(sha.ComputeHash(Encoding.UTF8.GetBytes(s)));
        }

        public void Dispose()
        {
            try { if (stream != null) SendFrame(0x8, new byte[] { 0x03, 0xE8 }); } catch { }
            try { stream?.Close(); } catch { }
            try { tcp?.Close(); } catch { }
        }
    }

    /// <summary>够用就好的 JSON 解析：对象 → Dictionary，数组 → List，数字 → double。</summary>
    public static class Json
    {
        public static object Parse(string s) { int i = 0; return Value(s, ref i); }

        public static Dictionary<string, object> Obj(object o, string key)
        {
            var d = o as Dictionary<string, object> ?? (o is string s ? Parse(s) as Dictionary<string, object> : null);
            return d != null && d.TryGetValue(key, out var v) ? v as Dictionary<string, object> : null;
        }

        public static object Get(object o, string key)
        {
            var d = o as Dictionary<string, object> ?? (o is string s ? Parse(s) as Dictionary<string, object> : null);
            return d != null && d.TryGetValue(key, out var v) ? v : null;
        }

        public static string Str(object o, string key) => Get(o, key) as string;
        public static int Int(object o, string key) => Get(o, key) is double d ? (int)d : -1;
        public static double Num(object o, string key) => Get(o, key) is double d ? d : -1;
        public static bool Bool(object o, string key) => Get(o, key) is bool b && b;

        public static string Quote(string s)
        {
            var sb = new StringBuilder("\"");
            foreach (var ch in s ?? "")
            {
                switch (ch)
                {
                    case '"': sb.Append("\\\""); break;
                    case '\\': sb.Append("\\\\"); break;
                    case '\n': sb.Append("\\n"); break;
                    case '\r': sb.Append("\\r"); break;
                    case '\t': sb.Append("\\t"); break;
                    default:
                        if (ch < 0x20) sb.Append("\\u").Append(((int)ch).ToString("x4"));
                        else sb.Append(ch);
                        break;
                }
            }
            return sb.Append('"').ToString();
        }

        static void Ws(string s, ref int i) { while (i < s.Length && char.IsWhiteSpace(s[i])) i++; }

        static object Value(string s, ref int i)
        {
            Ws(s, ref i);
            if (i >= s.Length) return null;
            char c = s[i];
            if (c == '{')
            {
                var d = new Dictionary<string, object>();
                i++; Ws(s, ref i);
                if (s[i] == '}') { i++; return d; }
                while (true)
                {
                    Ws(s, ref i);
                    var k = String(s, ref i);
                    Ws(s, ref i); i++; // :
                    d[k] = Value(s, ref i);
                    Ws(s, ref i);
                    if (s[i] == ',') { i++; continue; }
                    i++; return d; // }
                }
            }
            if (c == '[')
            {
                var l = new List<object>();
                i++; Ws(s, ref i);
                if (s[i] == ']') { i++; return l; }
                while (true)
                {
                    l.Add(Value(s, ref i));
                    Ws(s, ref i);
                    if (s[i] == ',') { i++; continue; }
                    i++; return l;
                }
            }
            if (c == '"') return String(s, ref i);
            if (s.Substring(i).StartsWith("true")) { i += 4; return true; }
            if (s.Substring(i).StartsWith("false")) { i += 5; return false; }
            if (s.Substring(i).StartsWith("null")) { i += 4; return null; }
            int st = i;
            while (i < s.Length && "+-0123456789.eE".IndexOf(s[i]) >= 0) i++;
            double.TryParse(s.Substring(st, i - st), NumberStyles.Float, CultureInfo.InvariantCulture, out var n);
            return n;
        }

        static string String(string s, ref int i)
        {
            var sb = new StringBuilder();
            i++; // "
            while (i < s.Length && s[i] != '"')
            {
                if (s[i] == '\\')
                {
                    i++;
                    char e = s[i];
                    switch (e)
                    {
                        case 'n': sb.Append('\n'); break;
                        case 'r': sb.Append('\r'); break;
                        case 't': sb.Append('\t'); break;
                        case 'b': sb.Append('\b'); break;
                        case 'f': sb.Append('\f'); break;
                        case 'u': sb.Append((char)Convert.ToInt32(s.Substring(i + 1, 4), 16)); i += 4; break;
                        default: sb.Append(e); break;
                    }
                    i++;
                }
                else sb.Append(s[i++]);
            }
            i++;
            return sb.ToString();
        }
    }
}
