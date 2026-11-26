# Projeto de Supervisão IoT — N2

Sistema web ASP.NET Core para supervisão de sensores, integrado ao ecossistema FIWARE por APIs HTTP e MQTT. O projeto combina uma aplicação web para cadastro e monitoramento, uma instalação FIWARE em uma instância EC2 e um firmware ESP32 para telemetria e acionamento de alertas.

## 1. Visão geral

A solução é composta por:

- **Aplicação web ASP.NET Core MVC**: cadastro de dispositivos e entidades, dashboard, consulta histórica e operação dos dados armazenados no FIWARE.
- **ESP32**: leitura de temperatura, umidade e luminosidade, publicação MQTT e execução de comandos de alerta.
- **FIWARE**:
  - **Orion Context Broker**: mantém o estado atual das entidades.
  - **IoT Agent UL**: provisiona dispositivos e traduz MQTT/Ultralight em NGSI.
  - **Mosquitto**: recebe publicações e comandos MQTT.
  - **STH-Comet**: fornece dados históricos.

Os arquivos da aplicação web estão em `src/Projeto_IoT_N2/`. O firmware do ESP32 está em `firmware/esp32/leitura_esp.ino`, e os exemplos de configuração estão em `firmware/esp32/config.example.h`. A coleção de testes das APIs FIWARE está em `postman/N2_Supervisao_IoT_postman_collection.json`.

## 2. Contexto e objetivos

O trabalho tem como objetivo monitorar em tempo real temperatura, umidade e luminosidade, identificar a ausência de atualização recente, registrar histórico, fornecer gráficos e permitir disparar alertas físicos no ESP32. O dashboard e a consulta histórica foram definidos tanto pela especificação acadêmica quanto pelas funcionalidades efetivamente implementadas.

Funcionalidades implementadas:

- Prover CRUD dos dispositivos no IoT Agent e das entidades no Orion por meio de APIs.
- Consultar mensagens históricas armazenadas no STH-Comet por Ajax.
- Exibir indicadores e pelo menos dois gráficos no dashboard.
- Enviar comandos do sistema para o ESP32 e receber confirmação de execução.
- Manter coerência entre o cadastro no IoT Agent e a entidade correspondente no Orion.

## 3. Escopo implementado

### Dashboard

- Seleção de dispositivo provisionado.
- Indicadores de temperatura, umidade e luminosidade.
- Consulta da última atualização e situação online/offline.
- Atualização automática a cada 15 segundos.
- Três gráficos para temperatura, umidade e luminosidade.
- Opções de últimos registros, 1 hora, 24 horas e 7 dias.
- Tabela da situação de todos os dispositivos.

### Dispositivos

- Listagem, detalhes, criação, edição e exclusão no IoT Agent.
- Cadastro simultâneo da entidade correspondente no Orion.
- Configuração de até cinco linhas de atributos no formulário.
- Validação de IDs, tipos, nomes e atributos duplicados.
- Proteção opcional de entidades reais contra edição e exclusão.
- Compensação parcial em falhas de criação, alteração e exclusão.

### Entidades do Orion

- Listagem, detalhes, criação, edição e exclusão por API NGSIv2.
- Inclusão e remoção de atributos.
- Validação de tipos e valores no formulário.
- Proteção opcional contra alterações de entidades configuradas.

### Histórico

- Consulta dos atributos configurados no dispositivo.
- Consulta dos últimos registros ou intervalo com data inicial/final.
- Paginação em chamadas ao STH-Comet.
- Agrupamento dos valores pela data/hora de recebimento.
- Aviso quando o número de registros exceder o limite configurado.

### Firmware ESP32

- Conexão Wi-Fi e reconexão automática.
- Conexão MQTT e reconexão automática.
- Publicação de telemetria a cada três segundos.
- Pinos configurados para DHT11, LDR, LED RGB e buzzer passivo.
- Alertas distintos para temperatura, umidade e luminosidade.
- Confirmação MQTT da execução dos comandos.

## 4. Arquitetura

