'use strict';
const $ = (id) => document.getElementById(id);
const originUrl = location.pathname.startsWith('/compartir/') ? location.origin : 'https://localhost:7001';
const statusText = (text) => ($('status').textContent = text);
let auth,
  deviceId,
  pending,
  active,
  stream,
  peer,
  hub,
  timer,
  expires,
  processing = false;
let polling = false;
const embedded = window.parent !== window && new URLSearchParams(location.search).has('integrado');
const parentOrigin = originUrl === 'https://localhost:7001' ? 'http://localhost:4200' : location.origin;
if (embedded) {
  document.body.classList.add('embedded');
  $('login').hidden = true;
  $('logout').textContent = 'Desconectar equipo';
  statusText('Preparando tu código…');
  window.addEventListener('message', async (event) => {
    if (event.source !== window.parent || event.origin !== parentOrigin ||
        event.data?.type !== 'javidesk-sharing-session' || auth) return;
    auth = event.data.session;
    clearInterval(readyTimer);
    try {
      await register();
      timer = setInterval(poll, 3500);
    } catch {
      await api('auth/logout', { refreshToken: auth.refreshToken }).catch(() => {});
      auth = null;
      window.parent.postMessage({ type: 'javidesk-sharing-failed' }, parentOrigin);
    }
  });
  const notifyReady = () => window.parent.postMessage({ type: 'javidesk-sharing-ready' }, parentOrigin);
  const readyTimer = setInterval(notifyReady, 800);
  notifyReady();
}

async function api(path, body) {
  const headers = {};
  if (auth) headers.Authorization = 'Bearer ' + auth.accessToken;
  if (body !== undefined) headers['Content-Type'] = 'application/json';
  const response = await fetch(originUrl + '/api/' + path, {
    method: body === undefined ? 'GET' : 'POST',
    headers,
    body: JSON.stringify(body),
    signal: AbortSignal.timeout(10000),
    credentials: 'omit',
  });
  if (!response.ok) throw new Error(String(response.status));
  if (response.status !== 204) return (await response.json()).data;
}

// La identidad local se genera una vez por perfil. Los JWT y el código solo viven en memoria.
async function register() {
  const installation =
    localStorage.getItem('installation') ??
    Array.from(crypto.getRandomValues(new Uint8Array(32)), (n) => n.toString(16).padStart(2, '0')).join(
      '',
    );
  localStorage.setItem('installation', installation);
  const result = await api('host', { installation, name: $('name').value.trim() });
  deviceId = result.device.id;
  $('code').textContent = result.pairingCode.match(/.{3}/g).join(' ');
  expires = Date.now() + 600000;
  $('login').hidden = true;
  $('host').hidden = false;
  statusText('Esperando solicitudes. No se está compartiendo la pantalla.');
}
$('login').onsubmit = async (event) => {
  event.preventDefault();
  if ($('start').disabled) return;
  $('start').disabled = true;
  try {
    auth = await api('auth/login', { email: $('email').value.trim(), password: $('password').value });
    await register();
    timer = setInterval(poll, 3500);
  } catch {
    if (auth) await api('auth/logout', { refreshToken: auth.refreshToken }).catch(() => {});
    auth = null;
    statusText('No se pudo vincular. Revisa las credenciales, el nombre y la API local.');
  } finally {
    $('password').value = '';
    $('start').disabled = false;
  }
};
$('rotate').onclick = async () => {
  $('rotate').disabled = true;
  try {
    await register();
  } catch {
    statusText('No se pudo renovar el código.');
  } finally {
    $('rotate').disabled = false;
  }
};

function displayRequest(request) {
  pending = request;
  $('request').hidden = !pending;
  $('pair').hidden = !!pending || !!active;
  if (pending) {
    $('details').textContent =
      (pending.isGuest ? 'Invitado' : 'Cuenta registrada') +
      ' · Referencia ' +
      pending.id.slice(0, 8).toUpperCase();
    statusText('Esperando tu decisión. No se comparte ninguna ventana.');
  } else if (!active) statusText('Esperando solicitudes.');
}
async function poll() {
  if (polling || !deviceId) return;
  polling = true;
  try {
    await api('host/' + deviceId + '/presence', true);
    if (expires <= Date.now()) $('code').textContent = 'Caducado';
    if (processing) return;
    if (active) {
      const session = await api('sessions/' + active);
      if (session.status !== 2) await stop(false);
    } else {
      const requests = await api('sessions/pending/' + deviceId);
      if (!processing && !active && pending?.id !== requests.at(-1)?.id) displayRequest(requests.at(-1));
    }
  } catch {
    clearInterval(timer);
    await stop(false);
    statusText('Conexión interrumpida. Se detuvo la captura. Desconecta y vuelve a ingresar.');
    $('pair').hidden = true;
  } finally {
    polling = false;
  }
}

