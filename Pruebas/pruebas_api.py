import argparse
import concurrent.futures
import datetime as dt
import http.cookiejar
import json
import re
import time
import urllib.error
import urllib.parse
import urllib.request
from pathlib import Path
from html import unescape

parser = argparse.ArgumentParser(description="Pruebas de integración de CESAP Impulsa sobre la base de demostración.")
parser.add_argument("--url", default="http://localhost:5090")
parser.add_argument("--salida", default="resultados_api.json")
args = parser.parse_args()
BASE = args.url.rstrip("/")
resultados = []


class SinRedireccion(urllib.request.HTTPRedirectHandler):
    def redirect_request(self, req, fp, code, msg, headers, newurl):
        return None


class Cliente:
    def __init__(self):
        self.opener = urllib.request.build_opener(
            urllib.request.HTTPCookieProcessor(http.cookiejar.CookieJar()),
            SinRedireccion()
        )
        self.token = None

    def solicitud(self, ruta, metodo="GET", datos=None, formulario=False, csrf=True):
        headers = {"Accept": "application/json"}
        if metodo != "GET" and csrf and self.token:
            headers["RequestVerificationToken"] = self.token
        cuerpo = None
        if datos is not None:
            if formulario:
                cuerpo = urllib.parse.urlencode(datos).encode()
                headers["Content-Type"] = "application/x-www-form-urlencoded"
            else:
                cuerpo = json.dumps(datos).encode()
                headers["Content-Type"] = "application/json"
        peticion = urllib.request.Request(BASE + ruta, data=cuerpo, headers=headers, method=metodo)
        try:
            respuesta = self.opener.open(peticion, timeout=35)
        except urllib.error.HTTPError as error:
            respuesta = error
        with respuesta:
            estado = respuesta.code
            texto = respuesta.read().decode("utf-8", errors="replace")
            if "json" in respuesta.headers.get("Content-Type", ""):
                return estado, json.loads(texto)
            return estado, texto

    def obtener_token(self, ruta):
        estado, texto = self.solicitud(ruta)
        assert estado == 200, (ruta, estado)
        coincidencia = re.search(r'name="csrf-token"\s+content="([^"]+)"', texto)
        assert coincidencia, "No se encontró token antifalsificación"
        self.token = unescape(coincidencia.group(1))

    def login(self, correo, clave, admin=False):
        self.obtener_token("/Cuenta/Login")
        estado, _ = self.solicitud("/Cuenta/Login", "POST", {
            "Correo": correo, "Clave": clave, "__RequestVerificationToken": self.token
        }, formulario=True)
        assert estado == 302, f"Inicio de sesión: HTTP {estado}"
        self.obtener_token("/Administracion/Talleres" if admin else "/Catalogo")

    def ok(self, ruta, metodo="GET", datos=None, esperado=200, csrf=True):
        estado, respuesta = self.solicitud(ruta, metodo, datos, csrf=csrf)
        assert estado == esperado, (ruta, metodo, esperado, estado, str(respuesta)[:240])
        return respuesta


def prueba(codigo, descripcion, ejecutar):
    inicio = time.perf_counter()
    try:
        detalle = ejecutar()
        fila = {"codigo": codigo, "prueba": descripcion, "resultado": "Aprobada",
                "detalle": detalle or "", "ms": round((time.perf_counter() - inicio) * 1000)}
    except Exception as error:
        fila = {"codigo": codigo, "prueba": descripcion, "resultado": "Fallida",
                "detalle": str(error), "ms": round((time.perf_counter() - inicio) * 1000)}
        resultados.append(fila)
        print(codigo, fila["resultado"], fila["detalle"], flush=True)
        raise
    resultados.append(fila)
    print(codigo, fila["resultado"], fila["detalle"], flush=True)


def vaciar(cliente):
    for taller in cliente.ok("/api/carrito")["talleres"]:
        cliente.ok("/api/carrito/" + str(taller["id"]), "DELETE")


def taller(cliente, id_taller):
    return cliente.ok("/api/talleres/" + str(id_taller))