```mermaid
flowchart LR
    ESP[ESP32<br/>DHT11 + LDR + LED + buzzer] -->|MQTT/Ultralight| MOS[Mosquitto]
    MOS --> IOTA[FIWARE IoT Agent UL]
    IOTA -->|NGSIv2| ORI[Orion Context Broker]
    ORI -->|subscription| STH[STH-Comet]
    STH -->|API HTTP| APP[ASP.NET Core MVC]
    ORI -->|estado atual| APP
    IOTA -->|dispositivos| APP
    APP -->|comandos NGSIv2| ORI
    ORI --> IOTA
    IOTA --> MOS
    MOS --> ESP
```

A aplicação segue uma organização MVC com uma camada adicional de acesso a dados e um serviço de integração:

- **Controllers**: recebem ações HTTP e selecionam views ou retornos JSON/partial views.
- **Models/ViewModels**: representam dados da interface e respostas FIWARE.
- **DAO**: encapsula chamadas HTTP aos serviços FIWARE.
- **Servicos**: coordena operações distribuídas entre o IoT Agent e o Orion.
- **Views**: interface Razor server-side.
- **wwwroot**: JavaScript, Bootstrap, jQuery e recursos estáticos.

## 5. Tecnologias

| Componente | Tecnologia identificada |
|---|---|
| Backend/web | ASP.NET Core MVC, C#, .NET Core 3.1 |
| Serialização HTTP | Newtonsoft.Json 13.0.4 |
| Runtime Compilation | Microsoft.AspNetCore.Mvc.Razor.RuntimeCompilation 3.1.32 |
| Frontend | Razor, Bootstrap, jQuery, JavaScript |
| Gráficos | Chart.js 3.9.1 via CDN |
| Integração FIWARE | Orion NGSIv2, IoT Agent Ultralight, STH-Comet |
| Transporte IoT | MQTT; broker Mosquitto |
| Firmware | C/C++ para Arduino/ESP32 |
| Bibliotecas do firmware | PubSubClient, DHT sensor library, Adafruit Unified Sensor |
| Solução | Visual Studio `.sln` e `.slnx` |

Não há dependência de banco SQL local implementada. O projeto não contém migrations, entidade ORM ou acesso a banco por Entity Framework. Os dados são obtidos diretamente das APIs FIWARE.

## 6. Estrutura de diretórios

```text
README.md
Projeto_IoT_N2.slnx
postman/
└── N2_Supervisao_IoT_postman_collection.json
firmware/
└── esp32/
    ├── config.example.h
    └── leitura_esp.ino
docs/
├── arquitetura.md
├── configuracao-fiware.md
└── instalacao.md
src/
└── Projeto_IoT_N2/
    ├── Controllers/
    ├── DAO/
    ├── Models/
    ├── Servicos/
    ├── Views/
    ├── wwwroot/
    ├── Properties/
    ├── appsettings.json
    ├── appsettings.Development.json
    ├── Startup.cs
    ├── Program.cs
    └── Projeto_IoT_N2.csproj
```

## 7. Fluxo de funcionamento

```mermaid
sequenceDiagram
    participant ESP as ESP32
    participant MQTT as Mosquitto/IoT Agent
    participant Orion
    participant STH as STH-Comet
    participant Web as Aplicação Web

    Web->>MQTT: cadastra dispositivo
    Web->>Orion: cria entidade correspondente
    ESP->>MQTT: publica temperatura, umidade e luminosidade
    MQTT->>Orion: transforma UltraLight em NGSI
    Orion->>STH: encaminha atualização por subscription
    Web->>Orion: consulta estado atual
    Web->>STH: consulta histórico por período
    Web->>Orion: envia atributo de comando
    Orion->>MQTT: encaminha comando ao IoT Agent
    MQTT->>ESP: entrega comando
    ESP->>MQTT: publica confirmação
    MQTT->>Orion: atualiza atributos de confirmação
```

O dashboard inicia em `Dashboard/Index`, carregado por Ajax por meio das ações `Atual`, `Series` e `Dispositivos`. A página de histórico usa `Mensagens/Index` e `Mensagens/Consultar`, que retorna uma partial view com a tabela.

## 8. Backend

### Ponto de entrada

- `Program.cs`: cria o host ASP.NET Core.
- `Startup.cs`: registra MVC, configura arquivos estáticos, roteamento, autorização e o route padrão `{controller=Dashboard}/{action=Index}/{id?}`.
- `ConfiguracaoFiware.Inicializa`: lê a seção `Fiware` do `appsettings.json` no startup.

### Controllers e ações