function release() {
  stream?.getTracks().forEach((track) => track.stop());
  stream = null;
  if (peer) {
    peer.onconnectionstatechange = null;
    peer.close();
    peer = null;
  }
  if (hub) {
    const old = hub;
    hub = null;
    void old.stop();
  }
  clearTimeout(connectionDeadline);
  clearTimeout(disconnectTimer);
  $('stop').hidden = true;
}
async function stop(notify = true) {
  const id = active;
  active = null;
  release();
  displayRequest(null);
  if (notify && id)
    await api('sessions/' + id + '/end', {}).catch(() =>
      statusText('Captura detenida. Cierre no confirmado.'),
    );
}
$('stop').onclick = () => stop();
window.addEventListener('pagehide', () => {
  release();
  if (embedded && auth?.refreshToken) {
    void fetch(originUrl + '/api/auth/logout', {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify({ refreshToken: auth.refreshToken }),
      keepalive: true,
    }).catch(() => {});
  }
});
$('reject').onclick = async () => {
  if (processing || !pending) return;
  processing = true;
  try {
    await api('sessions/' + pending.id + '/reject', {});
    displayRequest(null);
  } catch {
    statusText('No se pudo confirmar el rechazo. No se comparte la pantalla.');
  } finally {
    processing = false;
  }
};

let connectionDeadline;
let disconnectTimer;
async function share(id, capture) {
  const channel = new signalR.HubConnectionBuilder()
    .withUrl(originUrl + '/hubs/remote-session', {
      accessTokenFactory: () => auth?.accessToken ?? '',
      withCredentials: false,
    })
    .configureLogging(signalR.LogLevel.None)
    .build();
  hub = channel;
  channel.onclose(() => {
    if (hub === channel) void stop();
  });
  channel.on('SessionChanged', (s) => {
    if (s.id === active && s.status !== 2) void stop(false);
  });
  const track = capture.getVideoTracks()[0];
  await channel.start();
  await channel.invoke('JoinSession', id);
  if (active !== id || track.readyState !== 'live') throw new Error('cancelled');
  await api('sessions/' + id + '/approve', {});
  const iceServers = await api('sessions/' + id + '/ice');
  if (active !== id || track.readyState !== 'live') throw new Error('cancelled');
  const pc = new RTCPeerConnection({ iceServers });
  peer = pc;
  track.onended = () => {
    if (active === id) void stop();
  };
  pc.addTransceiver(track, { direction: 'sendonly', streams: [capture] });
  pc.onconnectionstatechange = () => {
    clearTimeout(disconnectTimer);
    if (pc.connectionState === 'connected') {
      clearTimeout(connectionDeadline);
      statusText('Compartiendo solo vídeo · ' + id.slice(0, 8).toUpperCase());
    }
    if (pc.connectionState === 'disconnected')
      disconnectTimer = setTimeout(() => {
        if (peer === pc) void stopVideo(id);
      }, 8000);
    if (pc.connectionState === 'failed') void stopVideo(id);
  };
  channel.on('SignalReceived', async (type, payload) => {
    if (type !== 'answer' || peer !== pc || pc.signalingState !== 'have-local-offer') return;
    try {
      await pc.setRemoteDescription({ type: 'answer', sdp: payload });
    } catch {
      await stop();
    }
  });
  connectionDeadline = setTimeout(() => {
    if (active === id) void stopVideo(id);
  }, 45000);
  await pc.setLocalDescription(await pc.createOffer());
  if (pc.iceGatheringState !== 'complete')
    await new Promise((resolve) => {
      const finish = () => {
        clearTimeout(timeout);
        pc.onicegatheringstatechange = null;
        resolve();
      };
      const timeout = setTimeout(finish, 10000);
      pc.onicegatheringstatechange = () => {
        if (pc.iceGatheringState === 'complete') finish();
      };
    });
  if (active === id) await channel.invoke('SendSignal', id, 'offer', pc.localDescription.sdp);
}

async function stopVideo(id) {
  if (active !== id) return;
  await stop();
  if (!active && !pending)
    statusText('El vídeo no pudo conectar o se interrumpió. Si ocurre entre redes distintas, revisa el servidor TURN.');
}

$('approve').onclick = async () => {
  if (processing || !pending || active) return;
  processing = true;
  const id = pending.id;
  try {
    const capture = await navigator.mediaDevices.getDisplayMedia({
      video: { frameRate: { ideal: 15, max: 24 } },
      audio: false,
    });
    if (!auth || pending?.id !== id) {
      capture.getTracks().forEach((t) => t.stop());
      return;
    }
    stream = capture;
    active = id;
    displayRequest(null);
    $('stop').hidden = false;
    statusText('Captura local activa. Estableciendo la conexión de vídeo…');
    await share(id, capture);
  } catch {
    if (active === id) await stop();
    statusText('No se está compartiendo. Se canceló la selección o falló la conexión.');
  } finally {
    processing = false;
  }
};
$('logout').onclick = async () => {
  $('logout').disabled = true;
  clearInterval(timer);
  await stop();
  $('host').hidden = true;
  $('code').textContent = '';
  const device = deviceId;
  deviceId = null;
  await api('host/' + device + '/presence', false).catch(() => {});
  await api('auth/logout', { refreshToken: auth.refreshToken }).catch(() => {});
  auth = null;
  $('login').hidden = embedded;
  if (embedded) window.parent.postMessage({ type: 'javidesk-sharing-ended' }, parentOrigin);
  $('logout').disabled = false;
  statusText('Captura detenida. Equipo desconectado.');
};
