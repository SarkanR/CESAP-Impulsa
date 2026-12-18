const filtros = document.getElementById("filtros-catalogo");
const listado = document.getElementById("catalogo-lista");
const plantilla = document.getElementById("plantilla-taller");
let solicitud = 0;

async function actualizarCatalogo() {
    const version = ++solicitud;
    const consulta = new URLSearchParams(new FormData(filtros));
    const talleres = await Cesap.api("/api/talleres?" + consulta.toString());

    if (version !== solicitud) return;

    const fragmento = document.createDocumentFragment();
    for (const taller of talleres) {
        const tarjeta = plantilla.content.firstElementChild.cloneNode(true);
        tarjeta.dataset.tallerId = taller.id;
        tarjeta.querySelector(".area-etiqueta").textContent = taller.area;
        const cupo = tarjeta.querySelector(".cupo-etiqueta");
        cupo.textContent = taller.cupoDisponible === 0 ? "Agotado" : taller.cupoDisponible + " cupos";
        cupo.classList.toggle("cupo-bajo", taller.cupoDisponible <= 2);
        tarjeta.querySelector(".taller-titulo").textContent = taller.titulo;
        tarjeta.querySelector(".taller-descripcion").textContent = taller.descripcion;
        tarjeta.querySelector(".taller-especialista").textContent = taller.especialista;
        tarjeta.querySelector(".taller-fecha").textContent = Cesap.fecha(taller.inicioUtc);
        tarjeta.querySelector(".taller-duracion").textContent = taller.duracionMin + " min";
        tarjeta.querySelector(".taller-precio").textContent = Cesap.moneda(taller.precio);
        const boton = tarjeta.querySelector(".agregar-taller");
        boton.dataset.id = taller.id;
        boton.disabled = !taller.puedeReservar;
        fragmento.appendChild(tarjeta);
    }

    listado.replaceChildren(fragmento);
    document.getElementById("total-talleres").textContent = talleres.length;
    document.getElementById("catalogo-vacio").classList.toggle("d-none", talleres.length > 0);
}

filtros.addEventListener("submit", async (evento) => {
    evento.preventDefault();
    try {
        await actualizarCatalogo();
    } catch (error) {
        Cesap.mensaje(error.message, false);
    }
});

listado.addEventListener("click", async (evento) => {
    const boton = evento.target.closest(".agregar-taller");
    if (!boton) return;
    boton.disabled = true;
    try {
        const carrito = await Cesap.api("/api/carrito/" + boton.dataset.id, "POST");
        Cesap.contador(carrito.cantidad);
        Cesap.mensaje("Taller agregado al carrito.");
    } catch (error) {
        Cesap.mensaje(error.message, false);
    } finally {
        if (boton.isConnected) boton.disabled = false;
    }
});

Cesap.conectarCupos(actualizarCatalogo, document.getElementById("estado-cupos"));
