/**
 * Cliente mínimo de SignalR (protocolo JSON sobre WebSocket) sin dependencias externas.
 *
 * Implementa exactamente lo que necesita la app: conexión directa por WebSocket
 * (skipNegotiation), handshake, recepción de invocaciones del servidor, ping de keep-alive
 * y reconexión automática con espera progresiva. Compatible con ASP.NET Core SignalR.
 */

const RECORD_SEPARATOR = '\u001e';

/** Tipos de mensaje del protocolo SignalR. */
const MessageType = {
  Invocation: 1,
  Ping: 6,
  Close: 7,
} as const;

export type HubState = 'disconnected' | 'connecting' | 'connected' | 'reconnecting';

export interface HubOptions {
  /** URL http(s) del hub, p. ej. http://localhost:5174/hubs/notifications */
  url: string;
  /** Se invoca en cada (re)conexión para usar siempre el token vigente. */
  accessTokenFactory: () => string | null;
  /** Esperas entre reintentos (ms). El último valor se repite indefinidamente. */
  retryDelaysMs?: number[];
  onStateChange?: (state: HubState) => void;
  /** Se invoca tras una reconexión exitosa (para resincronizar datos). */
  onReconnected?: () => void;
}

type Handler = (...args: unknown[]) => void;

export class RealtimeHub {
  private socket: WebSocket | null = null;
  private readonly handlers = new Map<string, Handler[]>();
  private readonly retryDelays: number[];
  private retryAttempt = 0;
  private retryTimer: ReturnType<typeof setTimeout> | null = null;
  private pingTimer: ReturnType<typeof setInterval> | null = null;
  private stopped = true;
  private handshakeDone = false;
  private buffer = '';
  private everConnected = false;

  state: HubState = 'disconnected';

  constructor(private readonly options: HubOptions) {
    this.retryDelays = options.retryDelaysMs?.length ? options.retryDelaysMs : [0, 2000, 5000, 10000, 30000, 60000];
  }

  on(target: string, handler: Handler): void {
    const key = target.toLowerCase();
    this.handlers.set(key, [...(this.handlers.get(key) ?? []), handler]);
  }

  start(): void {
    if (!this.stopped) {
      return;
    }

    this.stopped = false;
    this.retryAttempt = 0;
    this.open();
  }

  stop(): void {
    this.stopped = true;
    this.clearTimers();

    const socket = this.socket;
    this.socket = null;

    if (socket && socket.readyState <= WebSocket.OPEN) {
      socket.close(1000, 'client stop');
    }

    this.setState('disconnected');
  }

  private open(): void {
    const token = this.options.accessTokenFactory();

    if (!token) {
      this.stop();
      return;
    }

    this.setState(this.everConnected ? 'reconnecting' : 'connecting');
    this.handshakeDone = false;
    this.buffer = '';

    const wsUrl = new URL(this.options.url);
    wsUrl.protocol = wsUrl.protocol === 'https:' ? 'wss:' : 'ws:';
    wsUrl.searchParams.set('access_token', token);

    let socket: WebSocket;

    try {
      socket = new WebSocket(wsUrl.toString());
    } catch {
      this.scheduleReconnect();
      return;
    }

    this.socket = socket;

    socket.onopen = () => {
      socket.send(JSON.stringify({ protocol: 'json', version: 1 }) + RECORD_SEPARATOR);
    };

    socket.onmessage = (event: MessageEvent) => {
      if (typeof event.data === 'string') {
        this.receive(event.data);
      }
    };

    socket.onclose = () => {
      if (this.socket === socket) {
        this.socket = null;
        this.clearTimers();
        this.scheduleReconnect();
      }
    };

    socket.onerror = () => {
      // El cierre posterior (onclose) se encarga de reintentar.
    };
  }

  private receive(data: string): void {
    this.buffer += data;
    const frames = this.buffer.split(RECORD_SEPARATOR);
    this.buffer = frames.pop() ?? '';

    for (const frame of frames) {
      if (!frame) continue;

      let message: Record<string, unknown>;
      try {
        message = JSON.parse(frame) as Record<string, unknown>;
      } catch {
        continue;
      }

      if (!this.handshakeDone) {
        // Respuesta de handshake: "{}" o "{ error }".
        if (typeof message['error'] === 'string') {
          this.socket?.close(4000, 'handshake error');
          return;
        }

        this.handshakeDone = true;
        this.onConnected();
        continue;
      }

      switch (message['type']) {
        case MessageType.Invocation: {
          const target = String(message['target'] ?? '').toLowerCase();
          const args = Array.isArray(message['arguments']) ? (message['arguments'] as unknown[]) : [];
          for (const handler of this.handlers.get(target) ?? []) {
            try {
              handler(...args);
            } catch (error) {
              console.error('Error en el manejador de tiempo real', error);
            }
          }
          break;
        }
        case MessageType.Close:
          // El servidor cerró la conexión; onclose reintentará si corresponde.
          this.socket?.close(1000, 'server close');
          break;
        default:
          // Ping u otros mensajes: no requieren acción.
          break;
      }
    }
  }

  private onConnected(): void {
    const wasReconnect = this.everConnected;
    this.everConnected = true;
    this.retryAttempt = 0;
    this.setState('connected');

    // Keep-alive: el servidor desconecta a los clientes que no envían nada en 30 s.
    this.pingTimer = setInterval(() => {
      if (this.socket?.readyState === WebSocket.OPEN) {
        this.socket.send(JSON.stringify({ type: MessageType.Ping }) + RECORD_SEPARATOR);
      }
    }, 15000);

    if (wasReconnect) {
      this.options.onReconnected?.();
    }
  }

  private scheduleReconnect(): void {
    if (this.stopped) {
      this.setState('disconnected');
      return;
    }

    const delay = this.retryDelays[Math.min(this.retryAttempt, this.retryDelays.length - 1)];
    this.retryAttempt++;
    this.setState('reconnecting');
    this.retryTimer = setTimeout(() => this.open(), delay);
  }

  private clearTimers(): void {
    if (this.retryTimer) {
      clearTimeout(this.retryTimer);
      this.retryTimer = null;
    }

    if (this.pingTimer) {
      clearInterval(this.pingTimer);
      this.pingTimer = null;
    }
  }

  private setState(state: HubState): void {
    if (this.state !== state) {
      this.state = state;
      this.options.onStateChange?.(state);
    }
  }
}
