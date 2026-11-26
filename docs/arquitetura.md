# Arquitetura do Sistema

## Visão geral

O projeto combina uma aplicação web ASP.NET Core MVC, serviços FIWARE, um broker MQTT e um firmware ESP32.

```mermaid
flowchart LR
    ESP[ESP32] -->|MQTT UltraLight 2.0| MOS[Mosquitto]
    MOS --> IOTA[IoT Agent UL]
    IOTA -->|NGSI-v2| ORION[Orion Context Broker]
    ORION -->|Subscription| STH[STH-Comet]

    WEB[Aplicação ASP.NET Core] -->|HTTP REST| IOTA
    WEB -->|HTTP NGSI-v2| ORION
    WEB -->|HTTP histórico| STH

    ORION -->|Estado atual| WEB
    IOTA -->|Dispositivos| WEB
```

## Componentes

### ESP32

O firmware localizado em `firmware/esp32/leitura_esp.ino` realiza:

- leitura de temperatura e umidade pelo DHT11;
- leitura normalizada de luminosidade pelo LDR;
- publicação de telemetria a cada três segundos;
- assinatura de comandos MQTT;
- controle de LED RGB e buzzer;
- publicação da confirmação de execução dos comandos.

### Mosquitto

O broker recebe mensagens dos tópicos:

- `/<API_KEY>/<DEVICE_ID>/attrs`: telemetria publicada pelo ESP32.
- `/<API_KEY>/<DEVICE_ID>/cmd`: comandos enviados ao ESP32.
- `/<API_KEY>/<DEVICE_ID>/cmdexe`: confirmação enviada pelo ESP32.

### IoT Agent UL

O IoT Agent provisiona os dispositivos e realiza a tradução entre mensagens UltraLight 2.0 e entidades NGSI-v2 no Orion.

A aplicação usa o endpoint `/iot/devices` para listar, consultar, criar, atualizar e remover dispositivos.

### Orion Context Broker

O Orion mantém o estado atual das entidades. A aplicação usa `/v2/entities` para:

- listar entidades;
- consultar atributos;
- criar entidades;
- atualizar atributos;
- excluir entidades;
- obter o atributo `TimeInstant` usado na determinação de atualização recente.

### STH-Comet

O STH-Comet fornece o histórico recebido pelo Orion por meio de subscription. A aplicação utiliza endpoints no padrão:

```text
/STH/v1/contextEntities/type/{type}/id/{entity}/attributes/{attribute}
```

## Organização da aplicação web

```text
Controllers/  Recebem requisições HTTP e orquestram a resposta.
DAO/          Encapsulam chamadas aos serviços FIWARE.
Models/       Representam entidades Orion, dispositivos e dados das telas.
Servicos/     Coordenam operações distribuídas entre IoT Agent e Orion.
Views/        Interface Razor.
wwwroot/      CSS, JavaScript e bibliotecas estáticas.
```

## Fluxo de telemetria

```mermaid
sequenceDiagram
    participant ESP as ESP32
    participant MQTT as Mosquitto
    participant IOTA as IoT Agent UL
    participant ORION as Orion
    participant STH as STH-Comet

    ESP->>MQTT: Publica atributos
    MQTT->>IOTA: Entrega a mensagem UltraLight
    IOTA->>ORION: Atualiza atributos NGSI-v2
    ORION->>STH: Encaminha histórico por subscription
```

## Fluxo de cadastro

```mermaid
sequenceDiagram
    participant WEB as Aplicação web
    participant IOTA as IoT Agent
    participant ORION as Orion

    WEB->>IOTA: POST /iot/devices
    IOTA-->>WEB: Dispositivo criado
    WEB->>ORION: POST /v2/entities

    alt Entidade criada com sucesso
        ORION-->>WEB: Entidade criada
    else Falha na criação da entidade
        WEB->>IOTA: DELETE /iot/devices/{deviceId}
    end
```

Se a criação da entidade falhar, a aplicação tenta desfazer o cadastro do dispositivo no IoT Agent para evitar divergência entre os serviços.

## Fluxo de comandos

```mermaid
sequenceDiagram
    participant WEB as Aplicação
    participant ORION as Orion
    participant IOTA as IoT Agent
    participant ESP as ESP32

    WEB->>ORION: Atualiza atributo de comando
    ORION->>IOTA: Encaminha comando NGSI
    IOTA->>ESP: Publica MQTT no tópico /cmd
    ESP->>IOTA: Publica confirmação no tópico /cmdexe
    IOTA->>ORION: Atualiza atributo de confirmação
```

A interface web atual não possui ação identificada para disparar esses comandos diretamente; o caminho descrito depende da integração externa FIWARE ou de outra ferramenta.
