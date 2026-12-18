const listaCarrito = document.getElementById("carrito-lista");
const plantillaCarrito = document.getElementById("plantilla-carrito");
const confirmarBoton = document.getElementById("confirmar-carrito");
let confirmando = false;

function mostrarCarrito(carrito) {
    const fragmento = document.createDocumentFragment();
    for (const taller of carrito.talleres) {
        const fila = plantillaCarrito.content.firstElementChild.cloneNode(true);
        fila.dataset.itemId = taller.id;
        fila.querySelector(".area-etiqueta").textContent = taller.area;
        fila.querySelector(".titulo-carrito").textContent = taller.titulo;
        fila.querySelector(".fecha-carrito").textContent =
            Cesap.fecha(taller.inicioUtc, true) + " · " + taller.duracionMin + " min";
        fila.querySelector(".disponibilidad-carrito").classList.toggle("d-none", taller.puedeReservar);
        fila.querySelector(".precio-carrito").textContent = Cesap.moneda(taller.precio);
        fila.querySelector(".quitar-taller").dataset.id = taller.id;
        fragmento.appendChild(fila);
    }
    listaCarrito.replaceChildren(fragmento);
    document.getElementById("carrito-vacio").classList.toggle("d-none", carrito.cantidad > 0);
    document.getElementById("resumen-cantidad").textContent = carrito.cantidad;
    document.getElementById("resumen-total").textContent = Cesap.moneda(carrito.total);
    confirmarBoton.disabled = confirmando || !carrito.puedeConfirmar;
    Cesap.contador(carrito.cantidad);
}
async function actualizarCarrito() {
    mostrarCarrito(await Cesap.api("/api/carrito"));
}
listaCarrito.addEventListener("click", async (evento) => {
    const boton = evento.target.closest(".quitar-taller");
    if (!boton || confirmando) return;
    boton.disabled = true;
    try {
        mostrarCarrito(await Cesap.api("/api/carrito/" + boton.dataset.id, "DELETE"));
    } catch (error) {
        boton.disabled = false;
        Cesap.mensaje(error.message, false);
    }
});
confirmarBoton.addEventListener("click", async () => {
    if (confirmando) return;
    confirmando = true;
    confirmarBoton.disabled = true;
    confirmarBoton.textContent = "Confirmando...";
    try {
        const orden = await Cesap.api("/api/carrito/confirmar", "POST");
        location.href = "/MisReservas?orden=" + orden.ordenId;
    } catch (error) {
        confirmando = false;
        confirmarBoton.textContent = "Confirmar reserva";
        Cesap.mensaje(error.message, false);
        try { await actualizarCarrito(); } catch { confirmarBoton.disabled = false; }
    }
});
Cesap.conectarCupos(actualizarCarrito);
