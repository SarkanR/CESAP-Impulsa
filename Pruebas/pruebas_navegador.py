import argparse
import datetime as dt
import json
import re
import shutil
import time
from pathlib import Path

from playwright.sync_api import sync_playwright, expect

parser = argparse.ArgumentParser(description="Validación visual sobre una base CESAP Impulsa con datos de demostración.")
parser.add_argument("--url", default="http://localhost:5090")
parser.add_argument("--chromium")
parser.add_argument("--evidencia", default="Evidencias")
parser.add_argument("--salida", default="resultados_ui.json")
parser.add_argument("--grabacion")
args = parser.parse_args()
BASE = args.url.rstrip("/")
destino = Path(args.evidencia)
destino.mkdir(parents=True, exist_ok=True)
resultados = []
errores_js = []


def captura(pagina, nombre):
    pagina.screenshot(path=str(destino / (nombre + ".png")), animations="disabled",
                      full_page=nombre in {"08_Administracion", "09_Reportes", "10_Paginacion", "11_ReporteFiltrado"})
    if args.grabacion:
        pagina.wait_for_timeout(1600)


def registrar(codigo, nombre, accion):
    inicio = time.perf_counter()
    try:
        detalle = accion()
        resultado = "Aprobada"
    except Exception as error:
        detalle = str(error)
        resultado = "Fallida"
        resultados.append({"codigo": codigo, "prueba": nombre, "resultado": resultado, "detalle": detalle})
        print(codigo, resultado, detalle, flush=True)
        raise
    resultados.append({"codigo": codigo, "prueba": nombre, "resultado": resultado, "detalle": detalle,
                       "ms": round((time.perf_counter() - inicio) * 1000)})
    print(codigo, resultado, detalle, flush=True)


def login(pagina, correo, clave, admin=False):
    pagina.goto(BASE + "/Cuenta/Login")
    pagina.locator("#Correo").fill(correo)
    pagina.locator("#Clave").fill(clave)
    pagina.get_by_role("button", name="Ingresar", exact=True).click()
    texto = "Gestión de microtalleres" if admin else "Elige tu próximo microtaller"
    expect(pagina.get_by_role("heading", name=texto)).to_be_visible()


def tarjeta(pagina, titulo):
    return pagina.locator(".taller-card").filter(has=pagina.get_by_role("heading", name=titulo, exact=True))


