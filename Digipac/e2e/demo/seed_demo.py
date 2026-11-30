"""Datos de demostración de punta a punta para DIGIPAC_PRUEBA (entorno aislado http://localhost:4280).

Complementa el escenario base del servidor (POST /api/dev/demo-data: DEMO-FREC, DEMO-PEND, DEMO-RED, rutas Norte) con:
usuarios por rol, sucursales con dirección completa y coordenadas, unidad y chofer, clientes con crédito cerca del límite y
con datos fiscales a corregir, cotizaciones (vigente, convertida y cancelada), CFDI timbrado / con error / cancelado, y
pedidos del Poniente: dos asignados a una carga y dos pendientes de ruteo.

Todo pasa por la API real (mismas reglas que en operación). Es idempotente: lo ya creado se detecta por clave y se omite.
La única escritura directa en SQL es el ajuste del régimen fiscal de DEMO-CFDI (simula un cliente importado con datos
incorrectos) y se hace solo en la base DIGIPAC_PRUEBA.

Uso:  python seed_demo.py
"""
import datetime as dt
import json
import pathlib
import subprocess
import sys

from demo_api import DEMO_PASSWORD, Api, ApiError, env

HERE = pathlib.Path(__file__).resolve().parent
STATE_FILE = HERE / "demo_state.json"
DATABASE = "DIGIPAC_PRUEBA"  # única base que este script toca

# Catálogo muestra (SalesSampleDataSeed): precio de lista con IVA aparte y peso unitario en kg.
MATERIALS = {
    "CEM": ("SEED-CEM-GRIS-50", 245, 50), "MORT": ("SEED-MORT-50", 189, 50), "CAL": ("SEED-CAL-25", 89, 25),
    "VAR38": ("SEED-VAR-38", 168, 6.7), "VAR12": ("SEED-VAR-12", 289, 11.9), "ALAM": ("SEED-ALAM-REC", 48, 1),
    "BLOCK": ("SEED-BLOCK-15", 16.5, 12), "ARENA": ("SEED-ARENA-M3", 520, 1500), "GRAVA": ("SEED-GRAVA-M3", 560, 1600),
    "PVC": ("SEED-PVC-4", 285, 5.4),
}

USERS = [
    ("direccion.demo@digipac.local", "Direction", None),
    ("contabilidad.demo@digipac.local", "Accounting", None),
    ("ventas.demo@digipac.local", "Sales", "MTZ"),
    ("logistica.demo@digipac.local", "Logistics", "MTZ"),
    ("almacen.demo@digipac.local", "Warehouse", "MTZ"),
    ("chofer.demo@digipac.local", "Driver", "MTZ"),
]

BRANCHES = [
    # código, nombre, dirección, ciudad, estado, CP, lat, lng, serie
    ("SUC-NTE", "Sucursal Norte", "Calle 60 Norte #320, Col. Chuburná de Hidalgo", "Mérida", "Yucatán", "97205",
     21.010800, -89.614500, "N"),
    ("SUC-PTE", "Sucursal Poniente · Caucel", "Calle 59 #1080 x 108 y 110, Fracc. Ciudad Caucel", "Mérida", "Yucatán", "97314",
     20.998600, -89.703900, "C"),
    ("SUC-ORI", "Sucursal Oriente · Vergel", "Calle 20 #295 x 65 y 67, Fracc. Vergel III", "Mérida", "Yucatán", "97173",
     20.953900, -89.567700, "V"),
]

