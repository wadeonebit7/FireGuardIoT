#include <ArduinoJson.h>
#include <ArduinoMqttClient.h>
#include <DHT.h>
#include <EEPROM.h>
#include <WiFiS3.h>
#include "arduino_secrets.h"

// FireGuard IoT · Arduino UNO R4 WiFi · firmware 1.0.0
const char DEVICE_ID[] = "fireguard-uno-01";
const char FIRMWARE_VERSION[] = "1.0.0";
const int PIN_DHT = 2, LED_ROJO = 3, LED_AZUL = 4, PIN_BUZZER = 5, PIN_RELE = 7;
const int PIN_HUMO = A0, PIN_AGUA = A1;
const bool RELE_ACTIVO_LOW = false;
const unsigned long MQ2_WARMUP_MS = 60000, COMMAND_TIMEOUT_MS = 30000;
const unsigned long DHT_INTERVAL_MS = 2000, SMOKE_INTERVAL_MS = 100;
const unsigned long WATER_INTERVAL_MS = 200, TELEMETRY_INTERVAL_MS = 1000;
const unsigned long LED_INTERVAL_MS = 250, BUZZER_INTERVAL_MS = 400;

#if MQTT_USE_TLS
WiFiSSLClient networkClient;
#else
WiFiClient networkClient;
#endif
MqttClient mqttClient(networkClient);
DHT dht(PIN_DHT, DHT11);

enum PumpModeValue : uint8_t { AUTOMATIC = 0, FORCED_ON = 1, FORCED_OFF = 2 };
struct PersistentConfig {
  uint32_t magic;
  float temperatureThreshold;
  int smokeThreshold, waterLowThreshold, waterEmpty, waterFull;
};
PersistentConfig config = { 0xF1A6A4D1, 30.0f, 400, 100, 0, 700 };

float rawTemperature = NAN, humidity = NAN, effectiveTemperature = NAN;
int rawSmoke = 0, effectiveSmoke = 0, rawWater = 0;
float waterPercent = 0;
bool dhtValid = false, smokeReady = false, waterLow = false;
bool temperatureSimulated = false, smokeSimulated = false;
float simulatedTemperature = 24;
int simulatedSmoke = 0;
bool emergency = false, pumpOn = false, alarmOn = false;
bool ledState = false, buzzerHigh = false, remoteControlActive = false;
PumpModeValue pumpMode = AUTOMATIC;
String lastCommandId = "", bootId = "";
unsigned long sequenceNumber = 0, systemStartedAt = 0, lastValidCommandAt = 0;
unsigned long lastDht = 0, lastSmoke = 0, lastWater = 0, lastTelemetry = 0;
unsigned long lastLed = 0, lastBuzzer = 0, lastWifiAttempt = 0, lastMqttAttempt = 0;

String topic(const char* suffix) { return String("fireguard/") + DEVICE_ID + "/" + suffix; }
const char* pumpModeName() {
  if (pumpMode == FORCED_ON) return "ForcedOn";
  if (pumpMode == FORCED_OFF) return "ForcedOff";
  return "Automatic";
}

void setup() {
  Serial.begin(115200);
  analogReadResolution(10);
  pinMode(PIN_RELE, OUTPUT); pinMode(LED_ROJO, OUTPUT); pinMode(LED_AZUL, OUTPUT);
  pinMode(PIN_BUZZER, OUTPUT); pinMode(PIN_HUMO, INPUT); pinMode(PIN_AGUA, INPUT);
  digitalWrite(LED_ROJO, LOW); digitalWrite(LED_AZUL, LOW); noTone(PIN_BUZZER);
  setPump(false);
  dht.begin();
  loadConfiguration();
  systemStartedAt = millis();
  randomSeed(analogRead(A2) ^ micros());
  bootId = String(random(0x7fffffff), HEX) + String(micros(), HEX);
  mqttClient.setId(DEVICE_ID);
  mqttClient.setUsernamePassword(MQTT_USERNAME, MQTT_PASSWORD);
  mqttClient.onMessage(onMqttMessage);
  Serial.println("FireGuard IoT iniciado");
}

void loop() {
  const unsigned long now = millis();
  maintainConnections(now);
  readSensors(now);
  enforceFailSafe(now);
  evaluateSystem();
  updateAlarmOutputs(now);
  if (mqttClient.connected()) mqttClient.poll();
  if (mqttClient.connected() && now - lastTelemetry >= TELEMETRY_INTERVAL_MS) {
    lastTelemetry = now;
    publishTelemetry();
  }
}

