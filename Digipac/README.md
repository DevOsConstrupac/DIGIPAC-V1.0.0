# Digipac · backend, frontend y guía rápida de configuración

| Carpeta | Contenido |
|---|---|
| `Digipac/` | API .NET 10 (EF Core, SQL Server) |
| `Digipac.Tests/` | Pruebas xUnit |
| `Digipac-Front/` | Angular 21 ([README propio](Digipac-Front/README.md)) |
| `e2e/` | E2E contra SQL Server (`run-accounting-e2e.ps1`) |
| `Digipac/Documentation/` | Documentación funcional y técnica |

Documentos clave:
- [Logistica.md](Digipac/Documentation/Logistica.md): ruteo y mapas.
- [DatosMuestra.md](Digipac/Documentation/DatosMuestra.md): datos de prueba.
- [Contabilidad.md](Digipac/Documentation/Contabilidad.md) y [Comercial.md](Digipac/Documentation/Comercial.md).
- [ValidacionYPruebas.md](Digipac/Documentation/ValidacionYPruebas.md).
- [NotasDeVersion.md](Digipac/Documentation/NotasDeVersion.md): cambios de la **1.0.1 Beta**, dominios de Google Cloud y despliegue en Docker.
- [GuionDemo.md](Digipac/Documentation/GuionDemo.md): datos de demostración en `DIGIPAC_PRUEBA` (http://localhost:4280), recorrido de punta a punta y cómo revertirlo (`e2e/demo`).
- [Despliegue.md](Digipac/Documentation/Despliegue.md): arranque de la API, entornos, puertos y cómo compartir la demo en la red de la oficina.

## 0. Entornos (versión 1.0.1 Beta)

| | Producción local | Demostración / pruebas |
|---|---|---|
| URL | http://localhost:4200 (publicado en `0.0.0.0:4200`) | http://localhost:4280 o http://127.0.0.1:4280 (solo en este equipo, `127.0.0.1:4280`) |
| Base de datos | `LOGAPI_CON` | `DIGIPAC_PRUEBA` |
| Contenedores | `digipac-frontend` y `digipac-backend` (`docker compose`) | `digipac-front-prueba` y `digipac-api-prueba` (`e2e\demo\prueba_stack.ps1`) |
| PAC | Según `.env` (`PAC_SANDBOX_MODE`) | Sandbox; timbrado en segundo plano apagado (`Cfdi__BackgroundStamping=false`) |
| Usuarios | Los reales | `direccion`, `contabilidad`, `ventas`, `logistica`, `almacen` y `chofer` `.demo@digipac.local`, contraseña `Demo#Digipac2026` |

Los dos entornos comparten el contenedor `digipac-sqlserver` y la red `digipac-net`, pero cada uno usa su propia base.
`DIGIPAC_E2E` es la base desechable de la suite E2E (§3) y no se usa para la demo.

Demostración (desde `Digipac\e2e\demo`):

| Acción | Comando |
|---|---|
| Levantar el entorno de demo | `.\prueba_stack.ps1 up` |
| Sembrar los datos (idempotente) | `python seed_demo.py` |
| Volver al estado «demo lista» antes de cada ensayo | `.\reset_demo.ps1 -To lista` |
| Quitar todo lo sembrado | `.\reset_demo.ps1 -To pre` |
| Apagar el entorno de demo | `.\prueba_stack.ps1 down` |

El recorrido de 18 pasos está en [GuionDemo.md](Digipac/Documentation/GuionDemo.md). Para abrir la demo desde otra
computadora de la oficina (`0.0.0.0:4280`), sigue [Despliegue.md](Digipac/Documentation/Despliegue.md#compartir-la-demo-en-la-red-local).
Google Maps solo funciona en los orígenes autorizados en la llave del navegador
([NotasDeVersion.md](Digipac/Documentation/NotasDeVersion.md#configuración-requerida-en-google-cloud-llave-del-navegador)).

## 1. Correo real para «Olvidé mi contraseña»

Mientras `Email:Smtp:Host` esté vacío, **ningún correo llega a una bandeja real**:

| Entorno | Qué pasa con los correos |
|---|---|
| Development | Se guardan como `.eml` en `Digipac/App_Data/mail-outbox`. Esa carpeta está en `.gitignore` y nunca debe subirse, porque los archivos contienen enlaces con token. |
| Producción | La solicitud se canaliza como ticket a IT. |

Para enviar de verdad con Gmail:

1. En la cuenta de Google que enviará los correos, activa la **verificación en dos pasos**.
2. Entra a *Cuenta de Google → Seguridad → Verificación en dos pasos → **Contraseñas de aplicación***. Crea una («Digipac») y copia las 16 letras. Los espacios se pueden dejar: la API los quita.
3. Coloca los datos en **uno** de estos lugares (de menor a mayor precedencia):

   | Dónde | Cuándo usarlo | Claves |
   |---|---|---|
   | `.env` en la raíz del repositorio (copia de `.env.example`) | `docker compose` y, en Development, también `dotnet run` | `SMTP_HOST=smtp.gmail.com`, `SMTP_PORT=587`, `SMTP_ENABLE_SSL=true`, `SMTP_USER=tu.cuenta@gmail.com`, `SMTP_PASSWORD=<contraseña de aplicación>`, `SMTP_FROM=tu.cuenta@gmail.com` |
   | user-secrets (recomendado en desarrollo local) | `dotnet run` | `dotnet user-secrets set "Email:Smtp:Host" "smtp.gmail.com"` y las demás claves `Email:Smtp:Port`, `EnableSsl`, `User`, `Password` y `From` |
   | Variables de entorno del servidor | Producción | `Email__Smtp__Host`, `Email__Smtp__Port`, `Email__Smtp__EnableSsl`, `Email__Smtp__User`, `Email__Smtp__Password`, `Email__Smtp__From` |

   `appsettings.json` trae los valores vacíos a propósito. Los vacíos cuentan como «no configurado» y nunca se ponen
   contraseñas ahí. También se acepta la sección `Smtp:*` (por ejemplo, `Smtp:Host`), pero `Email:Smtp` tiene prioridad.
4. Aplica el cambio en la API:
   - **Docker (producción local):** desde la raíz del repositorio, recrea **solo** el backend para que lea el `.env`
     nuevo: `docker compose up -d --force-recreate --no-deps backend`. Un `docker restart` no basta, porque conserva
     las variables con las que se creó el contenedor. `--no-deps` evita tocar `digipac-sqlserver` y `digipac-frontend`.
   - **`dotnet run`:** detén y vuelve a iniciar la API.
   - **Entorno de demo (`:4280`):** `prueba_stack.ps1` no pasa las variables `SMTP_*`, así que la demo no envía correos reales.

   En la bitácora de arranque (`docker logs digipac-backend`) debe aparecer
   `Correo de restablecimiento de contraseña: SMTP smtp.gmail.com:587 (STARTTLS/SSL sí, usuario t***@gmail.com)`.
   - Si la configuración está incompleta, la línea sale como **error** con el motivo, por ejemplo «Falta Email:Smtp:Password» o «El puerto 465 no es compatible».
   - Si los valores vienen del `.env`, se registra cuáles claves se tomaron (solo los nombres).
5. Como IT, entra a **IT → Diagnóstico → Correo de recuperación de contraseña**. Revisa el modo y los problemas, y pulsa
   **«Enviar correo de prueba»**.
   - Si Gmail rechaza el envío, el resultado explica la acción concreta: contraseña de aplicación, remitente, puerto o firewall.
   - Por API: `GET /api/diagnostics/email` y `POST /api/diagnostics/email/test` con `{ "to": "correo@dominio" }`. Solo el rol IT tiene acceso y se limita a 5 cada 15 minutos por IP.

Otros proveedores (siempre con el puerto **587** y `EnableSsl=true`):

| Proveedor | Host | Usuario |
|---|---|---|
| Microsoft 365 / Outlook | `smtp.office365.com` | La cuenta. Requiere SMTP AUTH habilitado. |
| SendGrid | `smtp.sendgrid.net` | `apikey`. La contraseña es la API key. |
| Amazon SES | `email-smtp.<región>.amazonaws.com` | Credenciales SMTP de SES. |

| Síntoma | Causa probable |
|---|---|
| «5.7.0 Authentication Required» o «Username and Password not accepted» | Se usó la contraseña normal de Gmail; usa la de aplicación. |
| Tiempo de espera agotado | El firewall o el proveedor bloquea la salida al 587, o se configuró el 465. |
| El correo llega a spam | `SMTP_FROM` distinto de la cuenta autenticada, o falta SPF/DKIM del dominio propio. |
| Sigue apareciendo «.eml en la carpeta de recogida» | `Email:Smtp:Host` no llegó a la API: revisa dónde lo colocaste y reinicia. |

La E2E nunca envía correos reales: ejecuta la API con `Email__Smtp__IgnoreDotEnv=true` y una carpeta de recogida temporal.

## 2. Datos muestra para probar en el navegador

Con la API en Development entra como IT a **IT → Diagnóstico → Datos muestra → «Cargar datos muestra»**, o haz
`POST /api/dev/demo-data` como IT o Dirección. La carga crea en Mérida:
- Clientes con buró, crédito activo y crédito pendiente.
- Ventas PUE y PPD con CFDI, CxC y REP.
- El corte del día abierto.
- 5 pedidos para rutear, 4 de ellos en la Zona Norte.

Es idempotente. Detalle y recorrido sugerido en [DatosMuestra.md](Digipac/Documentation/DatosMuestra.md).

## 3. Pruebas

Resultado vigente (1.0.1 Beta, 19/11/2026): backend **383/383** y frontend **206/206** en 38 archivos
([ValidacionYPruebas.md §10](Digipac/Documentation/ValidacionYPruebas.md#10-verificación-de-la-versión-101-beta-19112026)).

| Suite | Comando (desde `Digipac/`) |
|---|---|
| .NET (en el contenedor del SDK; Smart App Control bloquea las DLL en Windows) | `docker run --rm -v "${PWD}\Digipac:/src/Digipac:ro" -v "${PWD}\Digipac.Tests:/src/Digipac.Tests:ro" mcr.microsoft.com/dotnet/sdk:10.0 sh -c "mkdir /work && cd /src && tar --exclude=bin --exclude=obj -cf - Digipac Digipac.Tests \| tar -xf - -C /work && cd /work && dotnet test Digipac.Tests/Digipac.Tests.csproj"` |
| Angular | `cd Digipac-Front; npx ng test --watch=false; npx ng build` |
| E2E contra SQL Server (base aislada `DIGIPAC_E2E`, se crea y se borra en cada corrida) | `powershell -NoProfile -ExecutionPolicy Bypass -File e2e\run-accounting-e2e.ps1` |