CUSTOMERS = {
    # Crédito activo de $80,000 a 30 días: la venta a crédito lo deja cerca del límite (≈91 %).
    "DEMO-LIM": dict(LegalName="CONSTRUCTORA PENINSULAR DEL MAYAB", TaxId="CPY140825AB6", FiscalRegime="601", CfdiUse="G03",
                     FiscalPostalCode="97130", ContactName="Ing. Fernanda Pech", Phone="9994405060",
                     Email="compras@peninsularmayab.mx", DefaultDeliveryAddress="Calle 31 #210, Fracc. Altabrisa, Mérida",
                     IsCreditCandidate=True, CreditLimit=80000, CreditDays=30, DeclaredMonthlyIncome=260000),
    # Datos fiscales a corregir en el Monitor fiscal SAT (régimen de persona física en un RFC de persona moral).
    "DEMO-CFDI": dict(LegalName="MATERIALES Y ACABADOS DEL CARIBE", TaxId="MAY180604AB3", FiscalRegime="601", CfdiUse="G03",
                      FiscalPostalCode="97000", ContactName="C.P. Rodrigo Euán", Phone="9995506070",
                      Email="facturacion@acabadoscaribe.mx", DefaultDeliveryAddress="Calle 62 #455, Centro, Mérida",
                      IsCreditCandidate=False, CreditDays=30, DeclaredMonthlyIncome=90000),
    # Cliente de contado del Poniente: cotizaciones y entregas en Caucel.
    "DEMO-PTE": dict(LegalName="CONSTRUCCIONES ITZAES DEL PONIENTE", TaxId="CIT120911AC1", FiscalRegime="601", CfdiUse="G03",
                     FiscalPostalCode="97314", ContactName="Arq. Gabriela Chi", Phone="9996607080",
                     Email="obras@itzaesponiente.mx", DefaultDeliveryAddress="Calle 59 #1210, Ciudad Caucel, Mérida",
                     IsCreditCandidate=False, CreditDays=30, DeclaredMonthlyIncome=120000),
}

# Entregas del Poniente (direcciones reales, coordenadas de 6 decimales).
WEST_STOPS = [
    ("pte-1", "DEMO-PTE", "Obra Caucel · Privada Los Álamos", "Calle 59 #1210 x 120, Ciudad Caucel, 97314 Mérida, Yuc.", 20.996100, -89.708300),
    ("pte-2", "DEMO-PTE", "Obra Francisco de Montejo", "Calle 51 #520 x 76, Fracc. Francisco de Montejo, 97203 Mérida, Yuc.", 21.016900, -89.659600),
    ("pte-3", None, "Arq. Luis Canché · Las Américas", "Calle 50 #317, Fracc. Las Américas, 97302 Mérida, Yuc.", 21.040300, -89.662800),
    ("pte-4", None, "Residencial Gran Santa Fe", "Calle 13 #88, Gran Santa Fe, 97314 Mérida, Yuc.", 21.008200, -89.690400),
]


def load_state():
    if STATE_FILE.exists():
        return json.loads(STATE_FILE.read_text(encoding="utf-8"))
    return {}


# Historial que cada cliente ENTREGÓ (ya no se consulta el buró): tipo, folio, score (None = el documento no lo trae),
# deuda mensual externa, dictamen, notas y si se adjunta PDF. Cubre score, sin score, favorable y desfavorable.
CREDIT_HISTORIES = {
    "DEMO-FREC": ("CustomerReport", "BC-2026-FREC", 834, 0, "Favorable", "Reporte de Buró de Crédito que trajo el cliente.", False),
    "DEMO-PEND": ("CustomerReport", "BC-2026-PEND", 708, 12000, "Favorable", "Reporte de Buró; deuda automotriz al corriente.", False),
    "DEMO-RED": ("CustomerReport", "BC-2026-RED", 506, 8000, "Unfavorable", "Score 506 y atrasos de más de 90 días en el reporte entregado.", False),
    "DEMO-LIM": ("CustomerReport", "BC-2026-LIM", 838, 0, "Favorable", "Reporte de Buró con historial de pago puntual (PDF adjunto).", True),
    "DEMO-CFDI": ("CommercialReferences", "REF-CARIBE-03", None, 4500, "Favorable", "Tres referencias de proveedores con pagos puntuales; sin score.", True),
    "DEMO-PTE": ("BankStatements", "EDO-ITZAES-0926", None, 0, "Unfavorable", "Estados de cuenta con sobregiros recurrentes: se mantiene solo contado.", False),
}


