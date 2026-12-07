// Moderacion de resennas: GET /api/resenas?estado= y PUT /api/resenas/{id}/moderar (sin recargar la pagina)
(() => {
    const Moderacion = {
        estado: 'Pendiente',

        init() {
            $('#filtroResenas').on('click', '.nav-link', (e) => {
                $('#filtroResenas .nav-link').removeClass('active');
                this.estado = $(e.currentTarget).addClass('active').data('estado');
                this.cargar();
            });
            $('#listaResenas').on('click', '.btn-moderar', (e) => {
                const boton = $(e.currentTarget);
                this.moderar(boton.data('id'), boton.data('aprobar') === true, boton);
            });
            this.cargar();
        },

        cargar() {
            $('#listaResenas').html('<div class="col-12 text-center text-muted py-5"><div class="spinner-border text-primary" role="status"></div><div class="mt-2">Cargando reseñas...</div></div>');
            App.api('GET', `/api/resenas${this.estado ? `?estado=${encodeURIComponent(this.estado)}` : ''}`)
                .then((resenas) => this.pintar(resenas))
                .catch((mensaje) => App.error(mensaje));
            this.actualizarContador();
        },

        actualizarContador() {
            App.api('GET', '/api/resenas?estado=Pendiente')
                .then((pendientes) => $('#contadorPendientes').text(pendientes.length || ''));
        },

        pintar(resenas) {
            if (resenas.length === 0) {
                $('#listaResenas').html(`<div class="col-12"><div class="card vacio"><i class="bi bi-chat-square-dots"></i>
                    <h2 class="h5 fw-bold mt-3">No hay reseñas ${this.estado ? this.estado.toLowerCase() + 's' : ''}</h2></div></div>`);
                return;
            }

            const colores = { Pendiente: 'bg-warning text-dark', Aprobada: 'bg-success', Rechazada: 'bg-danger' };
            $('#listaResenas').html(resenas.map(r => `
                <div class="col-lg-6" id="resena-${r.id}">
                    <div class="card resena-moderar h-100 p-4">
                        <div class="d-flex justify-content-between gap-2 mb-1">
                            <a href="/Home/Detalle/${r.idEvento}" class="fw-bold text-decoration-none">${App.escapar(r.nombreEvento)}</a>
                            <span class="badge ${colores[r.estado]} estado-resena">${App.escapar(r.estado)}</span>
                        </div>
                        <div class="small text-muted mb-2"><i class="bi bi-person-fill"></i> ${App.escapar(r.nombreUsuario)} · ${App.fecha(r.fecha)}</div>
                        <div class="estrellas mb-2">${App.estrellas(r.calificacion)}</div>
                        <p class="flex-grow-1">${App.escapar(r.comentario)}</p>
                        <div class="d-flex gap-2">
                            <button type="button" class="btn btn-success btn-sm btn-moderar" data-id="${r.id}" data-aprobar="true" ${r.estado === 'Aprobada' ? 'disabled' : ''}><i class="bi bi-check-lg"></i> Aprobar</button>
                            <button type="button" class="btn btn-outline-danger btn-sm btn-moderar" data-id="${r.id}" data-aprobar="false" ${r.estado === 'Rechazada' ? 'disabled' : ''}><i class="bi bi-x-lg"></i> Rechazar</button>
                        </div>
                    </div>
                </div>`).join(''));
        },

        // PUT /api/resenas/{id}/moderar
        moderar(id, aprobar, boton) {
            App.botonCargando(boton, true);
            App.api('PUT', `/api/resenas/${id}/moderar`, { aprobar })
                .then((respuesta) => {
                    App.toast(respuesta.mensaje, aprobar ? 'exito' : 'info');
                    const tarjeta = $(`#resena-${id}`);
                    if (this.estado) {
                        // Ya no pertenece al filtro actual: se retira de la lista sin recargar
                        tarjeta.fadeOut(300, () => {
                            tarjeta.remove();
                            if (!$('#listaResenas .resena-moderar').length) this.pintar([]);
                        });
                    } else {
                        this.cargar();
                    }
                    this.actualizarContador();
                })
                .catch((mensaje) => {
                    App.error(mensaje);
                    App.botonCargando(boton, false);
                });
        }
    };

    $(() => Moderacion.init());
})();
