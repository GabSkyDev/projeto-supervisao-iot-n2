# Configuração FIWARE

## Serviços utilizados

- **Orion Context Broker**: estado atual das entidades, porta 1026.
- **IoT Agent UltraLight**: provisionamento e tradução MQTT, porta 4041.
- **Mosquitto**: transporte MQTT, porta 1883.
- **STH-Comet**: dados históricos, porta 8666.
- **MongoDB**: persistência usada pelos serviços FIWARE da infraestrutura.

## Headers utilizados pela aplicação

Toda chamada HTTP criada por `DAO/HelperFiware.cs` envia:

```text
Fiware-Service: valor configurado em Fiware.Service
Fiware-ServicePath: valor configurado em Fiware.ServicePath
Content-Type: application/json
```

## Service group

Um service group deve existir no IoT Agent para o tenant configurado. Ele deve usar:

- a mesma API key configurada na aplicação;
- o mesmo `Fiware-Service`;
- o mesmo `Fiware-ServicePath`;
- protocolo UltraLight 2.0;
- transporte MQTT;
- recurso `/iot/d` quando HTTP também estiver habilitado.

## Provisionamento de um dispositivo

O cadastro feito pela tela `/Dispositivo/Create` envia uma requisição similar a:

```json
{
  "devices": [
    {
      "device_id": "sensor001",
      "entity_name": "urn:ngsi-ld:Sensor:001",
      "entity_type": "Sensor",
      "protocol": "PDI-IoTA-UltraLight",
      "transport": "MQTT",
      "apikey": "SUA_API_KEY",
      "attributes": [
        {
          "object_id": "t",
          "name": "temperature",
          "type": "Float"
        },
        {
          "object_id": "h",
          "name": "humidity",
          "type": "Float"
        },
        {
          "object_id": "l",
          "name": "luminosity",
          "type": "Integer"
        }
      ]
    }
  ]
}
```

No firmware, os nomes utilizados no payload UltraLight devem corresponder aos `object_id` provisionados:

```text
t|25.0|h|60.0|l|45
```

## Entidade no Orion

Ao cadastrar o dispositivo, a aplicação tenta criar no Orion uma entidade mínima:

```json
{
  "id": "urn:ngsi-ld:Sensor:001",
  "type": "Sensor"
}
```

Os atributos reais são preenchidos conforme as mensagens MQTT recebidas pelo IoT Agent.

## Subscription para histórico

Para o STH-Comet receber atualizações do Orion, é necessário que exista uma subscription válida para o FIWARE Service configurado. Ela deve observar entidades do tipo do projeto e encaminhar as notificações ao STH-Comet.

A ausência de dados históricos não indica necessariamente falha na aplicação. Verifique:

1. se o Mosquitto recebeu a publicação MQTT;
2. se o IoT Agent atualizou a entidade no Orion;
3. se a subscription do Orion está ativa;
4. se o STH-Comet recebeu as notificações;
5. se o tipo e o ID usados na consulta correspondem à entidade real.

## Consulta de histórico

O formato utilizado pela aplicação é:

```text
STH/v1/contextEntities/type/{tipo}/id/{entidade}/attributes/{atributo}
```

Sem período, a aplicação solicita `lastN` para obter os últimos registros.

Com período, são usados:

```text
hLimit
hOffset
dateFrom
dateTo
```

Os limites padrão são:

- 100 registros por página;
- 10 páginas por consulta;
- timeout HTTP de 10 segundos.

## Agrupamento do dashboard

Os períodos do dashboard são transformados em chamadas agregadas ao STH:

| Período | Resolução | Janela |
|---|---|---|
| Últimos registros | `lastN` | Últimos registros disponíveis |
| 1 hora | Por minuto | Última hora |
| 24 horas | Por hora | Últimas 24 horas |
| 7 dias | Por hora | Últimos sete dias |

O dashboard calcula a situação de um dispositivo com base no atributo `TimeInstant` da entidade. Por padrão, o limite considerado é de 120 segundos.

## Tópicos MQTT

```text
/<API_KEY>/<DEVICE_ID>/attrs
/<API_KEY>/<DEVICE_ID>/cmd
/<API_KEY>/<DEVICE_ID>/cmdexe
```

Exemplo de telemetria:

```text
t|25.0|h|60.0|l|45
```

Exemplo de comando:

```text
sensor001@alerta|temp
sensor001@alerta|umid
sensor001@alerta|lum
sensor001@alerta|off
```

Exemplo de confirmação:

```text
sensor001@alerta|OK
sensor001@alerta|ERRO
```
