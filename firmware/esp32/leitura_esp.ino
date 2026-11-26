// ============================================================================
// Projeto N2 - Aplicação de Supervisão para IoT (Sistemas Embarcados - FESA)
// Firmware do ESP32: DHT11 (temperatura/umidade) + LDR (luminosidade)
//                    + LED RGB (aceso em azul) + buzzer passivo, integrado ao FIWARE via MQTT.
//
// Base: código da smart lamp do Prof. Fábio Henrique Cabrini
//       (repositório fiware-made-simple), adaptado para o projeto N2.
//
// FLUXO DE DADOS (telemetria):
//   ESP32 --MQTT--> Mosquitto --> IoT Agent UL --NGSI-v2--> Orion --> STH-Comet
//   Tópico:  /<API_KEY>/<DEVICE_ID>/attrs
//   Payload: t|25.0|h|60.0|l|45     (formato UltraLight 2.0: atributo|valor|...)
//
// FLUXO DE COMANDOS (alertas):
//   Aplicação --PATCH--> Orion --> IoT Agent UL --MQTT--> ESP32
//   Tópico:  /<API_KEY>/<DEVICE_ID>/cmd
//   Payload: <DEVICE_ID>@alerta|temp   (valores: temp | umid | lum | off)
//   O ESP32 confirma a execução em /<API_KEY>/<DEVICE_ID>/cmdexe
//   com o payload <DEVICE_ID>@alerta|OK  (ou ERRO se o valor for inválido).
//
// BIBLIOTECAS (Gerenciador de Bibliotecas da Arduino IDE):
//   - PubSubClient            (Nick O'Leary)
//   - DHT sensor library      (Adafruit)  + Adafruit Unified Sensor
// PLACA: "ESP32 Dev Module"
// ============================================================================
 
#include <WiFi.h>
#include <PubSubClient.h>
#include <DHT.h>
 
// ============================================================================
// CONFIGURAÇÕES EDITÁVEIS
// O IP público da EC2 muda a cada início do Learner Lab: altere BROKER_IP.
// ============================================================================
const char* WIFI_SSID   = "A54";      // Nome da rede Wi-Fi (troque na vida real)
const char* WIFI_PASS   = "teste123";           // Senha da rede Wi-Fi
const char* BROKER_IP   = "54.82.127.111";     // IP público da EC2 (Mosquitto)
const int   BROKER_PORT = 1883;                 // Porta MQTT do Mosquitto
 
const char* API_KEY     = "TEF";                // Mesma apikey do service group no IoT Agent
const char* DEVICE_ID   = "sensor001";          // Mesmo device_id provisionado no IoT Agent
 
// ============================================================================
// PINAGEM
// GPIO34 é só entrada (ideal para ADC) e está no ADC1, que funciona com Wi-Fi ligado.
// ============================================================================
#define PIN_DHT     4      // DATA do DHT11
#define PIN_LDR     34     // Divisor de tensão do LDR (entrada analógica)
#define PIN_LED_R   25     // LED RGB - canal vermelho (com resistor em série)
#define PIN_LED_G   26     // LED RGB - canal verde    (com resistor em série)
#define PIN_LED_B   27     // LED RGB - canal azul     (com resistor em série)
// Tipo do LED RGB:
//   false = CATODO comum (o pino comum vai no GND)  -> HIGH acende
//   true  = ANODO comum  (o pino comum vai no 3V3)  -> LOW acende
#define LED_ANODO_COMUM false
#define PIN_BUZZER  19     // Buzzer PASSIVO (precisa ser passivo para variar a frequência)
#define DHT_TYPE    DHT11
 
// ============================================================================
// PARÂMETROS DE ALERTA
// Frequências distintas por grandeza e padrões de piscar distintos.
// Padrão = lista de durações em ms: posição par = LED/buzzer LIGADO,
// posição ímpar = DESLIGADO (o padrão se repete enquanto o alerta durar).
// ============================================================================
const uint32_t FREQ_TEMP = 1000;   // Hz - temperatura
const uint32_t FREQ_UMID = 2000;   // Hz - umidade
const uint32_t FREQ_LUM  = 3000;   // Hz - luminosidade
 
