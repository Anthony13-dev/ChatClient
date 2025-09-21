using Microsoft.AspNetCore.SignalR.Client;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text.Json;

namespace ChatClient;

public class AppState
{
    public string BackendBase { get; set; } = "http://localhost:5091"; //"http://localhost:5189"; // adjust
    public string? Token { get; private set; }
    public int? MyId { get; private set; }
    public string? MyName { get; private set; }
    public HubConnection? Conn { get; private set; }

    public List<Msg> Messages { get; } = new();
    public int OnlineConnections { get; set; }


    private readonly HttpClient _http;

    public AppState(HttpClient http) { _http = http; }

    public async Task Register(string u, string p)
    {
        var res = await _http.PostAsJsonAsync("/auth/register", new { username = u, password = p });
        res.EnsureSuccessStatusCode();
    }

    public async Task Login(string u, string p)
    {
        var res = await _http.PostAsJsonAsync("/auth/login", new { username = u, password = p });
        var obj = await res.Content.ReadFromJsonAsync<LoginRes>();
        Token = obj!.token; MyId = obj.user.id; MyName = obj.user.username;
        _http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", Token);
        //_http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", Token);
    }

    public async Task ConnectWs()
    {
        if (Token == null) throw new("login first");
        Conn = new HubConnectionBuilder()
        .WithUrl(new Uri(new Uri(BackendBase), $"/ws?access_token={Token}"))
        .WithAutomaticReconnect()
        .Build();


        Conn.On<OutMsg>("message", async (m) => {
            Messages.Add(new Msg { From = m.FromUserId, To = m.ToUserId, Text = m.Body, Id = m.Id, Ts = m.SentAt });
            await _http.PostAsJsonAsync("/messages/ack", new { messageId = m.Id });
            StateHasChanged?.Invoke();
        });
        Conn.On<object>("presence", (p) => { /* optional parse */ StateHasChanged?.Invoke(); });


        await Conn.StartAsync();

        // Auto-backfill
        //await FetchBacklog();
    }

    public async Task Send(int toUserId, string text)
    {
        if (Conn == null) throw new("connect first");
        await Conn.InvokeAsync<int>("SendDirect", toUserId, text);
    }

    //public async Task FetchBacklog()
    //{
    //var res = await _http.GetAsync("/messages/backlog");
    //var list = await res.Content.ReadFromJsonAsync<List<OutMsg>>();
    //foreach (var m in list!)
    //{
    //    Messages.Add(new Msg { From = m.FromUserId, To = m.ToUserId, Text = m.Body, Id = m.Id, Ts = m.SentAt });
    //    await _http.PostAsJsonAsync("/messages/ack", new { messageId = m.Id });
    //}
    //StateHasChanged?.Invoke();


    public async Task FetchBacklog()
    {
        var res = await _http.GetAsync("/messages/backlog");
        var raw = await res.Content.ReadAsStringAsync();

        if (!res.IsSuccessStatusCode)
            throw new InvalidOperationException(
                $"Backlog failed: {(int)res.StatusCode} {res.ReasonPhrase}. Body: {raw}");

        var list = JsonSerializer.Deserialize<List<OutMsg>>(
            raw, new JsonSerializerOptions { PropertyNameCaseInsensitive = true }
        ) ?? new();

        foreach (var m in list)
        {
            Messages.Add(new Msg { From = m.FromUserId, To = m.ToUserId, Text = m.Body, Id = m.Id, Ts = m.SentAt });
            await _http.PostAsJsonAsync("/messages/ack", new { messageId = m.Id });
        }
        StateHasChanged?.Invoke();
    }

   
    public Action? StateHasChanged { get; set; }

}



