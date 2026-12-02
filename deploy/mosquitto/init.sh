#!/bin/sh
set -eu
PASSWORD_FILE=/mosquitto/data/passwords
ACL_FILE=/mosquitto/data/acl
rm -f "$PASSWORD_FILE"
cp /mosquitto/config/acl.source "$ACL_FILE"
mosquitto_passwd -b -c "$PASSWORD_FILE" backend "$MQTT_BACKEND_PASSWORD"
mosquitto_passwd -b "$PASSWORD_FILE" fireguard-uno-01 "$MQTT_DEVICE_PASSWORD"
chown -R mosquitto:mosquitto /mosquitto/data
chmod 600 "$PASSWORD_FILE"
chmod 600 "$ACL_FILE"
exec mosquitto -c /mosquitto/config/mosquitto.conf