void maintainConnections(unsigned long now) {
  if (WiFi.status() != WL_CONNECTED) {
    if (now - lastWifiAttempt >= 10000) {
      lastWifiAttempt = now;
      Serial.println("Conectando Wi-Fi...");
      WiFi.begin(SECRET_SSID, SECRET_PASS);
    }
    return;
  }
  if (!mqttClient.connected() && now - lastMqttAttempt >= 5000) {
    lastMqttAttempt = now;
    Serial.println("Conectando MQTT...");
    if (mqttClient.connect(MQTT_HOST, MQTT_PORT)) {
      mqttClient.subscribe(topic("commands"), 1);
      Serial.println("MQTT conectado");
    } else {
      Serial.print("MQTT error: "); Serial.println(mqttClient.connectError());
    }
  }
}

void readSensors(unsigned long now) {
  if (now - lastDht >= DHT_INTERVAL_MS) {
    lastDht = now;
    float t = dht.readTemperature(), h = dht.readHumidity();
    if (!isnan(t) && !isnan(h)) { rawTemperature = t; humidity = h; dhtValid = true; }
    else dhtValid = false;
  }
  if (now - lastSmoke >= SMOKE_INTERVAL_MS) {
    lastSmoke = now; rawSmoke = analogRead(PIN_HUMO);
    smokeReady = now - systemStartedAt >= MQ2_WARMUP_MS;
  }
  if (now - lastWater >= WATER_INTERVAL_MS) {
    lastWater = now; rawWater = analogRead(PIN_AGUA);
    waterLow = rawWater < config.waterLowThreshold;
    waterPercent = calculateWaterPercent(rawWater);
    digitalWrite(LED_AZUL, waterLow ? HIGH : LOW);
  }
  effectiveTemperature = temperatureSimulated ? simulatedTemperature : rawTemperature;
  effectiveSmoke = smokeSimulated ? simulatedSmoke : rawSmoke;
}

float calculateWaterPercent(int value) {
  if (config.waterFull <= config.waterEmpty) return 0;
  float result = 100.0f * (value - config.waterEmpty) / (config.waterFull - config.waterEmpty);
  return constrain(result, 0.0f, 100.0f);
}

void evaluateSystem() {
  const bool temperatureDanger = !isnan(effectiveTemperature) && effectiveTemperature > config.temperatureThreshold;
  const bool smokeDanger = smokeSimulated ? effectiveSmoke >= config.smokeThreshold : smokeReady && effectiveSmoke >= config.smokeThreshold;
  emergency = temperatureDanger || smokeDanger;
  alarmOn = emergency;
  bool desiredPump = emergency;
  if (pumpMode == FORCED_ON) desiredPump = true;
  else if (pumpMode == FORCED_OFF) desiredPump = false;
  if (desiredPump != pumpOn) setPump(desiredPump);
}

void enforceFailSafe(unsigned long now) {
  if (remoteControlActive && now - lastValidCommandAt > COMMAND_TIMEOUT_MS) {
    temperatureSimulated = false; smokeSimulated = false;
    pumpMode = AUTOMATIC; remoteControlActive = false; lastCommandId = "failsafe";
    Serial.println("FAILSAFE: retorno a sensores y bomba automática");
  }
}

void setPump(bool enabled) {
  pumpOn = enabled;
  digitalWrite(PIN_RELE, RELE_ACTIVO_LOW ? (enabled ? LOW : HIGH) : (enabled ? HIGH : LOW));
}

void updateAlarmOutputs(unsigned long now) {
  if (!alarmOn) {
    digitalWrite(LED_ROJO, LOW); noTone(PIN_BUZZER); ledState = false; return;
  }
  if (now - lastLed >= LED_INTERVAL_MS) {
    lastLed = now; ledState = !ledState; digitalWrite(LED_ROJO, ledState ? HIGH : LOW);
  }
  if (now - lastBuzzer >= BUZZER_INTERVAL_MS) {
    lastBuzzer = now; buzzerHigh = !buzzerHigh; tone(PIN_BUZZER, buzzerHigh ? 2500 : 1500);
  }
}

