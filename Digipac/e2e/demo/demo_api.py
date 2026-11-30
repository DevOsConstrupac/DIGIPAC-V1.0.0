"""Cliente HTTP mínimo para la API de PRUEBAS (http://localhost:4280 → digipac-api-prueba → DIGIPAC_PRUEBA).

Nunca apunta a producción: se niega a correr si la URL no es la del entorno de pruebas aislado.
Las credenciales se leen del .env de la raíz del repositorio y no se imprimen.
"""
import json
import os
import pathlib
import urllib.error
import urllib.request
import uuid

BASE = os.environ.get("DIGIPAC_DEMO_URL", "http://localhost:4280")
if not BASE.rstrip("/").endswith(":4280"):
    raise SystemExit(f"Por seguridad este script solo corre contra el entorno de pruebas :4280 (recibido {BASE}).")

ROOT = pathlib.Path(__file__).resolve().parents[3]
DEMO_PASSWORD = "Demo#Digipac2026"


def env() -> dict:
    values = {}
    for line in (ROOT / ".env").read_text(encoding="utf-8").splitlines():
        if "=" in line and not line.lstrip().startswith("#"):
            key, value = line.split("=", 1)
            values[key.strip()] = value.strip().strip('"').strip("'")
    return values


class ApiError(Exception):
    def __init__(self, status, body):
        super().__init__(f"HTTP {status}: {body[:600]}")
        self.status = status
        self.body = body


class Api:
    def __init__(self, username: str | None = None, password: str | None = None):
        if username is None:
            values = env()
            username, password = values["BOOTSTRAP_ADMIN_USERNAME"], values["BOOTSTRAP_ADMIN_PASSWORD"]
        self.username = username
        self.token = None
        self.token = self.post("/api/auth/login", {"username": username, "password": password})["accessToken"]

    def call(self, method: str, path: str, body=None, headers=None, raw: bytes | None = None, content_type: str = "application/json"):
        data = raw if raw is not None else (json.dumps(body).encode("utf-8") if body is not None else None)
        request = urllib.request.Request(BASE + path, data=data, method=method)
        request.add_header("Content-Type", content_type)
        if self.token:
            request.add_header("Authorization", f"Bearer {self.token}")
        for key, value in (headers or {}).items():
            request.add_header(key, value)
        try:
            with urllib.request.urlopen(request, timeout=120) as response:
                raw = response.read()
                if not raw:
                    return None
                try:
                    return json.loads(raw)
                except ValueError:
                    return raw
        except urllib.error.HTTPError as error:
            raise ApiError(error.code, error.read().decode("utf-8", "replace")) from None

    def get(self, path):
        return self.call("GET", path)

    def post(self, path, body=None):
        return self.call("POST", path, body if body is not None else {})

    def put(self, path, body):
        return self.call("PUT", path, body)

    def post_form(self, path, fields: dict, files: dict | None = None):
        """multipart/form-data: fields = {nombre: valor}; files = {campo: (nombre, bytes, content_type)}."""
        boundary = "----digipac" + uuid.uuid4().hex
        body = bytearray()
        for name, value in fields.items():
            if value is None:
                continue
            body += f'--{boundary}\r\nContent-Disposition: form-data; name="{name}"\r\n\r\n{value}\r\n'.encode("utf-8")
        for name, (filename, content, content_type) in (files or {}).items():
            body += (f'--{boundary}\r\nContent-Disposition: form-data; name="{name}"; filename="{filename}"\r\n'
                     f"Content-Type: {content_type}\r\n\r\n").encode("utf-8") + content + b"\r\n"
        body += f"--{boundary}--\r\n".encode("utf-8")
        return self.call("POST", path, raw=bytes(body), content_type=f"multipart/form-data; boundary={boundary}")
