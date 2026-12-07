// Administracion de usuarios: todo el CRUD consume la Web API (/api/usuarios)
(() => {
    const Usuario = {
        tabla: null,
        modal: null,
        form: null,

        init() {
            this.form = $('#formUsuario');
            this.modal = bootstrap.Modal.getOrCreateInstance('#modalUsuario');
            this.inicializarTabla();

            $('#btnNuevoUsuario').on('click', () => this.abrir(null));
            this.form.on('submit', (e) => {
                e.preventDefault();
                this.guardar();
            });
            $('#tblUsuario').on('click', '.btn-editar', (e) => this.cargar($(e.currentTarget).data('id')));
            $('#tblUsuario').on('click', '.btn-eliminar', (e) => this.eliminar($(e.currentTarget).data('id')));
            $('#tblUsuario').on('change', '.switch-estado', (e) => this.cambiarEstado($(e.currentTarget)));
        },

        inicializarTabla() {
            this.tabla = new DataTable('#tblUsuario', {
                ajax: App.fuenteTabla('/api/usuarios', (usuarios) => App.pintarEstadisticas('#estadisticas', [
                    { icono: 'bi-people-fill', color: 'i-azul', valor: usuarios.length, texto: 'Usuarios registrados' },
                    { icono: 'bi-person-check-fill', color: 'i-turquesa', valor: usuarios.filter(u => u.activo).length, texto: 'Activos' },
                    { icono: 'bi-person-x-fill', color: 'i-hielo', valor: usuarios.filter(u => !u.activo).length, texto: 'Inactivos' },
                    { icono: 'bi-shield-lock-fill', color: 'i-celeste', valor: usuarios.filter(u => u.rol === 'Administrador').length, texto: 'Administradores' }
                ])),
                language: App.idiomaTabla,
                columns: [
                    { data: 'id' },
                    {
                        data: 'nombreCompleto',
                        render: (v, type, row) => type !== 'display' ? v : `
                            <div class="celda-usuario"><span class="avatar">${App.escapar(v.substring(0, 1).toUpperCase())}</span>
                            <div><strong>${App.escapar(v)}</strong><div class="small text-muted">@${App.escapar(row.nombreUsuario)}</div></div></div>`
                    },
                    { data: 'correo', render: DataTable.render.text() },
                    {
                        data: 'rol',
                        render: (v, type) => type !== 'display' ? v
                            : `<span class="badge ${v === 'Administrador' ? 'bg-primary' : 'text-bg-light'}">${App.escapar(v)}</span>`
                    },
                    {
                        data: 'ultimaConexion',
                        render: (v, type) => type !== 'display' ? (v ?? '') : (v ? App.fechaHora(v) : '<span class="text-muted">Nunca</span>')
                    },
                    {
                        data: 'activo',
                        render: (v, type, row) => type !== 'display' ? v : `
                            <div class="form-check form-switch m-0">
                                <input class="form-check-input switch-estado" type="checkbox" role="switch" data-id="${row.id}" ${v ? 'checked' : ''} aria-label="Activo">
                            </div>`
                    },
                    { data: null, orderable: false, render: (d, type, row) => App.botonesAcciones(row.id) }
                ]
            });
        },

        abrir(usuario) {
            const esEdicion = usuario !== null;
            this.form[0].reset();
            this.form.validate().resetForm();
            $('#modalUsuarioTitulo span').text(esEdicion ? `Editar usuario #${usuario.id}` : 'Nuevo usuario');
            $('#ayudaContrasenna').text(esEdicion
                ? 'Déjela vacía para conservar la contraseña actual.'
                : 'Mínimo 6 caracteres, con mayúscula, minúscula y número.');

            this.form.find('#Id').val(esEdicion ? usuario.id : 0);
            this.form.find('#NombreCompleto').val(esEdicion ? usuario.nombreCompleto : '');
            this.form.find('#NombreUsuario').val(esEdicion ? usuario.nombreUsuario : '');
            this.form.find('#Correo').val(esEdicion ? usuario.correo : '');
            this.form.find('#Rol').val(esEdicion ? usuario.rol : 'Asociado');
            this.form.find('#Activo').prop('checked', esEdicion ? usuario.activo : true);
            this.modal.show();
        },

        cargar(id) {
            App.api('GET', `/api/usuarios/${id}`, undefined, { cargando: true })
                .then((usuario) => this.abrir(usuario))
                .catch((mensaje) => App.error(mensaje));
        },

        // POST /api/usuarios o PUT /api/usuarios/{id} (JSON)
        guardar() {
            if (!this.form.valid()) return;

            const id = Number(this.form.find('#Id').val());
            const contrasenna = this.form.find('#Contrasenna').val();
            if (id === 0 && !contrasenna) {
                App.error('La contraseña es obligatoria para un usuario nuevo.');
                return;
            }

            const usuario = {
                id,
                nombreCompleto: this.form.find('#NombreCompleto').val().trim(),
                nombreUsuario: this.form.find('#NombreUsuario').val().trim(),
                correo: this.form.find('#Correo').val().trim(),
                rol: this.form.find('#Rol').val(),
                activo: this.form.find('#Activo').is(':checked'),
                contrasenna: contrasenna || null
            };

            const boton = $('#btnGuardarUsuario');
            App.botonCargando(boton, true);
            App.api(id === 0 ? 'POST' : 'PUT', id === 0 ? '/api/usuarios' : `/api/usuarios/${id}`, usuario)
                .then((respuesta) => {
                    App.exito(respuesta.mensaje);
                    this.modal.hide();
                    this.tabla.ajax.reload(null, false);
                })
                .catch((mensaje) => App.error(mensaje))
                .finally(() => App.botonCargando(boton, false));
        },

        // PATCH /api/usuarios/{id}/estado
        cambiarEstado(interruptor) {
            const activo = interruptor.is(':checked');
            App.api('PATCH', `/api/usuarios/${interruptor.data('id')}/estado`, { activo })
                .then((respuesta) => {
                    App.toast(respuesta.mensaje, 'info');
                    this.tabla.ajax.reload(null, false);
                })
                .catch((mensaje) => {
                    App.error(mensaje);
                    interruptor.prop('checked', !activo);
                });
        },

        // DELETE /api/usuarios/{id}
        async eliminar(id) {
            if (!await App.confirmar('Eliminar usuario', 'Esta acción no se puede deshacer. Si el usuario tiene compras, inactívelo en su lugar.', 'Sí, eliminar', 'btn-danger')) return;

            App.api('DELETE', `/api/usuarios/${id}`, undefined, { cargando: true })
                .then((respuesta) => {
                    App.exito(respuesta.mensaje);
                    this.tabla.ajax.reload(null, false);
                })
                .catch((mensaje) => App.error(mensaje));
        }
    };

    $(() => Usuario.init());
})();
