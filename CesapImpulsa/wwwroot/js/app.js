window.Cesap = {
    async api(ruta, metodo = "GET", datos = undefined) {
        const headers = { "Accept": "application/json" };
        if (metodo !== "GET") {
            headers.RequestVerificationToken = document.querySelector('meta[name="csrf-token"]').content;
        }
        const opciones = { method: metodo, headers, credentials: "same-origin" };
        if (datos !== undefined) {
            headers["Content-Type"] = "application/json";
            opciones.body = JSON.stringify(datos);
        }

        const respuesta = await fetch(ruta, opciones);
        const tipo = respuesta.headers.get("content-type") || "";
        const contenido = tipo.includes("json") ? await respuesta.json() : null;
        if (!respuesta.ok) {
            const errores = contenido?.errors ? Object.values(contenido.errors).flat().join(" ") : "";
            const mensaje = contenido?.detail || contenido?.mensaje || errores || contenido?.title ||
                (respuesta.status === 401 ? "Tu sesión terminó. Vuelve a ingresar." :
                 respuesta.status === 403 ? "Tu perfil no tiene acceso a esta operación." :
                 "Ocurrió un error al procesar la solicitud.");
            throw new Error(mensaje);
        }
        return contenido;
    },

    moneda(importe) {
        return "S/ " + Number(importe).toLocaleString("es-PE", {
            minimumFractionDigits: 2, maximumFractionDigits: 2
        });
    },

    fecha(utc, mostrarAnio = false) {
        const opciones = {
            timeZone: "America/Lima", day: "2-digit", month: "short",
            hour: "2-digit", minute: "2-digit", hourCycle: "h23"
        };
        if (mostrarAnio) opciones.year = "numeric";
        return new Intl.DateTimeFormat("es-PE", opciones).format(new Date(utc)) + " h";
    },

    mensaje(texto, exito = true) {
        const aviso = document.getElementById("app-mensaje");
        aviso.textContent = texto;
        aviso.className = "alert " + (exito ? "alert-success" : "alert-danger");
        aviso.scrollIntoView({ block: "nearest" });
    },

    recargarConMensaje(texto) {
        sessionStorage.setItem("cesap-mensaje", texto);
        window.location.reload();
    },

    contador(cantidad) {
        const indicador = document.getElementById("carrito-contador");
        if (indicador) indicador.textContent = cantidad;
    },

    async conectarCupos(actualizar, indicador = null) {
        if (!window.signalR) return;
        const conexion = new signalR.HubConnectionBuilder()
            .withUrl("/cuposHub")
            .withAutomaticReconnect()
            .build();

        const cambiarEstado = (conectado) => {
            if (!indicador) return;
            indicador.classList.toggle("en-vivo", conectado);
            indicador.lastChild.textContent = conectado ? " Cupos en vivo" : " Actualización manual";
        };

        async function refrescar() {
            try {
                await actualizar();
            } catch (error) {
                Cesap.mensaje(error.message, false);
            }
        }

        conexion.on("CuposActualizados", refrescar);
        conexion.onreconnecting(() => cambiarEstado(false));
        conexion.onreconnected(async () => {
            cambiarEstado(true);
            await refrescar();
        });
        conexion.onclose(() => cambiarEstado(false));
        try {
            await conexion.start();
            cambiarEstado(true);
            await refrescar();
        } catch {
            cambiarEstado(false);
        }
    }
};

const mensajePendiente = sessionStorage.getItem("cesap-mensaje");
if (mensajePendiente) {
    sessionStorage.removeItem("cesap-mensaje");
    Cesap.mensaje(mensajePendiente);
}

if (document.body.dataset.rol === "Alumno") {
    Cesap.api("/api/carrito").then(carrito => Cesap.contador(carrito.cantidad)).catch(() => {});
}
