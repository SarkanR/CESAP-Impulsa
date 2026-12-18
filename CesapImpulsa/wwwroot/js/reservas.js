document.addEventListener("click", async (evento) => {
    const boton = evento.target.closest(".cancelar-orden");
    if (!boton || !window.confirm("¿Deseas cancelar todos los talleres de esta orden?")) return;

    boton.disabled = true;
    try {
        const resultado = await Cesap.api("/api/reservas/" + boton.dataset.id + "/cancelar", "POST");
        Cesap.recargarConMensaje(resultado.mensaje);
    } catch (error) {
        Cesap.mensaje(error.message, false);
        boton.disabled = false;
    }
});
