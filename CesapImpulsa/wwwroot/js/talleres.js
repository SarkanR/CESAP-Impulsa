const modalTaller = new bootstrap.Modal(document.getElementById("modal-taller"));
const formTaller = document.getElementById("form-taller");
const errorTaller = document.getElementById("error-taller");
const tituloModalTaller = document.getElementById("titulo-modal-taller");

document.getElementById("nuevo-taller").addEventListener("click", () => {
    formTaller.reset();
    formTaller.elements.id.value = "0";
    errorTaller.textContent = "";
    tituloModalTaller.textContent = "Nuevo taller";
    modalTaller.show();
});

document.addEventListener("click", async (evento) => {
    const editar = evento.target.closest(".editar-taller");
    if (editar) {
        editar.disabled = true;
        try {
            const taller = await Cesap.api("/api/administracion/talleres/" + editar.dataset.id);
            formTaller.reset();
            const campos = ["id", "areaId", "titulo", "descripcion", "especialista", "duracionMin", "precio", "cupoTotal"];
            for (const campo of campos) formTaller.elements[campo].value = taller[campo];
            formTaller.elements.inicioLima.value = taller.inicioLima.slice(0, 16);
            tituloModalTaller.textContent = "Editar taller";
            errorTaller.textContent = "";
            modalTaller.show();
        } catch (error) {
            Cesap.mensaje(error.message, false);
        } finally {
            editar.disabled = false;
        }
        return;
    }

    const desactivar = evento.target.closest(".desactivar-taller");
    if (!desactivar || !window.confirm("¿Desactivar el taller seleccionado?")) return;
    desactivar.disabled = true;
    try {
        await Cesap.api("/api/administracion/talleres/" + desactivar.dataset.id, "DELETE");
        Cesap.recargarConMensaje("Taller desactivado.");
    } catch (error) {
        Cesap.mensaje(error.message, false);
        desactivar.disabled = false;
    }
});

formTaller.addEventListener("submit", async (evento) => {
    evento.preventDefault();
    const campos = formTaller.elements;
    const id = Number(campos.id.value);
    const datos = {
        areaId: Number(campos.areaId.value), titulo: campos.titulo.value.trim(),
        descripcion: campos.descripcion.value.trim(), especialista: campos.especialista.value.trim(),
        inicioLima: campos.inicioLima.value, duracionMin: Number(campos.duracionMin.value),
        precio: Number(campos.precio.value), cupoTotal: Number(campos.cupoTotal.value)
    };
    const boton = formTaller.querySelector('[type="submit"]');
    boton.disabled = true;
    errorTaller.textContent = "";
    try {
        await Cesap.api("/api/administracion/talleres" + (id ? "/" + id : ""), id ? "PUT" : "POST", datos);
        Cesap.recargarConMensaje(id ? "Taller actualizado." : "Taller registrado.");
    } catch (error) {
        errorTaller.textContent = error.message;
        boton.disabled = false;
    }
});
