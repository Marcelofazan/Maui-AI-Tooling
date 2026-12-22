using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.Maui.Controls.Shapes;

namespace AI_Assistente;

public partial class MainPage : ContentPage
{
    private readonly HttpClient _httpClient;

    public MainPage() : this(CriarHttpClientPadrao())
    {
    }

    public MainPage(HttpClient httpClient)
    {
        InitializeComponent();
        _httpClient = httpClient;
    }

    private static HttpClient CriarHttpClientPadrao()
    {
        var baseUrl = DeviceInfo.Platform == DevicePlatform.Android
            ? "http://10.0.2.2:5140/"
            : "http://localhost:5140/";

        var client = new HttpClient
        {
            BaseAddress = new Uri(baseUrl),
            Timeout = TimeSpan.FromSeconds(120)
        };
        client.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
        return client;
    }

    private async void OnSugestaoClicked(object sender, EventArgs e)
    {
        if (sender is Button btn && !string.IsNullOrWhiteSpace(btn.Text))
        {
            var raw = btn.Text.Trim();
            int idx = 0;
            while (idx < raw.Length && !char.IsLetterOrDigit(raw[idx]))
                idx++;

            EntPergunta.Text = idx < raw.Length ? raw[idx..].Trim() : raw;
            await EnviarPerguntaAsync();
        }
    }

    private async void OnEnviarClicked(object sender, EventArgs e)
    {
        await EnviarPerguntaAsync();
    }

    private async Task EnviarPerguntaAsync()
    {
        string pergunta = EntPergunta.Text?.Trim() ?? string.Empty;
        if (string.IsNullOrEmpty(pergunta))
            return;

        EntPergunta.Text = string.Empty;
        BtnEnviar.IsEnabled = false;
        LayoutCarregando.IsVisible = true;

        AdicionarBolhaMensagem(pergunta, isUsuario: true);

        try
        {
            var payload = new { Pergunta = pergunta };
            var response = await _httpClient.PostAsJsonAsync("api/assistente/perguntar", payload);

            if (response.IsSuccessStatusCode)
            {
                var resultado = await response.Content.ReadFromJsonAsync<RespostaAssistenteDto>();
                AdicionarBolhaMensagem(resultado?.Resposta ?? "Sem retorno da IA.", isUsuario: false);
            }
            else if (response.StatusCode == HttpStatusCode.TooManyRequests)
            {
                var msg429 = await ExtrairMensagemErroAsync(response,
                    "Muitas consultas em seguida no plano gratuito. Aguarde 1 minuto e tente novamente.");
                AdicionarBolhaMensagem(msg429, isUsuario: false);
            }
            else
            {
                var erroTexto = await ExtrairMensagemErroAsync(response, response.ReasonPhrase ?? "Erro desconhecido");
                AdicionarBolhaMensagem($"Erro ({(int)response.StatusCode}): {erroTexto}", isUsuario: false);
            }
        }
        catch (TaskCanceledException)
        {
            AdicionarBolhaMensagem("O assistente demorou mais que o esperado para responder. Tente novamente.", isUsuario: false);
        }
        catch (HttpRequestException ex)
        {
            AdicionarBolhaMensagem($"Sem conexão com o servidor (porta 5140): {ex.Message}", isUsuario: false);
        }
        catch (Exception ex)
        {
            AdicionarBolhaMensagem($"Falha inesperada: {ex.Message}", isUsuario: false);
        }
        finally
        {
            LayoutCarregando.IsVisible = false;
            BtnEnviar.IsEnabled = true;
        }
    }

    private static async Task<string> ExtrairMensagemErroAsync(HttpResponseMessage response, string fallback)
    {
        var raw = await response.Content.ReadAsStringAsync();
        if (string.IsNullOrWhiteSpace(raw))
            return fallback;

        try
        {
            var dto = System.Text.Json.JsonSerializer.Deserialize<RespostaAssistenteDto>(
                raw,
                new System.Text.Json.JsonSerializerOptions { PropertyNameCaseInsensitive = true });

            if (!string.IsNullOrWhiteSpace(dto?.Resposta))
                return dto.Resposta;
        }
        catch { }

        return raw;
    }

    private async void AdicionarBolhaMensagem(string texto, bool isUsuario)
    {
        var border = new Border
        {
            StrokeShape = new RoundRectangle { CornerRadius = 12 },
            StrokeThickness = 0,
            Padding = new Thickness(12),
            BackgroundColor = isUsuario ? Color.FromArgb("#2563EB") : Colors.White,
            HorizontalOptions = isUsuario ? LayoutOptions.End : LayoutOptions.Start,
            MaximumWidthRequest = 320,
            Content = new Label
            {
                Text = texto,
                TextColor = isUsuario ? Colors.White : Color.FromArgb("#1F2937"),
                FontSize = 14,
                LineBreakMode = LineBreakMode.WordWrap
            }
        };

        LayoutMensagens.Children.Add(border);

        await Task.Delay(50);
        await ScrollChat.ScrollToAsync(border, ScrollToPosition.End, true);
    }

    private sealed class RespostaAssistenteDto
    {
        public string Resposta { get; set; } = string.Empty;
    }
}
