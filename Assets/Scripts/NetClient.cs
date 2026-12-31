using System; using System.Collections.Generic; using System.IO; using System.Net.WebSockets;
using System.Text; using System.Threading; using System.Threading.Tasks;
using Newtonsoft.Json; using Newtonsoft.Json.Linq; using UnityEngine;

public class NetClient : MonoBehaviour {
  public event Action<JObject> Message; public event Action<string> Status;
  public bool Ready { get; private set; }
  ClientWebSocket ws; CancellationTokenSource cts; Task chain = Task.CompletedTask;
  readonly Queue<JObject> pending = new Queue<JObject>();

  public void Connect(string url, JObject cred) { Stop(); cts = new CancellationTokenSource(); _ = Run(url, cred, cts.Token); }
  public void Stop() { cts?.Cancel(); cts = null; Ready = false; pending.Clear(); }
  void OnDestroy() => Stop();

  public void Send(JObject m, bool keep = false) {
    if (Ready) chain = Write(chain, ws, m.ToString(Formatting.None), cts.Token);
    else if (keep && cts != null && pending.Count < 20) pending.Enqueue(m);
  }
  static async Task Write(Task prev, ClientWebSocket s, string text, CancellationToken stop) {
    try { await prev; if (s.State == WebSocketState.Open)
      await s.SendAsync(new ArraySegment<byte>(Encoding.UTF8.GetBytes(text)), WebSocketMessageType.Text, true, stop); }
    catch (Exception e) { Debug.LogWarning(e.Message); }
  }

  async Task Run(string url, JObject cred, CancellationToken stop) {
    int delay = 1; bool wasIn = false;
    while (!stop.IsCancellationRequested) {
      using (var sock = new ClientWebSocket())
      using (var watchdog = CancellationTokenSource.CreateLinkedTokenSource(stop)) {
        ws = sock;
        try {
          Status?.Invoke("подключение");
          watchdog.CancelAfter(8000);
          await sock.ConnectAsync(new Uri(url), watchdog.Token);
          await Write(Task.CompletedTask, sock, cred.ToString(Formatting.None), stop);
          var buf = new byte[8192]; var data = new MemoryStream();
          while (sock.State == WebSocketState.Open) {
            watchdog.CancelAfter(Ready ? 10000 : 15000); // «тихий» обрыв туннеля
            var r = await sock.ReceiveAsync(new ArraySegment<byte>(buf), watchdog.Token);
            if (stop.IsCancellationRequested || r.MessageType == WebSocketMessageType.Close) break;
            data.Write(buf, 0, r.Count);
            if (!r.EndOfMessage) continue;
            var m = JObject.Parse(Encoding.UTF8.GetString(data.ToArray())); data.SetLength(0);
            var type = (string)m["t"];
            if (type == "auth_ok") { Ready = wasIn = true; delay = 1; cred["t"] = "login"; Status?.Invoke("онлайн"); }
            Message?.Invoke(m);
            if (type == "auth_ok") while (pending.Count > 0) Send(pending.Dequeue());
            if (type == "err" && !Ready) {
              if (!wasIn) { Status?.Invoke("офлайн"); return; } // неверные данные: не повторяем
              break; // «уже в игре»: сервер ещё не заметил старый сокет
            }
          }
        } catch (Exception e) { if (!stop.IsCancellationRequested) Debug.LogWarning("net: " + e.Message); }
      }
      if (stop.IsCancellationRequested) return;
      Ready = false; Status?.Invoke("офлайн");
      try { await Task.Delay(delay * 1000, stop); } catch (OperationCanceledException) { return; }
      delay = Math.Min(delay * 2, 30);
    }
  }
}
