const formArea = document.getElementById("form-area");
const errorArea = document.getElementById("error-area");

function limpiarArea() {
    formArea.reset();
    formArea.elements.id.value = "0";
    document.getElementById("titulo-area").textContent = "Registrar área";
    errorArea.textContent = "";
}
document.getElementById("limpiar-area").addEventListener("click", limpiarArea);

formArea.addEventListener("submit", async (evento) => {
    evento.preventDefault();
    const id = Number(formArea.elements.id.value);
    const boton = formArea.querySelector('[type="submit"]');
    boton.disabled = true;
    errorArea.textContent = "";
    try {
        await Cesap.api("/api/administracion/areas" + (id ? "/" + id : ""),
            id ? "PUT" : "POST", { nombre: formArea.elements.nombre.value.trim() });
        Cesap.recargarConMensaje(id ? "Área actualizada." : "Área registrada.");
    } catch (error) {
        errorArea.textContent = error.message;
        boton.disabled = false;
    }
});

document.addEventListener("click", async (evento) => {
    const editar = evento.target.closest(".editar-area");
    if (editar) {
        formArea.elements.id.value = editar.dataset.id;
        formArea.elements.nombre.value = editar.dataset.nombre;
        document.getElementById("titulo-area").textContent = "Editar área";
        formArea.elements.nombre.focus();
        errorArea.textContent = "";
        return;
    }

    const desactivar = evento.target.closest(".desactivar-area");
    if (!desactivar || !window.confirm("¿Desactivar el área seleccionada?")) return;
    desactivar.disabled = true;
    try {
        await Cesap.api("/api/administracion/areas/" + desactivar.dataset.id, "DELETE");
        Cesap.recargarConMensaje("Área desactivada.");
    } catch (error) {
        Cesap.mensaje(error.message, false);
        desactivar.disabled = false;
    }
});