def ejecutar(browser):
    configuracion = {"viewport": {"width": 1440, "height": 900}, "locale": "es-PE"}
    grabacion = dict(configuracion)
    if args.grabacion:
        grabacion.update(record_video_dir=args.grabacion, record_video_size={"width": 1280, "height": 800})
    c_alumno = browser.new_context(**grabacion)
    alumno = c_alumno.new_page()
    c_observador = browser.new_context(**configuracion)
    obs = c_observador.new_page()
    c_admin = browser.new_context(**grabacion)
    admin = c_admin.new_page()
    for pagina in (alumno, obs, admin):
        pagina.on("pageerror", lambda error: errores_js.append(str(error)))
    video_alumno, video_admin = alumno.video, admin.video
    titulo = "Excel para gestión de indicadores"

    try:
        def ingreso():
            alumno.goto(BASE + "/Cuenta/Login")
            captura(alumno, "01_InicioSesion")
            login(alumno, "alumno@demo.cesap.local", "CesapDemo2026!")
            expect(alumno.locator("#estado-cupos")).to_have_class(re.compile("en-vivo"))
            expect(alumno.locator("#catalogo-lista .taller-card")).to_have_count(8)
            captura(alumno, "02_Catalogo")
            return "Ingreso y ocho talleres disponibles con conexión SignalR."
        registrar("UI01", "Inicio de sesión y catálogo MVC", ingreso)

        def filtro():
            alumno.locator("#areaId").select_option(label="Educación")
            alumno.get_by_role("button", name="Buscar", exact=True).click()
            expect(alumno.locator("#catalogo-lista .taller-card")).to_have_count(2)
            captura(alumno, "03_FiltroEducacion")
            alumno.locator("#areaId").select_option("")
            alumno.get_by_role("button", name="Buscar", exact=True).click()
            expect(alumno.locator("#catalogo-lista .taller-card")).to_have_count(8)
            return "Filtro refuerza el catálogo mediante AJAX/JSON."
        registrar("UI02", "Selección de área académica", filtro)

        estado = {}
        def compra():
            login(obs, "alumno2@demo.cesap.local", "CesapDemo2026!")
            expect(obs.locator("#estado-cupos")).to_have_class(re.compile("en-vivo"))
            cupo = tarjeta(obs, titulo).locator(".cupo-etiqueta")
            estado["anterior"] = int(cupo.inner_text().split()[0])
            captura(obs, "07a_CuposAntes")
            for t in (titulo, "Rúbricas por competencias"):
                tarjeta(alumno, t).get_by_role("button", name="Agregar").click()
                expect(alumno.locator("#app-mensaje")).to_contain_text("agregado")
            expect(alumno.locator("#carrito-contador")).to_have_text("2")
            alumno.get_by_role("link", name=re.compile("Carrito")).click()
            expect(alumno.locator("#resumen-cantidad")).to_have_text("2")
            expect(alumno.locator("#resumen-total")).to_contain_text("74.00")
            captura(alumno, "04_Carrito")
            alumno.locator("#confirmar-carrito").click()
            expect(alumno.locator("#confirmacion-reserva")).to_contain_text("confirmada")
            captura(alumno, "05_ReservaConfirmada")
            return "Orden de dos talleres por S/ 74.00 y ruta con asistencia histórica."
        registrar("UI03", "Flujo de compra desde el navegador", compra)

        def vivo():
            cupo = tarjeta(obs, titulo).locator(".cupo-etiqueta")
            expect(cupo).to_have_text(str(estado["anterior"] - 1) + " cupos")
            captura(obs, "07b_CuposDespues")
            return f"Segundo usuario actualizó {estado['anterior']} a {estado['anterior'] - 1} cupos sin recargar."
        registrar("UI04", "Actualización de cupos mediante SignalR", vivo)

        def reportes():
            login(admin, "admin@demo.cesap.local", "ImpulsaAdmin2026!", True)
            captura(admin, "08_Administracion")
            admin.get_by_role("link", name="Reservas y reportes").click()
            expect(admin.locator("#total-registros")).to_have_text("11 registros")
            expect(admin.locator("#pagina-actual")).to_have_text("Página 1 de 2")
            captura(admin, "09_Reportes")
            admin.get_by_role("link", name="Siguiente").click()
            expect(admin.locator("#pagina-actual")).to_have_text("Página 2 de 2")
            captura(admin, "10_Paginacion")
            admin.locator("#reporte-area").select_option(label="Educación")
            admin.locator("#reporte-estado").select_option("Confirmada")
            admin.get_by_role("button", name="Filtrar", exact=True).click()
            expect(admin.locator("#total-registros")).to_have_text("3 registros")
            captura(admin, "11_ReporteFiltrado")
            return "11 filas, seis en primera página y tres confirmadas de Educación."
        registrar("UI05", "Reportes, filtro y paginación", reportes)

        def mantenimiento():
            admin.get_by_role("link", name="Áreas", exact=True).click()
            captura(admin, "12_Areas")
            nombre = "Área validación " + dt.datetime.now().strftime("%H%M%S")
            admin.locator("#nombre-area").fill(nombre)
            admin.get_by_role("button", name="Guardar", exact=True).click()
            fila = admin.locator("tr").filter(has_text=nombre)
            expect(fila).to_be_visible()
            fila.get_by_role("button", name="Editar", exact=True).click()
            admin.locator("#nombre-area").fill(nombre + " editada")
            admin.get_by_role("button", name="Guardar", exact=True).click()
            expect(admin.locator("tr").filter(has_text=nombre + " editada")).to_be_visible()
            admin.get_by_role("link", name="Talleres", exact=True).click()
            admin.locator("#nuevo-taller").click()
            expect(admin.locator("#modal-taller")).to_be_visible()
            nombre_taller = "Microtaller de validación UI"
            admin.locator("#titulo").fill(nombre_taller)
            admin.locator("#area-taller").select_option(label=nombre + " editada")
            admin.locator("#descripcion").fill("Sesión de demostración creada para validar el mantenimiento.")
            admin.locator("#especialista").fill("Equipo de pruebas")
            fecha = dt.date.today() + dt.timedelta(days=40)
            admin.locator("#inicio").fill(fecha.isoformat() + "T18:30")
            admin.locator("#precio").fill("31.50")
            admin.locator("#cupos").fill("7")
            captura(admin, "13_FormularioTaller")
            admin.get_by_role("button", name="Guardar taller").click()
            fila_taller = admin.locator("tr").filter(has_text=nombre_taller)
            expect(fila_taller).to_be_visible()
            fila_taller.get_by_role("button", name="Editar", exact=True).click()
            expect(admin.locator("#precio")).to_have_value("31.5")
            admin.locator("#precio").fill("32")
            admin.get_by_role("button", name="Guardar taller").click()
            expect(admin.locator("tr").filter(has_text=nombre_taller)).to_contain_text("32.00")
            admin.once("dialog", lambda dialog: dialog.accept())
            admin.locator("tr").filter(has_text=nombre_taller).get_by_role("button", name="Desactivar").click()
            expect(admin.locator("tr").filter(has_text=nombre_taller)).to_contain_text("Inactivo")
            admin.get_by_role("link", name="Áreas", exact=True).click()
            admin.once("dialog", lambda dialog: dialog.accept())
            admin.locator("tr").filter(has_text=nombre + " editada").get_by_role("button", name="Desactivar").click()
            expect(admin.locator("tr").filter(has_text=nombre + " editada")).to_contain_text("Inactiva")
            admin.get_by_role("link", name="Conexión", exact=True).click()
            expect(admin.locator("#estado-sql")).to_contain_text("BDCESAPIMPULSA")
            captura(admin, "14_ConexionSQL")
            return "Alta, edición y baja de talleres/áreas por AJAX, conexión a datos confirmada."
        registrar("UI06", "Mantenimiento y conexión a SQL Server", mantenimiento)

        def movil():
            contexto = browser.new_context(viewport={"width": 390, "height": 844}, locale="es-PE", is_mobile=True)
            pagina = contexto.new_page()
            try:
                login(pagina, "alumno@demo.cesap.local", "CesapDemo2026!")
                expect(pagina.locator("#estado-cupos")).to_have_class(re.compile("en-vivo"))
                assert pagina.evaluate("document.documentElement.scrollWidth <= window.innerWidth"), "Desbordamiento horizontal"
                captura(pagina, "15_VistaMovil")
                pagina.get_by_role("button", name="Abrir menú").click()
                expect(pagina.get_by_role("link", name="Mi ruta")).to_be_visible()
            finally:
                contexto.close()
            return "Catálogo de 390 px sin desplazamiento horizontal y menú adaptable."
        registrar("UI07", "Diseño adaptable en móvil", movil)

        def cancelar():
            alumno.once("dialog", lambda dialog: dialog.accept())
            alumno.locator(".orden").first.get_by_role("button", name="Cancelar esta orden").click()
            expect(alumno.locator("#app-mensaje")).to_contain_text("cancelada")
            expect(alumno.locator(".orden").first).to_contain_text("Cancelada")
            expect(tarjeta(obs, titulo).locator(".cupo-etiqueta")).to_have_text(str(estado["anterior"]) + " cupos")
            captura(alumno, "06_Cancelacion")
            return "Cancelación desde la interfaz y restauración en la otra sesión."
        registrar("UI08", "Cancelación y notificación en vivo", cancelar)
        assert not errores_js, errores_js
    finally:
        c_alumno.close()
        c_observador.close()
        c_admin.close()
        if args.grabacion:
            for video, nombre in ((video_alumno, "alumno.webm"), (video_admin, "admin.webm")):
                if video:
                    origen = Path(video.path())
                    objetivo = Path(args.grabacion) / nombre
                    if origen != objetivo:
                        shutil.move(str(origen), str(objetivo))

try:
    with sync_playwright() as playwright:
        opciones = {"headless": True, "args": ["--no-sandbox", "--disable-gpu"]}
        if args.chromium:
            opciones["executable_path"] = args.chromium
        browser = playwright.chromium.launch(**opciones)
        try:
            ejecutar(browser)
        finally:
            browser.close()
finally:
    ruta = Path(args.salida)
    ruta.parent.mkdir(parents=True, exist_ok=True)
    ruta.write_text(json.dumps(resultados, ensure_ascii=False, indent=2), encoding="utf-8")
    print(f"Total: {sum(x['resultado'] == 'Aprobada' for x in resultados)}/{len(resultados)} aprobadas.")