def demo_pdf(text):
    """PDF mínimo y válido (una página con una línea de texto) para el adjunto opcional del historial."""
    safe = text.encode("latin-1", "replace").decode("latin-1").replace("\\", "\\\\").replace("(", "\\(").replace(")", "\\)")
    stream = f"BT /F1 12 Tf 50 750 Td ({safe}) Tj ET".encode("latin-1")
    objects = [b"<< /Type /Catalog /Pages 2 0 R >>", b"<< /Type /Pages /Kids [3 0 R] /Count 1 >>",
               b"<< /Type /Page /Parent 2 0 R /MediaBox [0 0 612 792] /Contents 4 0 R /Resources << /Font << /F1 5 0 R >> >> >>",
               b"<< /Length " + str(len(stream)).encode() + b" >>\nstream\n" + stream + b"\nendstream",
               b"<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica >>"]
    pdf, offsets = bytearray(b"%PDF-1.4\n"), []
    for number, body in enumerate(objects, start=1):
        offsets.append(len(pdf))
        pdf += f"{number} 0 obj\n".encode() + body + b"\nendobj\n"
    xref = len(pdf)
    pdf += f"xref\n0 {len(objects) + 1}\n0000000000 65535 f \n".encode() + b"".join(f"{o:010d} 00000 n \n".encode() for o in offsets)
    pdf += f"trailer\n<< /Size {len(objects) + 1} /Root 1 0 R >>\nstartxref\n{xref}\n%%EOF\n".encode()
    return bytes(pdf)


def save_state(state):
    STATE_FILE.write_text(json.dumps(state, ensure_ascii=False, indent=2), encoding="utf-8")


def log(kind, text):
    print(f"  [{kind}] {text}")


def sql(statement):
    """Ejecuta SQL SOLO en DIGIPAC_PRUEBA (USE explícito) dentro de digipac-sqlserver, sin imprimir la contraseña."""
    if "LOGAPI_CON" in statement.upper() or "DIGIPAC_E2E" in statement.upper():
        raise SystemExit("Bloqueado: el seed de demo solo toca DIGIPAC_PRUEBA.")
    password = env()["MSSQL_SA_PASSWORD"]
    result = subprocess.run(
        ["docker", "exec", "-e", f"SQLCMDPASSWORD={password}", "digipac-sqlserver", "/opt/mssql-tools18/bin/sqlcmd",
         "-S", "localhost", "-U", "sa", "-C", "-b", "-h", "-1", "-W", "-Q", f"SET NOCOUNT ON; USE {DATABASE}; {statement}"],
        capture_output=True, text=True, encoding="utf-8")
    if result.returncode != 0:
        raise SystemExit(f"sqlcmd falló: {result.stdout} {result.stderr}")
    return [line for line in result.stdout.splitlines() if line.strip() and not line.startswith("Changed database")]


def today():
    return dt.datetime.now(dt.timezone(dt.timedelta(hours=-6))).date()


