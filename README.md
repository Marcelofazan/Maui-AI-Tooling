
## 🤖 Maui-AI-Tooling
Assistente conversacional para motoristas de aplicativo e entregadores, capaz de consultar **dados reais** (lucro líquido por período e revisões pendentes) diretamente no banco de dados **MySQL** utilizando **Function Calling (Tools)** com **Google Gemini** via SDK OpenAI.

#### 🎨 Demonstração do Projeto
<!-- Substitua pelo link da imagem/GIF do seu novo chat -->
<img width="700" height="350" alt="Assistente_IA_Calling" src="https://github.com/user-attachments/assets/28d32307-9698-4d8b-a95e-6b2909373fbc" />

#### 💬 Requisitos do Projeto
- Conta no **Google AI Studio** para geração da chave de API (`Gemini:ApiKey`).
- **.NET SDK** instalado (Backend ASP.NET Core e .NET MAUI).
- Servidor **MySQL** ativo com as tabelas `Veiculo`, `ManutencaoRevisao` e `Movimentacao`.

---

## 📁 ChatAPI

#### 📋 O que você vai ver nesse Projeto

| Tecnologia | Descrição |
|-----------|------------|
| **ASP.NET Core Web API** | Exposição do endpoint RESTful `/api/assistente/perguntar` para consumo do chat |
| **OpenAI SDK (.NET)** | Cliente oficial conectado ao endpoint compatível do Google Gemini (`v1beta/openai/`) |
| **Google Gemini (`gemini-3.5-flash-lite`)** | Modelo de IA configurado com `Temperature = 0.2` para respostas objetivas e chamadas de função |
| **Function Calling (Tools)** | Execução autônoma das ferramentas `consultar_revisoes_pendentes` e `consultar_lucro_liquido_periodo` |
| **Dapper & MySqlConnector** | Consultas SQL leves, parametrizadas e de alta performance no banco MySQL |
| **Tratamento de Rate Limit (HTTP 429)** | Captura de exceções (`ClientResultException`) para informar limites de requisições ao usuário |

#### 🔄 Executar a aplicação

```bash
cd ChatAPI
dotnet restore
dotnet run
```
A API ficará disponível na porta **5140** (`http://localhost:5140`).

#### ⚙️ Configuração - Banco de Dados e Google Gemini

1. Acesse o [Google AI Studio](https://google.com) e gere sua **API Key**.

2. Abra o arquivo **appsettings.json** (ou **appsettings.Development.json**) no projeto **ChatAPI** e configure sua conexão MySQL e a chave do Gemini:

```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Server=localhost;Database=dbteste;Uid=root;Pwd=[SUA_SENHA];SslMode=Preferred;"
  },
  "Gemini": {
    "ApiKey": "[SUA_CHAVE_GEMINI]",
    "Model": "gemini-3.5-flash-lite"
  }
}
```

#### ➡️ Fluxo de uma requisição (Backend)
```text
HTTP POST Request (/api/assistente/perguntar)
└─► AssistenteController.Perguntar()
    └─► ChatClient (OpenAI SDK) ──► Google Gemini API (v1beta/openai/)
        ├─► FinishReason == ToolCalls (Loop até 5 iterações)
        │   ├─► consultar_revisoes_pendentes()     ──► Dapper / MySQL (ManutencaoRevisao + Veiculo)
        │   └─► consultar_lucro_liquido_periodo()  ──► Dapper / MySQL (Movimentacao)
        └─► Resposta final formatada em pt-BR (R$)
```

---

## 📁 AI_Assistente (.NET MAUI)

#### 📋 O que você vai ver nesse Projeto

| Tecnologia | Descrição |
|-----------|------------|
| **.NET MAUI (Code-Behind)** | Interface de chat nativa estruturada de forma direta, limpa e sem camadas complexas |
| **Sugestões Rápidas (Chips)** | Atalhos horizontais para consultas frequentes (lucro de 7 dias, revisões e resumo mensal) |
| **Bolhas Dinâmicas & Auto-Scroll** | Criação dinâmica de mensagens (`Border` + `Label`) com rolagem automática no `ScrollView` |
| **HttpClient & System.Text.Json** | Comunicação assíncrona na porta `5140` (com suporte a `10.0.2.2` no emulador Android) |

#### 🔄 Executar a aplicação

```bash
cd AI_Assistente
dotnet restore
dotnet build -t:Run -f net10.0-android
```

#### ➡️ Fluxo de dados (App)

```text
├─ OnSugestaoClicked()   → Preenche pergunta rápida → EnviarPerguntaAsync()
├─ OnEnviarClicked()     → Lê EntPergunta.Text      → EnviarPerguntaAsync()
└─ EnviarPerguntaAsync() → POST api/assistente/perguntar → AdicionarBolhaMensagem() + ScrollToAsync()
```
