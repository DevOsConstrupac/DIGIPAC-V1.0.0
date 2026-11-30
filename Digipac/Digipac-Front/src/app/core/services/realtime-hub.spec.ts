import { resolveHubSocketUrl } from './realtime-hub';

describe('resolveHubSocketUrl', () => {
  it('convierte una URL absoluta http en ws', () => {
    expect(resolveHubSocketUrl('http://localhost:5174/hubs/notifications')?.toString())
      .toBe('ws://localhost:5174/hubs/notifications');
  });

  it('resuelve una URL relativa contra el origen del sitio (proxy Nginx)', () => {
    expect(resolveHubSocketUrl('/hubs/notifications', 'https://digipac.construpac.com/tickets')?.toString())
      .toBe('wss://digipac.construpac.com/hubs/notifications');
  });

  it('respeta URLs que ya son ws/wss', () => {
    expect(resolveHubSocketUrl('wss://api.example.com/hubs/notifications')?.protocol).toBe('wss:');
  });

  it('devuelve null en lugar de lanzar con valores vacíos o inválidos', () => {
    expect(resolveHubSocketUrl('')).toBeNull();
    expect(resolveHubSocketUrl('   ')).toBeNull();
    expect(resolveHubSocketUrl(undefined)).toBeNull();
    expect(resolveHubSocketUrl('/hubs/notifications', 'no-es-una-url')).toBeNull();
    expect(resolveHubSocketUrl('ftp://host/hubs')).toBeNull();
  });
});