class Seeder:
    def __init__(self):
        self.api = Api()
        self.state = load_state()
        warehouses = self.api.get("/api/warehouses")
        self.wh = {item["code"]: item["id"] for item in warehouses}
        self.mat = self._material_ids()

    @staticmethod
    def _material_ids():
        # Materiales muestra de SalesSampleDataSeed, por su clave de origen.
        rows = sql("SELECT SourceKey + '|' + CAST(Id AS varchar(10)) FROM MATERIALS WHERE SourceKey LIKE 'SEED-%'")
        by_key = dict(row.split("|") for row in rows)
        return {short: int(by_key[key]) for short, (key, _, _) in MATERIALS.items()}

    def bucket(self, name):
        return self.state.setdefault(name, {})

    # ------------------------------------------------------------------ usuarios
    def users(self):
        print("Usuarios por rol")
        existing = {user["username"] for user in self.api.get("/api/users")}
        for username, role, warehouse in USERS:
            if username in existing:
                log("=", f"{username} ({role})")
                continue
            self.api.post("/api/users", {"username": username, "password": DEMO_PASSWORD, "role": role, "email": username,
                                         "warehouseId": self.wh[warehouse] if warehouse else None})
            log("+", f"{username} ({role})")

    # ------------------------------------------------------------------ sucursales
    def branches(self):
        print("Sucursales con dirección completa y coordenadas")
        current = {branch["code"]: branch for branch in self.api.get("/api/branches")}
        for code, name, address, city, state, postal, lat, lng, serie in BRANCHES:
            body = {"code": code, "name": name, "address": address, "city": city, "state": state, "postalCode": postal,
                    "latitude": lat, "longitude": lng, "invoiceSerie": serie, "isActive": True}
            if code in current:
                branch = current[code]
                body["mainWarehouseId"] = branch["mainWarehouseId"]
                body["createMainWarehouse"] = False
                if branch["address"] == address and branch["postalCode"] == postal:
                    log("=", f"{code} {name}")
                    continue
                self.api.put(f"/api/branches/{branch['id']}", body)
                log("~", f"{code}: dirección, CP {postal} y coordenadas completadas")
            else:
                body["mainWarehouseId"] = None
                body["createMainWarehouse"] = True
                created = self.api.post("/api/branches", body)
                log("+", f"{code} {name} (almacén principal #{created.get('mainWarehouseId')})")
        self.wh = {item["code"]: item["id"] for item in self.api.get("/api/warehouses")}

    # ------------------------------------------------------------------ unidad
    def vehicle(self):
        print("Unidad para el Poniente")
        plate = "YUC-DEMO-03"
        body = {"name": "Torton Demo Poniente", "brand": "International", "model": "MV 2026", "licensePlate": plate,
                "capacity": 10000, "isAvailable": True, "warehouseId": self.wh["MTZ"]}
        existing = next((item for item in self.api.get("/api/vehicles") if item.get("licensePlate") == plate), None)
        if existing is None:
            self.api.post("/api/vehicles", body)
            log("+", f"{plate} (10,000 kg, disponible)")
        elif float(existing.get("capacity") or 0) < 10000:
            self.api.put(f"/api/vehicles/{existing['id']}", {**body, "reason": "Demo: unidad Torton para las dos obras del Poniente"})
            log("~", f"{plate}: capacidad 10,000 kg")
        else:
            log("=", plate)

    # ------------------------------------------------------------------ clientes
    def customer_id(self, code):
        rows = sql(f"SELECT Id FROM CUSTOMERS WHERE CustomerCode = '{code}'")
        return int(rows[0]) if rows else None

    def customers(self):
        print("Clientes")
        for code, data in CUSTOMERS.items():
            customer_id = self.customer_id(code)
            if customer_id is None:
                created = self.api.post("/api/accounting/customers", {"customerCode": code, **{k[0].lower() + k[1:]: v for k, v in data.items()}})
                customer_id = created["id"]
                log("+", f"{code} {data['LegalName']} (#{customer_id})")
            else:
                log("=", f"{code} (#{customer_id})")
            self.bucket("customers")[code] = customer_id
            lat_lng = {"DEMO-LIM": (21.022800, -89.583900), "DEMO-CFDI": (20.969900, -89.623900), "DEMO-PTE": (20.996100, -89.708300)}[code]
            sector = {"DEMO-LIM": "Noreste", "DEMO-CFDI": "Centro", "DEMO-PTE": "Poniente"}[code]
            sql(f"UPDATE CUSTOMERS SET DefaultLatitude = {lat_lng[0]}, DefaultLongitude = {lat_lng[1]}, DefaultSector = N'{sector}' "
                f"WHERE Id = {customer_id} AND DefaultLatitude IS NULL")
        save_state(self.state)

    # ------------------------------------------------------------------ historial crediticio entregado
    def credit_histories(self):
        """Ya no se consulta el buró: cada cliente entrega su historial y Contabilidad lo registra (score y PDF opcionales)."""
        print("Historial crediticio entregado por el cliente")
        accounting = Api("contabilidad.demo@digipac.local", DEMO_PASSWORD)
        report_date = (today() - dt.timedelta(days=3)).isoformat()
        for code, (doc_type, reference, score, debt, verdict, notes, with_pdf) in CREDIT_HISTORIES.items():
            customer_id = self.customer_id(code)
            if customer_id is None:
                log("!", f"{code}: no existe (corre antes el paso de clientes o POST /api/dev/demo-data)")
                continue
            current = [item for item in accounting.get(f"/api/customer-directory/{customer_id}/credit-history") if item["isCurrent"]]
            if current and with_pdf and current[0]["hasAttachment"]:
                try:  # Si el PDF ya no está en App_Data (contenedor recreado sin volumen), se registra uno nuevo que lo sustituye.
                    accounting.call("GET", f"/api/customer-directory/{customer_id}/credit-history/{current[0]['id']}/attachment")
                except ApiError as error:
                    if error.status != 404:
                        raise
                    log("~", f"{code}: el PDF del historial #{current[0]['id']} ya no existe; se registra de nuevo")
                    current = []
            if current:
                log("=", f"{code}: historial vigente #{current[0]['id']} ({current[0]['verdictLabel']}, score {current[0]['score'] or 'sin score'})")
                continue
            fields = {"documentType": doc_type, "documentReference": reference, "reportDate": report_date, "score": score,
                      "externalMonthlyDebt": debt, "verdict": verdict, "notes": notes}
            files = {"attachment": (f"{reference}.pdf", demo_pdf(f"Historial crediticio de {code} - {reference} (datos de demostracion)"),
                                    "application/pdf")} if with_pdf else None
            created = accounting.post_form(f"/api/customer-directory/{customer_id}/credit-history", fields, files)
            log("+", f"{code}: historial #{created['id']} {created['documentTypeLabel']} · {created['verdictLabel']} · "
                     f"score {created['score'] or 'sin score'}{' · PDF' if created['hasAttachment'] else ''}")

    # ------------------------------------------------------------------ ventas
    def lines(self, items):
        return [{"materialId": self.mat[short], "quantity": qty, "fulfillmentAction": "Reserve"} for short, qty in items]

    def weight(self, items):
        return round(max(1, sum(MATERIALS[short][2] * qty for short, qty in items)), 2)

    def sale(self, key, customer_code, name, phone, items, payment, address, lat, lng, sector, warehouse="MTZ"):
        orders = self.bucket("orders")
        if key in orders:
            log("=", f"venta {key} (pedido #{orders[key]})")
            return orders[key]
        customer_id = self.bucket("customers").get(customer_code) if customer_code else None
        body = {"customer": name, "customerId": customer_id, "customerPhone": phone, "weight": self.weight(items),
                "deliveryAddress": address, "sector": sector, "deliveryLatitude": lat, "deliveryLongitude": lng,
                "warehouseId": self.wh[warehouse], "lines": self.lines(items), "payment": payment}
        created = self.api.post("/api/sales/orders", body)
        orders[key] = created["id"]
        save_state(self.state)
        log("+", f"venta {key}: {created.get('folio')} total {created.get('total'):,.2f} ({payment['method']})")
        return created["id"]

    def credit_near_limit(self):
        print("Crédito cerca del límite (DEMO-LIM)")
        customer_id = self.bucket("customers")["DEMO-LIM"]
        items = [("CEM", 150), ("VAR12", 90)]
        if "lim-credito" not in self.bucket("orders"):
            # El alta con crédito quedó «Pendiente» (cuatro ojos): la autoriza Dirección, no quien la pidió.
            pending = [item for item in self.api.get(f"/api/credit-lines?customerId={customer_id}") if item["status"] == "Pending"]
            if pending:
                direction = Api("direccion.demo@digipac.local", DEMO_PASSWORD)
                for request in pending:
                    direction.post(f"/api/credit-lines/{request['id']}/approve",
                                   {"notes": "Demo: obra en Altabrisa con historial de pago puntual; se autoriza $80,000 a 30 días."})
                    log("~", f"línea #{request['id']} autorizada por Dirección: {request['requestedLimit']:,.0f} a {request['requestedDays']} días")
            evaluation = self.api.post("/api/accounting/credit/evaluations", {"customerId": customer_id, "requestedAmount": 72801.60})
            log("i", f"evaluación #{evaluation['id']}: {evaluation.get('decision')} (máx {evaluation.get('maxApprovedAmount')})")
            payment = {"method": "Credit", "creditEvaluationId": evaluation["id"]}
        else:
            payment = {"method": "Credit"}
        self.sale("lim-credito", "DEMO-LIM", CUSTOMERS["DEMO-LIM"]["LegalName"], "9994405060", items, payment,
                  "Calle 31 #210, Fracc. Altabrisa, 97130 Mérida, Yuc.", 21.022800, -89.583900, "Noreste")

    def invoices_of(self, order_id):
        page = self.api.get("/api/accounting/invoices?page=1&pageSize=200")
        return [item for item in page["items"] if item["deliveryOrderId"] == order_id]

    def cfdi_cancel(self):
        print("CFDI cancelado (motivo 02)")
        # Venta facturada con un error de captura: Contabilidad cancela el CFDI ante el SAT (motivo 02, sin relación).
        order_id = self.sale("cfdi-cancelada", "DEMO-PTE", CUSTOMERS["DEMO-PTE"]["LegalName"], "9996607080", [("PVC", 12), ("ALAM", 25)],
                             {"method": "Cash", "instrument": "Cash", "amountTendered": 6000},
                             "Mostrador Matriz, Periférico Norte km 10, Mérida", None, None, "Norte")
        income = [item for item in self.invoices_of(order_id) if item["type"] == "Income"]
        if income and income[0]["status"] == "Stamped":
            self.api.post(f"/api/accounting/invoices/{income[0]['id']}/cancel", {"reason": "02"})
            log("~", f"CFDI {income[0]['serie']}-{income[0]['folio']} cancelado (motivo 02)")
        elif income:
            log("=", f"CFDI {income[0]['serie']}-{income[0]['folio']} {income[0]['status']}")

    def cfdi_outage(self):
        """Corre con la API en modo PAC caído (prueba_stack.ps1 up -PacOutage): las ventas se cobran y el CFDI queda en Error."""
        print("CFDI con error de timbrado (PAC caído)")
        self.sale("cfdi-error", "DEMO-CFDI", CUSTOMERS["DEMO-CFDI"]["LegalName"], "9995506070", [("CAL", 40), ("MORT", 30)],
                  {"method": "Cash", "instrument": "BankTransfer", "reference": "SPEI-CARIBE-3310"},
                  "Calle 62 #455, Centro, 97000 Mérida, Yuc.", 20.969900, -89.623900, "Centro")
        self.sale("cfdi-error-mostrador", None, "Público en general", "9990000000", [("BLOCK", 80), ("CEM", 6)],
                  {"method": "Cash", "instrument": "Cash", "amountTendered": 5000},
                  "Mostrador Matriz, Periférico Norte km 10, Mérida", None, None, "Norte")
        for key in ("cfdi-error", "cfdi-error-mostrador"):
            for invoice in self.invoices_of(self.bucket("orders")[key]):
                log("i", f"{key}: CFDI {invoice['serie']}-{invoice['folio']} {invoice['status']} · {(invoice.get('lastError') or '')[:90]}")

    # ------------------------------------------------------------------ cotizaciones
    def quotes(self):
        print("Cotizaciones")
        quotes = self.bucket("quotes")
        plan = [
            ("vigente", "DEMO-PTE", [("BLOCK", 1200), ("CEM", 80), ("ARENA", 6), ("GRAVA", 4)], 15,
             "[demo:cot-vigente] Losa y muros planta baja · Obra Caucel. Vigencia 15 días."),
            ("convertir", "DEMO-FREC", [("VAR38", 60), ("ALAM", 40), ("CEM", 30)], 10,
             "[demo:cot-convertida] Cimentación Torre Montebello, etapa 2."),
            ("cancelar", "DEMO-RED", [("PVC", 30), ("CAL", 20)], 7,
             "[demo:cot-cancelada] Cliente decidió comprar en otra ferretería."),
        ]
        for key, code, items, days, notes in plan:
            if key in quotes:
                log("=", f"cotización {key} #{quotes[key]}")
                continue
            customer_id = self.bucket("customers").get(code) or self.customer_id(code)
            created = self.api.post("/api/sales/quotes", {"customerId": customer_id, "warehouseId": self.wh["MTZ"], "validDays": days,
                                                          "notes": notes, "lines": [{"materialId": self.mat[s], "quantity": q} for s, q in items]})
            quotes[key] = created["id"]
            save_state(self.state)
            log("+", f"cotización {created['folio']} ({key}) {created['total']:,.2f}")
            if key == "convertir":
                sale = self.api.post(f"/api/sales/quotes/{created['id']}/convert", {
                    "customer": "GRUPO CONSTRUCTOR MONTEBELLO", "customerPhone": "9991102030", "weight": self.weight(items),
                    "deliveryAddress": "Calle 37 #301, Montebello, 97113 Mérida, Yuc.", "sector": "Norte",
                    "deliveryLatitude": 21.025400, "deliveryLongitude": -89.607300,
                    "payment": {"method": "Cash", "instrument": "BankTransfer", "reference": "SPEI-MONTEBELLO-5521"}})
                self.bucket("orders")["cot-convertida"] = sale["id"]
                save_state(self.state)
                log("~", f"convertida en venta {sale.get('folio')} con CFDI")
            if key == "cancelar":
                self.api.post(f"/api/sales/quotes/{created['id']}/cancel")
                log("~", "cancelada")

    # ------------------------------------------------------------------ rutas
    def west_routes(self):
        print("Pedidos del Poniente y carga asignada")
        ids = []
        for key, code, name, address, lat, lng in WEST_STOPS:
            customer_name = CUSTOMERS[code]["LegalName"] + " · " + name if code else name
            ids.append(self.sale(key, code, customer_name, "9996607080" if code else "9997708090", [("BLOCK", 250), ("CEM", 20)],
                                 {"method": "Cash", "instrument": "BankTransfer", "reference": f"SPEI-{key.upper()}"},
                                 address, lat, lng, "Poniente"))
        statuses = dict(row.split("|") for row in sql(
            f"SELECT CAST(Id AS varchar(10)) + '|' + CAST(Status AS varchar(40)) FROM DELIVERYORDER WHERE Id IN ({','.join(map(str, ids))})"))
        to_route = [order for order in ids if statuses[str(order)] not in ("PendingRouting", "Routed", "Assigned", "InTransit", "Delivered")]
        # Mismo recorrido del flujo: Validado → inventario → logística → pendiente de ruteo (OrderStatus 14..19).
        for target in (14, 15, 16, 17, 18, 19) if to_route else ():
            options = {item["status"] for item in self.api.post("/api/workflow/orders/bulk/options", {"orderIds": to_route})["options"]}
            if target not in options:
                continue
            self.api.post("/api/workflow/orders/bulk/transition",
                          {"orderIds": to_route, "targetStatus": target, "reason": "Demo: pedido validado por ventas, inventario y logística"})
        if to_route:
            log("~", f"{len(to_route)} pedidos → Pendiente de ruteo")
        if "load-poniente" in self.state:
            log("=", f"carga #{self.state['load-poniente']}")
            return
        vehicle = next(item for item in self.api.get("/api/vehicles") if item.get("licensePlate") == "YUC-DEMO-03")
        driver = next((item for item in self.api.get("/api/loads/drivers") if "chofer.demo" in json.dumps(item)), None)
        driver_id = driver.get("id") or driver.get("userId") if driver else None
        tomorrow = (today() + dt.timedelta(days=1)).isoformat()
        load = self.api.post("/api/loads/assign", {
            "routeDate": tomorrow, "vehicleId": vehicle["id"], "returnWarehouseId": self.wh["MTZ"], "originWarehouseId": self.wh["MTZ"],
            "driverUserId": driver_id, "orders": [{"orderId": ids[0], "sequence": 1}, {"orderId": ids[1], "sequence": 2}]})
        self.state["load-poniente"] = load["id"]
        save_state(self.state)
        log("+", f"carga #{load['id']} para {tomorrow}: YUC-DEMO-03, chofer {'chofer.demo' if driver_id else '(sin chofer)'}, 2 paradas")

    def run(self, steps):
        for step in steps:
            getattr(self, step)()
        save_state(self.state)


if __name__ == "__main__":
    steps = sys.argv[1:] or ["users", "branches", "vehicle", "customers", "credit_histories", "credit_near_limit", "cfdi_cancel", "quotes", "west_routes"]
    Seeder().run(steps)
    print("Listo. Estado en", STATE_FILE)
