// Administracion de eventos: todo el CRUD consume la Web API (/api/eventos), incluida la subida de imagenes
(() => {
    const MINIMO_IMAGENES = 3;
    const MAXIMO_IMAGENES = 6;

    const Evento = {
        tabla: null,
        modal: null,
        form: null,

        init() {
            this.form = $('#formEvento');
            this.modal = bootstrap.Modal.getOrCreateInstance('#modalEvento');
            this.inicializarTabla();
            this.registrarEventos();
        },

        inicializarTabla() {
            this.tabla = new DataTable('#tblEvento', {
                ajax: App.fuenteTabla('/api/eventos/todos', (eventos) => this.pintarEstadisticas(eventos)),
                language: App.idiomaTabla,
                order: [[2, 'asc']],
                columns: [
                    { data: 'codigo', render: (v, type) => type !== 'display' ? v : `<span class="badge text-bg-light">${App.escapar(v)}</span>` },
                    {
                        data: 'nombre',
                        render: (v, type, row) => type !== 'display' ? v : `
                            <div class="d-flex align-items-center gap-2">
                                ${row.imagenesIds.length ? `<img src="${App.urlImagen(row.imagenesIds[0])}" class="miniatura" alt="" />` : ''}
                                <div><strong>${App.escapar(v)}</strong><div class="small text-muted">${App.escapar(row.categoria)} · ${row.imagenesIds.length} imágenes</div></div>
                            </div>`
                    },
                    {
                        data: 'fechaEvento',
                        render: (v, type, row) => type !== 'display' ? v
                            : `${App.fechaHora(v)}${row.yaOcurrio ? '<br><span class="badge bg-secondary">Realizado</span>' : ''}`
                    },
                    { data: 'precio', render: (v, type) => type === 'display' ? App.colones(v) : v },
                    {
                        data: 'entradasVendidas',
                        render: (v, type, row) => {
                            if (type !== 'display') return v;
                            const porcentaje = row.aforo ? Math.round(v * 100 / row.aforo) : 0;
                            const etiqueta = row.estaAgotado ? '<span class="badge bg-danger">Agotado</span>'
                                : row.bajoAforo ? '<span class="badge bg-warning text-dark">Bajo aforo</span>' : '';
                            return `<div style="min-width:130px"><div class="ocupacion"><div style="width:${porcentaje}%"></div></div>
                                    <div class="ocupacion-texto"><span>${v} / ${row.aforo}</span><span>${row.entradasDisponibles} libres</span></div>${etiqueta}</div>`;
                        }
                    },
                    {
                        data: 'activo',
                        render: (v, type, row) => type !== 'display' ? v : `
                            <div class="form-check form-switch m-0">
                                <input class="form-check-input switch-estado" type="checkbox" role="switch" data-id="${row.id}" ${v ? 'checked' : ''} aria-label="Activo">
                            </div>`
                    },
                    {
                        data: null,
                        orderable: false,
                        render: (d, type, row) => App.botonesAcciones(row.id,
                            `<a href="/Home/Detalle/${row.id}" class="btn-accion editar" title="Ver en la cartelera"><i class="bi bi-eye-fill"></i></a>`)
                    }
                ]
            });
        },

        pintarEstadisticas(eventos) {
            const activos = eventos.filter(e => e.activo);
            App.pintarEstadisticas('#estadisticas', [
                { icono: 'bi-calendar-event-fill', color: 'i-azul', valor: eventos.length, texto: 'Eventos totales' },
                { icono: 'bi-broadcast', color: 'i-turquesa', valor: activos.length, texto: 'Activos en cartelera' },
                { icono: 'bi-ticket-fill', color: 'i-celeste', valor: eventos.reduce((t, e) => t + e.entradasVendidas, 0), texto: 'Entradas vendidas' },
                { icono: 'bi-lightning-charge-fill', color: 'i-hielo', valor: eventos.filter(e => e.bajoAforo && !e.yaOcurrio).length, texto: 'Con bajo aforo' }
            ]);
        },

        registrarEventos() {
            $('#btnNuevoEvento').on('click', () => this.abrir(null));

            this.form.on('submit', (e) => {
                e.preventDefault();
                this.guardar();
            });

            $('#tblEvento').on('click', '.btn-editar', (e) => this.cargar($(e.currentTarget).data('id')));
            $('#tblEvento').on('click', '.btn-eliminar', (e) => this.eliminar($(e.currentTarget).data('id')));
            $('#tblEvento').on('change', '.switch-estado', (e) => this.cambiarEstado($(e.currentTarget)));

            $('#inputImagenes').on('change', (e) => this.previsualizar(e.target.files));
            this.form.on('input', '#Filas, #AsientosPorFila', () => this.mostrarAforo());
        },

        abrir(evento) {
            const esEdicion = evento !== null;
            this.form[0].reset();
            this.form.validate().resetForm();
            this.form.find('.is-invalid').removeClass('is-invalid');
            $('#vistaImagenes').empty();

            $('#modalEventoTitulo span').text(esEdicion ? `Editar ${evento.codigo}` : 'Nuevo evento');
            $('#ayudaImagenes').toggleClass('text-warning', esEdicion).text(esEdicion
                ? `Deje vacío para conservar las ${evento.imagenesIds.length} imágenes actuales, o seleccione entre ${MINIMO_IMAGENES} y ${MAXIMO_IMAGENES} nuevas para reemplazarlas.`
                : `Seleccione entre ${MINIMO_IMAGENES} y ${MAXIMO_IMAGENES} imágenes (máximo 2 MB cada una). La primera es la portada. Se guardan en la base de datos.`);

            if (esEdicion) {
                this.form.find('#Id').val(evento.id);
                this.form.find('#Nombre').val(evento.nombre);
                this.form.find('#Categoria').val(evento.categoria);
                this.form.find('#Descripcion').val(evento.descripcion);
                this.form.find('#Lugar').val(evento.lugar);
                this.form.find('#FechaEvento').val(evento.fechaEvento.substring(0, 16)); // yyyy-MM-ddTHH:mm
                this.form.find('#Precio').val(evento.precio);
                this.form.find('#Filas').val(evento.filas);
                this.form.find('#AsientosPorFila').val(evento.asientosPorFila);
                this.form.find('#Activo').prop('checked', evento.activo);
                $('#vistaImagenes').html(evento.imagenesIds.map(id => `<img src="${App.urlImagen(id)}" alt="" />`).join(''));
            } else {
                this.form.find('#Id').val(0);
                this.form.find('#Activo').prop('checked', true);
            }

            this.mostrarAforo();
            this.modal.show();
        },

        mostrarAforo() {
            const aforo = (Number($('#Filas').val()) || 0) * (Number($('#AsientosPorFila').val()) || 0);
            $('#txtAforo').html(`<i class="bi bi-people-fill"></i> Aforo total: <strong>${aforo}</strong> personas`);
        },

        previsualizar(archivos) {
            $('#vistaImagenes').empty();
            [...archivos].forEach(archivo => $('#vistaImagenes').append($('<img alt="">').attr('src', URL.createObjectURL(archivo))));
        },

        // GET /api/eventos/{id}
        cargar(id) {
            App.api('GET', `/api/eventos/${id}`, undefined, { cargando: true })
                .then((evento) => this.abrir(evento))
                .catch((mensaje) => App.error(mensaje));
        },

        // POST /api/eventos (crear) o PUT /api/eventos/{id} (editar), como multipart/form-data
        guardar() {
            // 1) Validacion en el navegador con jQuery Validation (reglas de las Data Annotations)
            if (!this.form.valid()) return;

            const id = Number(this.form.find('#Id').val());
            const archivos = $('#inputImagenes')[0].files;
            if ((id === 0 || archivos.length > 0) && (archivos.length < MINIMO_IMAGENES || archivos.length > MAXIMO_IMAGENES)) {
                App.error(`Debe seleccionar entre ${MINIMO_IMAGENES} y ${MAXIMO_IMAGENES} imágenes.`);
                return;
            }

            const datos = new FormData(this.form[0]);
            datos.delete('__RequestVerificationToken');
            datos.delete('Activo');
            datos.append('Activo', this.form.find('#Activo').is(':checked'));
            [...archivos].forEach(archivo => datos.append('imagenes', archivo));

            // 2) La API vuelve a validar (Data Annotations + reglas de negocio del servicio)
            const boton = $('#btnGuardarEvento');
            App.botonCargando(boton, true);
            App.api(id === 0 ? 'POST' : 'PUT', id === 0 ? '/api/eventos' : `/api/eventos/${id}`, datos)
                .then((respuesta) => {
                    App.exito(respuesta.mensaje);
                    this.modal.hide();
                    this.tabla.ajax.reload(null, false);
                })
                .catch((mensaje) => App.error(mensaje))
                .finally(() => App.botonCargando(boton, false));
        },

        // PATCH /api/eventos/{id}/estado
        cambiarEstado(interruptor) {
            const activo = interruptor.is(':checked');
            App.api('PATCH', `/api/eventos/${interruptor.data('id')}/estado`, { activo })
                .then((respuesta) => {
                    App.toast(respuesta.mensaje, 'info');
                    this.tabla.ajax.reload(null, false);
                })
                .catch((mensaje) => {
                    App.error(mensaje);
                    interruptor.prop('checked', !activo);
                });
        },

        // DELETE /api/eventos/{id}
        async eliminar(id) {
            if (!await App.confirmar('Eliminar evento', 'Esta acción no se puede deshacer. Si el evento tiene ventas, inactívelo en su lugar.', 'Sí, eliminar', 'btn-danger')) return;

            App.api('DELETE', `/api/eventos/${id}`, undefined, { cargando: true })
                .then((respuesta) => {
                    App.exito(respuesta.mensaje);
                    this.tabla.ajax.reload(null, false);
                })
                .catch((mensaje) => App.error(mensaje));
        }
    };

    $(() => Evento.init());
})();