// Temperatura: 1 piscada longa
const uint16_t PADRAO_TEMP[] = {500, 1000};
// Umidade: 2 piscadas rápidas
const uint16_t PADRAO_UMID[] = {150, 150, 150, 900};
// Luminosidade: 3 piscadas rápidas
const uint16_t PADRAO_LUM[]  = {150, 150, 150, 150, 150, 750};
 
// ----------------------------------------------------------------------------
// COR DO LED RGB (cada canal só liga ou desliga: true/false)
// O requisito do projeto pede LED AZUL, então todos os alertas usam o canal azul
// e o que diferencia cada grandeza é o padrão de piscar e a frequência do buzzer.
// (Opcional) para também diferenciar por cor, troque por exemplo:
//   COR_TEMP = {true,false,false} (vermelho), COR_UMID = {false,true,false} (verde)
// ----------------------------------------------------------------------------
struct Cor { bool r, g, b; };
 
const Cor COR_APAGADO = {false, false, false};
const Cor COR_TEMP    = {false, false, true};
const Cor COR_UMID    = {false, false, true};
const Cor COR_LUM     = {false, false, true};
 
// Escreve a cor no LED RGB, tratando catodo comum (HIGH acende) e anodo comum (LOW acende).
void ledEscreve(Cor c) {
    digitalWrite(PIN_LED_R, c.r != LED_ANODO_COMUM);
    digitalWrite(PIN_LED_G, c.g != LED_ANODO_COMUM);
    digitalWrite(PIN_LED_B, c.b != LED_ANODO_COMUM);
}
 
// Intervalo entre leituras/publicações (ms). O DHT11 aceita no mínimo ~1 s.
const unsigned long INTERVALO_LEITURA = 3000;
 
// ============================================================================
// ESTADO GLOBAL
// ============================================================================
enum Alerta { ALERTA_OFF, ALERTA_TEMP, ALERTA_UMID, ALERTA_LUM };
 
void setAlerta(Alerta novo);
 
Alerta         alertaAtual   = ALERTA_OFF;
const uint16_t* padraoAtual  = nullptr;  // padrão de piscar em uso
uint8_t        padraoLen     = 0;        // quantidade de posições do padrão
uint8_t        padraoIdx     = 0;        // posição atual no padrão
unsigned long  padraoInicio  = 0;        // quando a posição atual começou
uint32_t       freqAtual     = 0;        // frequência do buzzer em uso
Cor            corAtual      = {false, false, false};  // cor do LED RGB em uso
 
unsigned long ultimaLeitura = 0;
 
// Tópicos MQTT (montados no setup a partir de API_KEY e DEVICE_ID)
String topicoCmd;      // recebe comandos
String topicoCmdExe;   // confirma execução dos comandos
String topicoAttrs;    // publica medidas
String clientId;       // ID único do cliente MQTT
 
WiFiClient espClient;
PubSubClient MQTT(espClient);
DHT dht(PIN_DHT, DHT_TYPE);
 
// ============================================================================
// BUZZER (compatível com ESP32 Arduino core 2.x e 3.x)
// ============================================================================
#define BUZZER_CANAL 0   // usado só no core 2.x
 
void buzzerInit() {
#if ESP_ARDUINO_VERSION_MAJOR >= 3
    ledcAttach(PIN_BUZZER, 2000, 8);
#else
    ledcSetup(BUZZER_CANAL, 2000, 8);
    ledcAttachPin(PIN_BUZZER, BUZZER_CANAL);
#endif
}
 
// freq = 0 silencia o buzzer
void buzzerTom(uint32_t freq) {
#if ESP_ARDUINO_VERSION_MAJOR >= 3
    ledcWriteTone(PIN_BUZZER, freq);
#else
    ledcWriteTone(BUZZER_CANAL, freq);
#endif
}
 
// ============================================================================
// CONTROLE DOS ALERTAS (não bloqueante, baseado em millis())
// ============================================================================
 
// Liga ou desliga LED e buzzer juntos, usando a frequência do alerta atual.
void aplicaSaidas(bool ligado) {
    ledEscreve(ligado ? corAtual : COR_APAGADO);
    buzzerTom(ligado ? freqAtual : 0);
}
 
