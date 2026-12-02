(() => {
  const byId = id => document.getElementById(id);
  const setText = (id, value) => { const el = byId(id); if (el) el.textContent = value; };
  let latest = null, audioEnabled = false, audioContext = null, sirenTimer = null;
  function clock() {
    const now = new Date();
    setText('clockDate', new Intl.DateTimeFormat('es-CL', { weekday: 'long', day: 'numeric', month: 'long' }).format(now));
    setText('clockTime', now.toLocaleTimeString('es-CL', { hour: '2-digit', minute: '2-digit', hour12: false }));
    setText('clockSeconds', now.toLocaleTimeString('es-CL', { second: '2-digit' }).slice(-2));
  }
  function siren(active) {
    if (!audioEnabled || !active) { if (sirenTimer) clearInterval(sirenTimer); sirenTimer = null; return; }
    if (sirenTimer) return;
    const pulse = () => {
      const osc = audioContext.createOscillator(), gain = audioContext.createGain();
      osc.frequency.value = Math.floor(Date.now() / 450) % 2 ? 860 : 620;
      gain.gain.value = Number(byId('soundVolume')?.value ?? .55) * .12;
      osc.connect(gain).connect(audioContext.destination); osc.start(); osc.stop(audioContext.currentTime + .32);
    };
    pulse(); sirenTimer = setInterval(pulse, 420);
  }
  function render(state) {
    if (!state) return; latest = state;
    byId('dashboardRoot')?.classList.toggle('is-emergency', state.emergency);
    const hero = document.querySelector('.hero-status');
    if (hero) { hero.classList.toggle('danger', state.emergency); hero.classList.toggle('safe', !state.emergency); }
    setText('heroIcon', state.emergency ? '🔥' : '✓'); setText('modeLabel', state.emergency ? 'MODO EMERGENCIA' : 'RELOJ AMBIENTAL');
    setText('statusTitle', state.emergency ? '¡Incendio detectado!' : 'Ambiente protegido');
    setText('statusSubtitle', state.emergency ? 'Respuesta automática activada' : 'Monitoreo continuo en habitación principal');
    setText('temperatureValue', state.temperatureC == null ? '— °C' : Number(state.temperatureC).toFixed(1) + ' °C');
    setText('humidityValue', state.humidityPercent == null ? '— %' : Math.round(state.humidityPercent) + ' %');
    setText('smokeValue', state.smokeAdc + ' ADC'); setText('waterValue', Math.round(state.waterPercent) + ' %');
    setText('temperatureSource', state.temperatureSimulated ? 'Simulada' : 'Sensor DHT11');
    setText('smokeSource', state.smokeSimulated ? 'Simulado' : (state.smokeReady ? 'Sensor MQ-2' : 'Calentando'));
    setText('waterStatus', state.waterLow ? 'Nivel bajo' : 'Disponible'); setText('pumpMode', state.pumpMode);
    const conn = byId('connectionState');
    if (conn) { conn.classList.toggle('online', state.connected); conn.classList.toggle('offline', !state.connected); conn.querySelector('strong').textContent = state.connected ? 'En línea' : 'Sin conexión'; }
    setText('lastUpdate', state.receivedAtUtc ? 'hace ' + state.ageSeconds + ' s' : 'Esperando dispositivo');
    const pump = byId('pumpState'); if (pump) pump.querySelector('strong').textContent = state.pumpOn ? 'Activada' : 'En espera';
    const sprinkler = byId('sprinklerState'); if (sprinkler) sprinkler.querySelector('strong').textContent = state.pumpOn ? 'En funcionamiento' : 'Preparado';
    const alarm = byId('alarmState'); if (alarm) alarm.querySelector('strong').textContent = state.alarmOn ? 'Activa' : 'Preparada';
    setText('adminTemperature', state.temperatureC == null ? '— °C' : Number(state.temperatureC).toFixed(1) + ' °C');
    setText('adminSmoke', state.smokeAdc + ' ADC'); setText('adminWater', Math.round(state.waterPercent) + ' %');
    setText('adminEmergency', state.emergency ? 'EMERGENCIA' : 'PROTEGIDO'); setText('adminAge', 'hace ' + state.ageSeconds + ' s');
    setText('adminConnection', state.connected ? 'Dispositivo conectado' : 'Dispositivo sin conexión'); siren(state.emergency);
  }
  async function poll() { try { const response = await fetch('/api/public/state', { cache: 'no-store' }); if (response.ok) render(await response.json()); } catch (_) {} }
  async function connectSignalR() {
    if (!window.signalR) { setInterval(poll, 3000); return; }
    const connection = new signalR.HubConnectionBuilder().withUrl('/hubs/telemetry').withAutomaticReconnect().build();
    connection.on('telemetry', render);
    connection.on('technicalTelemetry', state => {
      setText('techDht', state.dhtValid ? 'Lectura válida' : 'Sin datos'); setText('techMq', state.smokeReady ? 'Disponible' : 'Calentando');
      setText('techRawSmoke', state.rawSmokeAdc + ' ADC'); setText('techRawWater', state.rawWaterAdc + ' ADC');
      setText('techRssi', state.rssiDbm + ' dBm'); setText('techFirmware', state.firmwareVersion); setText('techCommand', state.lastCommandId || '—');
      const seconds = Math.floor(state.uptimeMs / 1000);
      setText('techUptime', Math.floor(seconds / 86400) + 'd ' + String(Math.floor(seconds / 3600) % 24).padStart(2,'0') + ':' + String(Math.floor(seconds / 60) % 60).padStart(2,'0') + ':' + String(seconds % 60).padStart(2,'0'));
    });
    try { await connection.start(); } catch (_) { setTimeout(connectSignalR, 3000); }
    setInterval(poll, 10000);
  }
  document.addEventListener('DOMContentLoaded', () => {
    clock(); setInterval(clock, 1000); poll(); connectSignalR();
    byId('soundToggle')?.addEventListener('click', async event => {
      audioEnabled = !audioEnabled;
      if (audioEnabled) { audioContext ??= new (window.AudioContext || window.webkitAudioContext)(); await audioContext.resume(); }
      event.currentTarget.textContent = audioEnabled ? '🔇 Silenciar' : '🔊 Activar sonido';
      event.currentTarget.setAttribute('aria-pressed', String(audioEnabled)); siren(Boolean(latest?.emergency));
    });
    document.querySelectorAll('[data-dialog-open]').forEach(button => button.addEventListener('click', () => byId(button.dataset.dialogOpen)?.showModal()));
    document.querySelectorAll('[data-dialog-close]').forEach(button => button.addEventListener('click', () => button.closest('dialog')?.close()));
    document.querySelectorAll('.slider-row input').forEach(input => input.addEventListener('input', () => { input.nextElementSibling.value = input.value + (input.name.includes('Temperature') ? ' °C' : ' ADC'); }));
    document.querySelectorAll('input[name=PumpMode]').forEach(input => input.addEventListener('change', () => { const box = byId('forcedOffConfirm'); if (box) box.hidden = input.value !== 'ForcedOff' || !input.checked; }));
    const checkedMode = document.querySelector('input[name=PumpMode]:checked'); if (checkedMode?.value === 'ForcedOff' && byId('forcedOffConfirm')) byId('forcedOffConfirm').hidden = false;
    ['controlForm','configurationForm'].forEach(id => byId(id)?.addEventListener('submit', submitAdminForm));
  });
  async function submitAdminForm(event) {
    event.preventDefault();
    const form = event.currentTarget, notice = byId('adminNotice'), button = form.querySelector('button[type=submit]'); button.disabled = true;
    try {
      const response = await fetch(form.action, { method: 'POST', body: new FormData(form), headers: { 'X-Requested-With': 'fetch' } });
      let body = {}; try { body = await response.json(); } catch (_) {}
      notice.hidden = false; notice.classList.toggle('error', !response.ok);
      notice.textContent = response.ok ? 'Orden enviada · ' + (body.commandId?.slice(0, 8) ?? 'guardado') : (body.error || body.title || 'No se pudo aplicar el cambio.');
    } catch (_) { notice.hidden = false; notice.classList.add('error'); notice.textContent = 'No se pudo contactar al servidor.'; }
    finally { button.disabled = false; }
  }
})();
