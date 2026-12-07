// Formulario de resenna en el detalle del evento (consume la Web API)
(() => {
    const Resena = {
        zona: null,
        idEvento: 0,
        calificacion: 0,

        init() {
            this.zona = $('#zonaResena');
            if (!this.zona.length) return;
            this.idEvento = Number(this.zona.data('evento'));
            this.verificarPermiso();
        },

        // GET /api/resenas/permiso/{id}: solo puede opinar quien asistio y no ha opinado
        verificarPermiso() {
            App.api('GET', `/api/resenas/permiso/${this.idEvento}`)
                .then((permiso) => permiso.permitido ? this.pintarFormulario() : this.zona.html(
                    `<div class="alert alert-light border mb-0 small"><i class="bi bi-info-circle"></i> ${App.escapar(permiso.motivo)}</div>`))
                .catch(() => this.zona.empty());
        },

        pintarFormulario() {
            this.zona.html(`
                <form id="formResena" class="resena-form" novalidate>
                    <label class="form-label">Su calificación</label>
                    <div class="selector-estrellas mb-2" role="radiogroup" aria-label="Calificación">
                        ${[1, 2, 3, 4, 5].map(i => `<button type="button" class="estrella" data-valor="${i}" aria-label="${i} estrellas"><i class="bi bi-star"></i></button>`).join('')}
                    </div>
                    <div class="mb-2">
                        <label for="txtComentario" class="form-label">Comentario</label>
                        <textarea id="txtComentario" class="form-control" rows="3" maxlength="1000" minlength="5" required placeholder="¿Qué le pareció el evento?"></textarea>
                        <div class="invalid-feedback">Escriba un comentario de al menos 5 caracteres.</div>
                    </div>
                    <button type="submit" class="btn btn-primary" id="btnEnviarResena"><i class="bi bi-send-fill"></i> Enviar reseña</button>
                    <span class="small text-muted ms-2">Se publicará cuando un administrador la apruebe.</span>
                </form>`);

            this.zona.on('click', '.estrella', (e) => this.marcar(Number($(e.currentTarget).data('valor'))));
            $('#formResena').on('submit', (e) => {
                e.preventDefault();
                this.enviar();
            });
        },

        marcar(valor) {
            this.calificacion = valor;
            this.zona.find('.estrella i').each(function (indice) {
                $(this).toggleClass('bi-star-fill', indice < valor).toggleClass('bi-star', indice >= valor);
            });
        },

        // POST /api/resenas
        enviar() {
            const comentario = $('#txtComentario');
            const valido = comentario.val().trim().length >= 5;
            comentario.toggleClass('is-invalid', !valido);

            if (this.calificacion === 0) {
                App.error('Seleccione una calificación de 1 a 5 estrellas.');
                return;
            }
            if (!valido) return;

            const boton = $('#btnEnviarResena');
            App.botonCargando(boton, true);
            App.api('POST', '/api/resenas', { idEvento: this.idEvento, calificacion: this.calificacion, comentario: comentario.val().trim() })
                .then((respuesta) => {
                    App.exito(respuesta.mensaje);
                    this.zona.html(`<div class="alert alert-success mb-0"><i class="bi bi-hourglass-split"></i> ${App.escapar(respuesta.mensaje)}</div>`);
                })
                .catch((mensaje) => {
                    App.error(mensaje);
                    App.botonCargando(boton, false);
                });
        }
    };

    $(() => Resena.init());
})();