| Controller | Responsabilidade |
|---|---|
| `DashboardController` | Estado atual, séries históricas e situação dos dispositivos |
| `DispositivoController` | CRUD de dispositivos do IoT Agent com validações |
| `EntidadeController` | CRUD de entidades e atributos no Orion |
| `MensagensController` | Formulário e consulta histórica via Ajax |
| `HomeController` | Redirecionamento ao dashboard, página de privacidade e erro |

### Integração HTTP

`DAO/HelperFiware.cs` usa uma instância compartilhada de `HttpClient`, envia `Fiware-Service` e `Fiware-ServicePath`, converte corpos em JSON e transforma respostas não exitosas em `FiwareException`. A configuração inclui timeout definido em segundos.

## 9. Endpoints web

| Método | Rota | Função |
|---|---|---|
| GET | `/Dashboard/Index` | Página principal do dashboard |
| GET | `/Dashboard/Atual?deviceId=...` | Indicadores do dispositivo |
| GET | `/Dashboard/Series?deviceId=...&periodo=ultimos` | Dados dos gráficos |
| GET | `/Dashboard/Dispositivos` | Situação de todos os dispositivos |
| GET | `/Dispositivo/Index` | Listagem de dispositivos |
| GET | `/Dispositivo/Details?id=...` | Detalhes |
| GET | `/Dispositivo/Create` | Formulário de criação |
| POST | `/Dispositivo/Save` | Inserção ou alteração |
| POST | `/Dispositivo/Delete?id=...` | Exclusão |
| GET | `/Entidade/Index` | Listagem de entidades |
| GET | `/Entidade/Details?entidadeId=...` | Detalhes |
| GET | `/Entidade/Create` | Formulário de criação |
| POST | `/Entidade/Save` | Inserção ou alteração |
| POST | `/Entidade/Delete?entidadeId=...` | Exclusão |
| GET | `/Mensagens/Index` | Formulário de consulta |
| GET | `/Mensagens/Consultar` | Consulta Ajax e partial view de resultados |



## 10. Frontend

O layout usa `_Layout.cshtml` e Bootstrap. O dashboard depende de Chart.js obtido por CDN e possui atualização Ajax a cada 15 segundos. O módulo de mensagens foi preparado para Ajax, mas o repositório não contém `wwwroot/js/mensagens.js`; consequentemente, o formulário dessa tela não possui o script JavaScript necessário no estado atual e a submissão Ajax referenciada na view não é fornecida pelo projeto.

A tela pode ser corrigida posteriormente criando o arquivo `mensagens.js` ou alterando o formulário para uma submissão convencional.

## 11. Banco de dados e persistência

Não existe banco local configurado. O projeto persiste e consulta dados por APIs externas:

- Orion: entidades e atributos atuais.
- IoT Agent: dispositivos, atributos e comandos.
- STH-Comet: séries históricas.
- Mosquitto: transporte MQTT no fluxo de telemetria e comandos.

As respostas históricas são agrupadas em memória por `recvTime`. Não há cache local persistente nem armazenamento de payload MQTT bruto.

## 12. Autenticação e segurança

Não há autenticação ou autorização de usuário implementada. `UseAuthorization` é chamado no pipeline, mas não há `services.AddAuthentication`, política ou atributo `[Authorize]` registrado. As ações ficam acessíveis a qualquer usuário que alcance a aplicação.

A comunicação com FIWARE usa o tenant FIWARE, o service path e a API Key configurados, mas não há TLS configurado no código. O firmware e os arquivos de configuração contêm valores de ambiente locais; credenciais não devem ser compartilhadas. Para produção, recomenda-se externalizar configuração, remover credenciais do firmware-fonte, habilitar MQTT com segurança e proteger a aplicação.

## 13. Configuração

### Pré-requisitos

- Visual Studio compatível com ASP.NET Core 3.1 ou SDK correspondente.
- .NET Core 3.1 SDK/Runtime para compilar o projeto.
- Conectividade com uma instância FIWARE/EC2 acessível.
- Broker Mosquitto e IoT Agent UL configurados.
- Orion Context Broker com subscription para o STH-Comet.
- Para hardware: ESP32, DHT11, LDR, LED RGB e buzzer passivo.
- Arduino IDE com suporte a ESP32 e as bibliotecas indicadas.