def crear_taller(admin, area_id, titulo, dia, hora=18, cupos=3, precio=37):
    fecha = dt.date.today() + dt.timedelta(days=dia)
    modelo = {
        "areaId": area_id, "titulo": titulo, "descripcion": "Actividad de validación con datos de demostración.",
        "especialista": "Equipo de pruebas", "inicioLima": f"{fecha.isoformat()}T{hora:02d}:00",
        "duracionMin": 90, "precio": precio, "cupoTotal": cupos
    }
    nuevo = admin.ok("/api/administracion/talleres", "POST", modelo, esperado=201)
    return nuevo["id"], modelo


def ejecutar():
    anonimo = Cliente()
    a = Cliente()
    b = Cliente()
    c = Cliente()
    admin = Cliente()
    marca = dt.datetime.now().strftime("%H%M%S%f")[-10:]

    def acceso():
        anonimo.ok("/api/talleres", esperado=401)
        estado, _ = anonimo.solicitud("/Catalogo")
        assert estado == 302
        anonimo.obtener_token("/Cuenta/Login")
        status, html = anonimo.solicitud("/Cuenta/Login", "POST", {
            "Correo": "alumno@demo.cesap.local", "Clave": "incorrecta",
            "__RequestVerificationToken": anonimo.token
        }, formulario=True)
        assert status == 200 and "incorrectos" in html
        return "API 401, vista redirigida y contraseña inválida rechazada."
    prueba("P01", "Autenticación y acceso anónimo", acceso)

    def perfiles():
        a.login("alumno@demo.cesap.local", "CesapDemo2026!")
        b.login("alumno2@demo.cesap.local", "CesapDemo2026!")
        c.login("alumno3@demo.cesap.local", "CesapDemo2026!")
        admin.login("admin@demo.cesap.local", "ImpulsaAdmin2026!", admin=True)
        a.ok("/api/administracion/talleres", esperado=403)
        admin.ok("/api/carrito", esperado=403)
        estado, _ = a.solicitud("/Administracion/Talleres")
        assert estado == 302
        a.ok("/api/carrito/1", "POST", esperado=400, csrf=False)
        return "Perfiles Alumno/Administrador, HTTP 403 y CSRF HTTP 400."
    prueba("P02", "Autorización de perfiles y antifalsificación", perfiles)
    for alumno in (a, b, c):
        vaciar(alumno)

    def catalogo():
        areas = a.ok("/api/areas")
        todos = a.ok("/api/talleres")
        assert len(areas) >= 5 and len(todos) >= 8
        area = next(item for item in areas if item["nombre"] == "Educación")
        lista = a.ok("/api/talleres?areaId=" + str(area["id"]))
        assert lista and all(item["areaId"] == area["id"] for item in lista)
        busqueda = a.ok("/api/talleres?buscar=" + urllib.parse.quote("Excel"))
        assert any("Excel" in item["titulo"] for item in busqueda)
        assert taller(a, todos[0]["id"])["id"] == todos[0]["id"]
        a.ok("/api/talleres/999999", esperado=404)
        return f"{len(todos)} talleres próximos, filtro de Educación, búsqueda y detalle válidos."
    prueba("P03", "Web API de catálogo y filtros", catalogo)

    area_id = admin.ok("/api/administracion/areas", "POST", {"nombre": "Prueba " + marca}, esperado=201)["id"]
    def areas_crud():
        nombre = "Prueba editada " + marca
        admin.ok("/api/administracion/areas/" + str(area_id), "PUT", {"nombre": nombre})
        assert any(x["id"] == area_id and x["nombre"] == nombre for x in admin.ok("/api/administracion/areas"))
        admin.ok("/api/administracion/areas", "POST", {"nombre": nombre}, esperado=409)
        return "Alta, modificación, consulta y nombre duplicado rechazado."
    prueba("P04", "Mantenimiento de áreas mediante procedimientos", areas_crud)

    ids = []
    def talleres_crud():
        t1, modelo = crear_taller(admin, area_id, "Prueba A " + marca, 31, cupos=3, precio=37)
        t2, _ = crear_taller(admin, area_id, "Prueba B " + marca, 32, cupos=2, precio=28)
        t3, _ = crear_taller(admin, area_id, "Prueba cruce " + marca, 31, cupos=2, precio=24)
        t4, _ = crear_taller(admin, area_id, "Prueba último cupo " + marca, 33, cupos=1, precio=20)
        ids.extend([t1, t2, t3, t4])
        modelo["precio"] = 38.50
        admin.ok("/api/administracion/talleres/" + str(t1), "PUT", modelo)
        assert taller(a, t1)["precio"] == 38.5
        invalido = dict(modelo, cupoTotal=0)
        admin.ok("/api/administracion/talleres", "POST", invalido, esperado=400)
        admin.ok("/api/administracion/areas/" + str(area_id), "DELETE", esperado=409)
        return "Cuatro talleres creados, precio editado y aforo inválido rechazado."
    prueba("P05", "Mantenimiento de talleres y validación", talleres_crud)
    t1, t2, t3, t4 = ids
    ordenes_prueba = []

    def carrito():
        a.ok("/api/carrito/" + str(t1), "POST")
        repetido = a.ok("/api/carrito/" + str(t1), "POST")
        assert repetido["cantidad"] == 1
        nuevo = a.ok("/api/carrito/" + str(t2), "POST")
        assert nuevo["cantidad"] == 2 and nuevo["total"] == 66.5
        retirado = a.ok("/api/carrito/" + str(t2), "DELETE")
        assert retirado["cantidad"] == 1 and retirado["total"] == 38.5
        a.ok("/api/carrito/" + str(t2), "POST")
        return "Selección idempotente, eliminación y suma S/ 66.50."
    prueba("P06", "Carrito AJAX/JSON y cálculo de importe", carrito)

    def confirmar():
        antes = (taller(a, t1)["cupoDisponible"], taller(a, t2)["cupoDisponible"])
        orden = a.ok("/api/carrito/confirmar", "POST", {"total": 0.01})
        ordenes_prueba.append(orden["ordenId"])
        assert orden["total"] == 66.5
        assert a.ok("/api/carrito")["cantidad"] == 0
        despues = (taller(a, t1)["cupoDisponible"], taller(a, t2)["cupoDisponible"])
        assert despues == (antes[0] - 1, antes[1] - 1)
        lista = a.ok("/api/reservas")
        creada = next(o for o in lista if o["ordenId"] == orden["ordenId"])
        assert len(creada["detalles"]) == 2 and creada["estado"] == "Confirmada"
        a.ok("/api/carrito/confirmar", "POST", esperado=409)
        a.ok("/api/carrito/" + str(t1), "POST", esperado=409)
        return f"{orden['codigo']}, dos cupos asignados, total calculado por SQL y carrito vacío."
    prueba("P07", "Transacción de registro de una orden", confirmar)

    def cancelar():
        orden_id = ordenes_prueba[-1]
        b.ok("/api/reservas/" + str(orden_id) + "/cancelar", "POST", esperado=404)
        a.ok("/api/reservas/" + str(orden_id) + "/cancelar", "POST")
        assert taller(a, t1)["cupoDisponible"] == 3
        assert taller(a, t2)["cupoDisponible"] == 2
        a.ok("/api/reservas/" + str(orden_id) + "/cancelar", "POST", esperado=409)
        return "Orden ajena rechazada, cancelación única y cupos restaurados."
    prueba("P08", "Propiedad de una orden y cancelación", cancelar)

    def cruce():
        a.ok("/api/carrito/" + str(t1), "POST")
        a.ok("/api/carrito/" + str(t3), "POST")
        a.ok("/api/carrito/confirmar", "POST", esperado=409)
        assert taller(a, t1)["cupoDisponible"] == 3 and taller(a, t3)["cupoDisponible"] == 2
        assert a.ok("/api/carrito")["cantidad"] == 2
        vaciar(a)
        return "HTTP 409, carrito conservado y aforo intacto."
    prueba("P09", "Prevención de horarios cruzados y reversión", cruce)

    def ultimo_cupo():
        b.ok("/api/carrito/" + str(t4), "POST")
        c.ok("/api/carrito/" + str(t4), "POST")
        with concurrent.futures.ThreadPoolExecutor(max_workers=2) as pool:
            respuesta = list(pool.map(lambda cl: cl.solicitud("/api/carrito/confirmar", "POST"), (b, c)))
        assert sorted(x[0] for x in respuesta) == [200, 409], respuesta
        assert taller(a, t4)["cupoDisponible"] == 0
        ganador, perdedor = (b, c) if respuesta[0][0] == 200 else (c, b)
        orden_ganadora = next(x[1]["ordenId"] for x in respuesta if x[0] == 200)
        anterior = len(perdedor.ok("/api/reservas"))
        perdedor.ok("/api/carrito/" + str(t2), "POST")
        perdedor.ok("/api/carrito/confirmar", "POST", esperado=409)
        assert taller(a, t2)["cupoDisponible"] == 2
        assert len(perdedor.ok("/api/reservas")) == anterior
        assert perdedor.ok("/api/carrito")["cantidad"] == 2
        admin.ok("/api/administracion/talleres/" + str(t4), "DELETE", esperado=409)
        ganador.ok("/api/reservas/" + str(orden_ganadora) + "/cancelar", "POST")
        assert taller(a, t4)["cupoDisponible"] == 1
        vaciar(perdedor)
        return "Solicitudes simultáneas: 200 y 409; compra mixta revertida sin consumir el otro cupo."
    prueba("P10", "Último cupo concurrente y compra atómica", ultimo_cupo)

    def reporte():
        pag1 = admin.ok("/api/reportes?pagina=1")
        pag2 = admin.ok("/api/reportes?pagina=2")
        assert pag1["totalRegistros"] >= 9 and pag1["totalPaginas"] >= 2
        assert len(pag1["filas"]) == 6 and pag2["pagina"] == 2
        assert {x["detalleId"] for x in pag1["filas"]}.isdisjoint({x["detalleId"] for x in pag2["filas"]})
        filtro = admin.ok("/api/reportes?estado=Cancelada&areaId=" + str(area_id))
        assert filtro["totalRegistros"] == 3 and all(x["estado"] == "Cancelada" for x in filtro["filas"])
        admin.ok("/api/reportes?desde=2026-12-31&hasta=2026-12-01", esperado=400)
        return f"{pag1['totalRegistros']} registros, 6 por página; filtro por estado y área, fechas inválidas rechazadas."
    prueba("P11", "Reporte filtrado y paginado", reporte)

    def asistencia():
        ordenes = a.ok("/api/reservas")
        antigua = next(d for o in ordenes for d in o["detalles"] if d["asistencia"])
        admin.ok("/api/administracion/asistencia/" + str(antigua["id"]), "POST")
        nueva_id = a.ok("/api/reservas")[0]["detalles"][0]["id"]
        admin.ok("/api/administracion/asistencia/" + str(nueva_id), "POST", esperado=409)
        return "Asistencia histórica válida; asistencia sobre detalle cancelado rechazada."
    prueba("P12", "Registro de asistencia y trazabilidad", asistencia)

    def desactivar():
        for identificador in ids:
            admin.ok("/api/administracion/talleres/" + str(identificador), "DELETE")
            a.ok("/api/talleres/" + str(identificador), esperado=404)
        admin.ok("/api/administracion/areas/" + str(area_id), "DELETE")
        assert any(x["id"] == area_id and not x["activo"] for x in admin.ok("/api/administracion/areas"))
        return "Talleres de prueba y área desactivados conservando el historial."
    prueba("P13", "Baja lógica y consistencia del catálogo", desactivar)


try:
    ejecutar()
finally:
    ruta = Path(args.salida)
    ruta.parent.mkdir(parents=True, exist_ok=True)
    ruta.write_text(json.dumps(resultados, ensure_ascii=False, indent=2), encoding="utf-8")
    print(f"Total: {sum(x['resultado'] == 'Aprobada' for x in resultados)}/{len(resultados)} aprobadas.")