void onMqttMessage(int messageSize) {
  String payload;
  while (mqttClient.available()) payload += (char)mqttClient.read();
  JsonDocument doc;
  DeserializationError error = deserializeJson(doc, payload);
  if (error) { Serial.println("Orden JSON inválida"); return; }
  String commandId = doc["commandId"] | "";
  if (commandId.length() == 0) return;
  if (commandId == lastCommandId && commandId != "sync") { publishAck(commandId, "Duplicate", "Orden ya aplicada"); return; }

  const char* requestedMode = doc["pumpMode"] | "Automatic";
  pumpMode = strcmp(requestedMode, "ForcedOn") == 0 ? FORCED_ON : strcmp(requestedMode, "ForcedOff") == 0 ? FORCED_OFF : AUTOMATIC;
  temperatureSimulated = doc["temperatureSimulationEnabled"] | false;
  simulatedTemperature = constrain((float)(doc["simulatedTemperatureC"] | 24.0), 0.0f, 80.0f);
  smokeSimulated = doc["smokeSimulationEnabled"] | false;
  simulatedSmoke = constrain((int)(doc["simulatedSmokeAdc"] | 0), 0, 1023);
  PersistentConfig updated = config;
  updated.temperatureThreshold = constrain((float)(doc["temperatureThresholdC"] | config.temperatureThreshold), 0.0f, 80.0f);
  updated.smokeThreshold = constrain((int)(doc["smokeThresholdAdc"] | config.smokeThreshold), 0, 1023);
  updated.waterLowThreshold = constrain((int)(doc["waterLowThresholdAdc"] | config.waterLowThreshold), 0, 1023);
  updated.waterEmpty = constrain((int)(doc["waterEmptyAdc"] | config.waterEmpty), 0, 1023);
  updated.waterFull = constrain((int)(doc["waterFullAdc"] | config.waterFull), 0, 1023);
  if (updated.waterFull > updated.waterEmpty && updated.waterLowThreshold >= updated.waterEmpty && updated.waterLowThreshold <= updated.waterFull)
    saveConfigurationIfChanged(updated);
  lastValidCommandAt = millis(); remoteControlActive = true; lastCommandId = commandId;
  publishAck(commandId, "Applied", "Configuración aplicada");
}

void publishTelemetry() {
  JsonDocument doc;
  doc["deviceId"] = DEVICE_ID; doc["bootId"] = bootId; doc["sequence"] = ++sequenceNumber;
  doc["uptimeMs"] = millis(); doc["firmwareVersion"] = FIRMWARE_VERSION;
  if (dhtValid) { doc["rawTemperatureC"] = rawTemperature; doc["humidityPercent"] = humidity; }
  else { doc["rawTemperatureC"] = nullptr; doc["humidityPercent"] = nullptr; }
  if (!isnan(effectiveTemperature)) doc["effectiveTemperatureC"] = effectiveTemperature; else doc["effectiveTemperatureC"] = nullptr;
  doc["rawSmokeAdc"] = rawSmoke; doc["effectiveSmokeAdc"] = effectiveSmoke;
  doc["rawWaterAdc"] = rawWater; doc["waterPercent"] = waterPercent;
  doc["temperatureSimulated"] = temperatureSimulated; doc["smokeSimulated"] = smokeSimulated;
  doc["dhtValid"] = dhtValid; doc["smokeReady"] = smokeReady; doc["emergency"] = emergency;
  doc["pumpOn"] = pumpOn; doc["alarmOn"] = alarmOn; doc["waterLow"] = waterLow;
  doc["rssiDbm"] = WiFi.RSSI(); doc["pumpMode"] = pumpModeName(); doc["lastCommandId"] = lastCommandId;
  String payload; serializeJson(doc, payload);
  mqttClient.beginMessage(topic("telemetry"), payload.length(), false, 0);
  mqttClient.print(payload); mqttClient.endMessage();
}

void publishAck(const String& commandId, const char* status, const char* message) {
  JsonDocument doc; doc["deviceId"] = DEVICE_ID; doc["commandId"] = commandId;
  doc["status"] = status; doc["message"] = message;
  String payload; serializeJson(doc, payload);
  mqttClient.beginMessage(topic("ack"), payload.length(), false, 1);
  mqttClient.print(payload); mqttClient.endMessage();
}

void loadConfiguration() {
  PersistentConfig stored; EEPROM.get(0, stored);
  if (stored.magic == config.magic && stored.waterFull > stored.waterEmpty) config = stored;
}
void saveConfigurationIfChanged(const PersistentConfig& updated) {
  if (memcmp(&config, &updated, sizeof(PersistentConfig)) == 0) return;
  config = updated; EEPROM.put(0, config);
}