// Seleciona o alerta (frequência + padrão de piscar) ou desliga tudo.
void setAlerta(Alerta novo) {
    alertaAtual = novo;
    padraoIdx = 0;
    padraoInicio = millis();
 
    switch (novo) {
        case ALERTA_TEMP:
            freqAtual = FREQ_TEMP;
            corAtual = COR_TEMP;
            padraoAtual = PADRAO_TEMP;
            padraoLen = sizeof(PADRAO_TEMP) / sizeof(PADRAO_TEMP[0]);
            break;
        case ALERTA_UMID:
            freqAtual = FREQ_UMID;
            corAtual = COR_UMID;
            padraoAtual = PADRAO_UMID;
            padraoLen = sizeof(PADRAO_UMID) / sizeof(PADRAO_UMID[0]);
            break;
        case ALERTA_LUM:
            freqAtual = FREQ_LUM;
            corAtual = COR_LUM;
            padraoAtual = PADRAO_LUM;
            padraoLen = sizeof(PADRAO_LUM) / sizeof(PADRAO_LUM[0]);
            break;
        default:  // ALERTA_OFF: normalidade, LED e buzzer desligados
            freqAtual = 0;
            padraoAtual = nullptr;
            padraoLen = 0;
            aplicaSaidas(false);
            return;
    }
    aplicaSaidas(true);  // começa a primeira fase (ligado) imediatamente
}
 
// Chamada a cada volta do loop(): avança o padrão quando o tempo da fase acaba.
void atualizaAlerta() {
    if (alertaAtual == ALERTA_OFF || padraoAtual == nullptr) return;
 
    if (millis() - padraoInicio >= padraoAtual[padraoIdx]) {
        padraoIdx = (padraoIdx + 1) % padraoLen;
        padraoInicio = millis();
        aplicaSaidas(padraoIdx % 2 == 0);  // posição par = ligado
    }
}
 
// ============================================================================
// SENSORES
// ============================================================================
 
// LDR em divisor de tensão: 3V3 -> LDR -> GPIO34 -> 10k -> GND.
// Mais luz = tensão maior = valor maior. Média de 10 amostras reduz ruído.
// A escala documentada é 0 a 100 % (0 = escuro, 100 = muita luz).
int leLuminosidade() {
    long soma = 0;
    for (int i = 0; i < 10; i++) {
        soma += analogRead(PIN_LDR);   // 0 a 4095 (12 bits)
        delay(2);
    }
    int bruto = soma / 10;
    return constrain(map(bruto, 0, 4095, 0, 100), 0, 100);
}
 
// Lê os sensores e publica no tópico de atributos em formato UltraLight.
void publicaMedidas() {
    float t = dht.readTemperature();   // °C
    float h = dht.readHumidity();      // %
    int   l = leLuminosidade();        // %
 
    String payload = "";
    if (!isnan(t) && !isnan(h)) {
        payload += "t|" + String(t, 1) + "|h|" + String(h, 1) + "|";
    } else {
        Serial.println("! Falha na leitura do DHT11 (confira ligação do pino DATA)");
    }
    payload += "l|" + String(l);
 
    MQTT.publish(topicoAttrs.c_str(), payload.c_str());
    Serial.print("> Publicado em ");
    Serial.print(topicoAttrs);
    Serial.print(": ");
    Serial.println(payload);
}
 
// ============================================================================
// MQTT
// ============================================================================
 
// Chamada quando chega mensagem em /<API_KEY>/<DEVICE_ID>/cmd.
// Formato esperado: "<DEVICE_ID>@alerta|<temp|umid|lum|off>"
void mqttCallback(char* topic, byte* payload, unsigned int length) {
    String msg;
    for (unsigned int i = 0; i < length; i++) msg += (char)payload[i];
    msg.trim();
    Serial.print("< Comando recebido: ");
    Serial.println(msg);
 
    String prefixo = String(DEVICE_ID) + "@alerta|";
    if (!msg.startsWith(prefixo)) {
        Serial.println("! Comando desconhecido, ignorado");
        return;
    }
 
    String param = msg.substring(prefixo.length());
    param.trim();
    param.toLowerCase();
 
    bool ok = true;
    if      (param == "temp") setAlerta(ALERTA_TEMP);
    else if (param == "umid") setAlerta(ALERTA_UMID);
    else if (param == "lum")  setAlerta(ALERTA_LUM);
    else if (param == "off")  setAlerta(ALERTA_OFF);
    else ok = false;
 
    // Confirmação de execução para o IoT Agent (atualiza alerta_info no Orion)
    String resposta = String(DEVICE_ID) + "@alerta|" + (ok ? "OK" : "ERRO");
    MQTT.publish(topicoCmdExe.c_str(), resposta.c_str());
}
 
