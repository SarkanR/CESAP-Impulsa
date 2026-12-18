document.addEventListener("click", async (evento) => {
    const boton = evento.target.closest(".marcar-asistencia");
    if (!boton) return;
    boton.disabled = true;
    try {
        await Cesap.api("/api/administracion/asistencia/" + boton.dataset.id, "POST");
        Cesap.recargarConMensaje("Asistencia registrada.");
    } catch (error) {
        Cesap.mensaje(error.message, false);
        boton.disabled = false;
    }
});