### Configuração da aplicação

No diretório do projeto web, edite `appsettings.json` na seção `Fiware`:

```json
{
  "Fiware": {
    "OrionUrl": "http://<host>:1026",
    "IotAgentUrl": "http://<host>:4041",
    "SthUrl": "http://<host>:8666",
    "Service": "smart",
    "ServicePath": "/",
    "ApiKey": "<api-key-ul>",
    "TimeoutSegundos": 10,
    "SthTamanhoPagina": 100,
    "SthMaxPaginas": 10,
    "LimiteOfflineSegundos": 120
  }
}
```


A propriedade `EntidadesProtegidas` existe no modelo de configuração, mas não está definida no `appsettings.json` atual; sem ela, o comportamento padrão é não proteger entidades.

### Execução web

```powershell
cd "src\Projeto_IoT_N2"
dotnet restore
dotnet run
```

O arquivo `src/Projeto_IoT_N2/Properties/launchSettings.json` define os perfis de execução. O projeto pode ser aberto pela solução `Projeto_IoT_N2.slnx` na raiz do repositório.

Não há script Docker, compose, deploy automatizado ou arquivo de publicação configurado no diretório.

### Execução do firmware

1. Abrir `firmware/esp32/leitura_esp.ino` na Arduino IDE.
2. Copiar `firmware/esp32/config.example.h` para o arquivo de configuração usado pelo firmware, se necessário para a versão do sketch.
3. Selecionar **ESP32 Dev Module**.
4. Instalar PubSubClient, DHT sensor library e Adafruit Unified Sensor.
5. Configurar rede, broker MQTT, API Key e device ID no início do arquivo.
6. Fazer upload para o ESP32.

Os valores padrão devem ser conferidos contra o provisionamento real no IoT Agent. O firmware publica em `/<API_KEY>/<DEVICE_ID>/attrs` e assina `/<API_KEY>/<DEVICE_ID>/cmd`.


## 14. Regras de negócio

- Um dispositivo cadastrado exige pelo menos um atributo preenchido.
- O ID do dispositivo, o ID da entidade e seus tipos precisam respeitar padrões alfanuméricos definidos nas validações.
- `object_id` e nomes de atributos não podem conter espaços nem se repetir.
- Tipos de atributos de dispositivo aceitos: `Float`, `Integer`, `Text` e `Boolean`.
- Um novo dispositivo não pode compartilhar o mesmo ID de entidade já existente no Orion.
- Ao alterar um dispositivo, o tipo da entidade no Orion deve permanecer coerente.
- Ao excluir um dispositivo, a entidade só é removida se nenhum outro dispositivo apontar para ela.
- Entidades protegidas não podem ser editadas ou exclitas.
- Um dispositivo é considerado online quando teve atualização nos últimos 120 segundos por padrão.
- Sem período, o histórico consulta os últimos registros configurados por atributo.
- Datas da tela são convertidas para UTC antes da consulta ao STH.


## Testes das APIs com Postman

O repositório inclui `postman/N2_Supervisao_IoT_postman_collection.json`, com requisições organizadas para testar o ecossistema FIWARE:

- verificação dos componentes Orion, IoT Agent UL e STH-Comet;
- criação do service group e provisionamento de dispositivos;
- criação da subscription para histórico;
- simulação de telemetria por HTTP;
- envio e acompanhamento de comandos de alerta;
- consulta do histórico;
- limpeza dos dados provisionados.

Para utilizar:

1. Importar o arquivo no Postman.
2. Abrir a aba **Variables** da collection.
3. Informar o IP público ou DNS da instância EC2 na variável `url`.
4. Conferir `service`, `servicepath`, `apikey`, `device_id`, `entity_id` e `entity_type`.
5. Executar as pastas na sequência indicada pela própria collection, começando pelo Health Check e pelo provisionamento.

O servidor informado em `url` deve liberar as portas 1026 (Orion), 4041 (IoT Agent), 8666 (STH-Comet) e 1883 (Mosquitto), conforme a configuração de rede utilizada no laboratório.

## 15. Integrantes

- Arthur Camisotti Carvalho | RA: 082240001
- Gabriel Lima de Sousa | RA: 082240004
- João Vitor Meneses Viana | RA: 082240008
- Lucas de Melo Chaves | RA: 082240022