# Instalação e Execução

## Pré-requisitos

### Aplicação web

- Visual Studio 2019 ou versão compatível.
- SDK ou runtime ASP.NET Core 3.1.
- Conectividade com os serviços FIWARE:
  - Orion na porta 1026;
  - IoT Agent na porta 4041;
  - STH-Comet na porta 8666;
  - Mosquitto na porta 1883.

### Firmware

- Arduino IDE.
- Suporte ao ESP32 Dev Module.
- Bibliotecas:
  - `PubSubClient`;
  - `DHT sensor library`;
  - `Adafruit Unified Sensor`.
- ESP32, DHT11, LDR, LED RGB e buzzer passivo.

## Configuração da aplicação

1. Abra `src/Projeto_IoT_N2/Projeto_IoT_N2.csproj` no Visual Studio.
2. Copie os valores reais da infraestrutura FIWARE para `appsettings.json`.
3. Confirme que `Fiware.Service` e `Fiware.ServicePath` correspondem aos dispositivos provisionados.
4. Confirme que `Fiware.ApiKey` corresponde ao API key do service group.

Exemplo seguro de configuração:

```json
{
  "Fiware": {
    "OrionUrl": "http://SEU_SERVIDOR:1026",
    "IotAgentUrl": "http://SEU_SERVIDOR:4041",
    "SthUrl": "http://SEU_SERVIDOR:8666",
    "Service": "smart",
    "ServicePath": "/",
    "ApiKey": "SUA_API_KEY",
    "TimeoutSegundos": 10,
    "SthTamanhoPagina": 100,
    "SthMaxPaginas": 10,
    "LimiteOfflineSegundos": 120
  }
}
```

Não registre um IP público, senha ou API key privado em um repositório público.

## Executar a aplicação

No diretório da aplicação:

```powershell
cd src\Projeto_IoT_N2
dotnet restore
dotnet run
```

Alternativamente, abra `src/Projeto_IoT_N2/Projeto_IoT_N2.sln` no Visual Studio e execute o projeto `Projeto_IoT_N2`.

URLs configuradas em `Properties/launchSettings.json`:

- Perfil de projeto: `http://localhost:5000`;
- IIS Express: `http://localhost:41840`.

A aplicação inicia no `Dashboard` por causa da rota padrão configurada em `Startup.cs`.

## Executar o firmware

1. Abra `firmware/esp32/leitura_esp.ino` na Arduino IDE.
2. Selecione a placa `ESP32 Dev Module`.
3. Instale as bibliotecas necessárias.
4. Crie `firmware/esp32/config.h` a partir de `config.example.h`.
5. Informe a rede Wi-Fi, o endereço MQTT, a API key e o ID do dispositivo.
6. Conecte o ESP32 ao computador.
7. Selecione a porta serial e faça o upload.

A aplicação assume que o device já foi provisionado no IoT Agent com:

- `device_id = sensor001` ou outro ID informado;
- `entity_name` correspondente;
- `entity_type` correspondente;
- protocolo `PDI-IoTA-UltraLight`;
- transporte MQTT;
- atributos `t`, `h` e `l` associados aos nomes esperados pelo dashboard.

## Verificações iniciais

### Orion

```text
GET http://SEU_SERVIDOR:1026/version
```

### IoT Agent

```text
GET http://SEU_SERVIDOR:4041/iot/about
```

### STH-Comet

```text
GET http://SEU_SERVIDOR:8666/version
```

## Limitações de ambiente

- O IP público da instância pode mudar.
- O STH só terá dados se o Orion estiver configurado com uma subscription ativa.
- O dashboard considera um dispositivo sem atualização após o período configurado em `LimiteOfflineSegundos`.
- Não há Docker, compose ou script de implantação automatizado no repositório atual.