// Mantém Wi-Fi e MQTT conectados sem travar o loop (tenta de tempos em tempos).
void garanteConexoes() {
    static unsigned long ultTentativaWiFi = 0;
    static unsigned long ultTentativaMQTT = 0;
 
    if (WiFi.status() != WL_CONNECTED) {
        if (millis() - ultTentativaWiFi > 5000) {
            ultTentativaWiFi = millis();
            Serial.println("* Wi-Fi caiu, reconectando...");
            WiFi.disconnect();
            WiFi.begin(WIFI_SSID, WIFI_PASS);
        }
        return;
    }
 
    if (!MQTT.connected() && millis() - ultTentativaMQTT > 2000) {
        ultTentativaMQTT = millis();
        Serial.print("* Conectando ao broker MQTT ");
        Serial.println(BROKER_IP);
        if (MQTT.connect(clientId.c_str())) {
            Serial.println("* Conectado ao broker!");
            MQTT.subscribe(topicoCmd.c_str());
        } else {
            Serial.print("! Falha MQTT, rc=");
            Serial.println(MQTT.state());
        }
    }
}
 
// ============================================================================
// SETUP / LOOP
// ============================================================================
 
void setup() {
    Serial.begin(115200);
 
    pinMode(PIN_LED_R, OUTPUT);
    pinMode(PIN_LED_G, OUTPUT);
    pinMode(PIN_LED_B, OUTPUT);
    ledEscreve(COR_APAGADO);
    buzzerInit();
    buzzerTom(0);
    dht.begin();
 
    // Teste de montagem: o LED acende vermelho, verde e azul (nesta ordem) e o buzzer
    // toca as 3 frequências. Se só o azul estiver ligado, só a 3ª piscada acende.
    Cor coresTeste[] = {{true, false, false}, {false, true, false}, {false, false, true}};
    uint32_t tons[]  = {FREQ_TEMP, FREQ_UMID, FREQ_LUM};
    for (int i = 0; i < 3; i++) {
        ledEscreve(coresTeste[i]);
        buzzerTom(tons[i]);
        delay(200);
        ledEscreve(COR_APAGADO);
        buzzerTom(0);
        delay(150);
    }
 
    // Monta os tópicos a partir de API_KEY e DEVICE_ID
    topicoCmd    = "/" + String(API_KEY) + "/" + DEVICE_ID + "/cmd";
    topicoCmdExe = "/" + String(API_KEY) + "/" + DEVICE_ID + "/cmdexe";
    topicoAttrs  = "/" + String(API_KEY) + "/" + DEVICE_ID + "/attrs";
    clientId     = String(DEVICE_ID) + "_mqtt";
 
    // Wi-Fi (bloqueante apenas aqui, no início)
    Serial.print("Conectando ao Wi-Fi ");
    Serial.println(WIFI_SSID);
    WiFi.begin(WIFI_SSID, WIFI_PASS);
    while (WiFi.status() != WL_CONNECTED) {
        delay(300);
        Serial.print(".");
    }
    Serial.println();
    Serial.print("Wi-Fi OK, IP: ");
    Serial.println(WiFi.localIP());
 
    MQTT.setServer(BROKER_IP, BROKER_PORT);
    MQTT.setCallback(mqttCallback);
 
    setAlerta(ALERTA_OFF);  // começa em normalidade
}
 
void loop() {
    garanteConexoes();
    MQTT.loop();        // processa mensagens recebidas (comandos)
    atualizaAlerta();   // mantém o LED/buzzer piscando sem bloquear
 
    if (millis() - ultimaLeitura >= INTERVALO_LEITURA) {
        ultimaLeitura = millis();
        if (MQTT.connected()) publicaMedidas();
    }
}