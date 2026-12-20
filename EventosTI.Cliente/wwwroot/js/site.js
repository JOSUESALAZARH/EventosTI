document.addEventListener("DOMContentLoaded", () => {
    const grid = document.getElementById("eventosGrid");
    const estado = document.getElementById("estadoConexion");
    const hubUrl = (grid && grid.dataset.hub) || document.body.dataset.hub;

    function formatearFecha(iso) {
        const d = new Date(iso);
        const pad = n => String(n).padStart(2, "0");
        return `${pad(d.getDate())}/${pad(d.getMonth() + 1)}/${d.getFullYear()} ${pad(d.getHours())}:${pad(d.getMinutes())}`;
    }

    async function actualizarCatalogo() {
        if (!grid) return;

        try {
            const url = `${grid.dataset.url}?busqueda=${encodeURIComponent(grid.dataset.busqueda || "")}`;
            const response = await fetch(url);
            if (!response.ok) throw new Error();

            const eventos = await response.json();

            // Si se creo o elimino un evento, recargar suavemente para mostrar/quitar la tarjeta
            const tarjetasActuales = grid.querySelectorAll("[data-evento]");
            if (eventos.length !== tarjetasActuales.length) {
                window.location.reload();
                return;
            }

            document.getElementById("totalEventos").textContent = eventos.length;
            document.getElementById("totalVacantes").textContent =
                eventos.reduce((total, e) => total + e.vacantes, 0);
            document.getElementById("totalCategorias").textContent =
                new Set(eventos.map(e => e.categoriaTI)).size;

            let requiereRecarga = false;

            eventos.forEach(evento => {
                const tarjeta = grid.querySelector(`[data-evento="${evento.idEvento}"]`);
                if (!tarjeta) {
                    requiereRecarga = true;
                    return;
                }

                const titulo = tarjeta.querySelector("[data-titulo]");
                const categoria = tarjeta.querySelector("[data-categoria]");
                const expositor = tarjeta.querySelector("[data-expositor]");
                const fecha = tarjeta.querySelector("[data-fecha]");
                const modalidad = tarjeta.querySelector("[data-modalidad]");
                const duracion = tarjeta.querySelector("[data-duracion]");
                const capacidad = tarjeta.querySelector("[data-capacidad]");
                const vacantes = tarjeta.querySelector("[data-vacantes]");
                const progreso = tarjeta.querySelector("[data-progreso]");
                const inscribir = tarjeta.querySelector("[data-inscribir]");

                if (titulo) titulo.textContent = evento.tituloTema;
                if (categoria) categoria.textContent = evento.categoriaTI;
                if (expositor) expositor.textContent = evento.expositor;
                if (fecha) fecha.textContent = formatearFecha(evento.fechaHora);
                if (modalidad) modalidad.textContent = evento.lugarModalidad;
                if (duracion) duracion.textContent = `${evento.duracionHoras} horas`;
                if (capacidad) capacidad.textContent = `Capacidad: ${evento.capacidad} participantes`;

                if (vacantes) {
                    vacantes.textContent = `${evento.vacantes} vacantes`;
                    vacantes.classList.toggle("agotado", evento.vacantes <= 0);
                }

                if (progreso) {
                    const porcentaje = evento.capacidad > 0
                        ? (evento.capacidad - evento.vacantes) * 100 / evento.capacidad
                        : 0;
                    progreso.style.width = `${porcentaje}%`;
                }

                if (inscribir) {
                    const disponible = evento.vacantes > 0 && new Date(evento.fechaHora) > new Date();
                    inscribir.classList.toggle("disabled", !disponible);
                    inscribir.setAttribute("aria-disabled", String(!disponible));
                    inscribir.textContent = disponible ? "Reservar vacante" : "Inscripción no disponible";
                }
            });

            if (requiereRecarga) {
                window.location.reload();
            }
        } catch {
            if (estado) estado.textContent = "No se pudieron actualizar los eventos.";
        }
    }

    const btnActualizar = document.getElementById("actualizarVacantes");
    if (btnActualizar) {
        btnActualizar.addEventListener("click", actualizarCatalogo);
    }

    // No recargar automaticamente si el usuario esta llenando un formulario de edicion/registro/login
    const esFormularioActivo =
        window.location.pathname.toLowerCase().includes("/registrar") ||
        window.location.pathname.toLowerCase().includes("/editar") ||
        window.location.pathname.toLowerCase().includes("/inscribir") ||
        window.location.pathname.toLowerCase().includes("/cuenta/");

    function manejarCambioEnVivo() {
        if (grid) {
            actualizarCatalogo();
        } else if (!esFormularioActivo) {
            window.location.reload();
        }
    }

    if (hubUrl && typeof signalR !== "undefined") {
        const conexion = new signalR.HubConnectionBuilder()
            .withUrl(hubUrl)
            .withAutomaticReconnect()
            .build();

        conexion.on("EventosActualizados", manejarCambioEnVivo);
        conexion.on("VacantesActualizadas", manejarCambioEnVivo);

        conexion.onreconnected(() => {
            if (estado) estado.textContent = "Sincronizado en tiempo real.";
            if (grid) actualizarCatalogo();
        });

        conexion.onreconnecting(() => {
            if (estado) estado.textContent = "Reconectando servicio en tiempo real...";
        });

        conexion.start()
            .then(() => {
                if (estado) estado.textContent = "Sincronizado en tiempo real.";
            })
            .catch(() => {
                if (estado) estado.textContent = "Actualización periódica activa.";
                if (grid) setInterval(actualizarCatalogo, 15000);
            });
    } else if (grid) {
        if (estado) estado.textContent = "Actualización periódica activa.";
        setInterval(actualizarCatalogo, 15000);
    }
});
