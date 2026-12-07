// Seleccion de asientos y POST asincrono al carrito (Web API).
// Modos: "asociado" (puede agregar), "visitante" (al agregar se le pide iniciar sesion) y "admin" (solo ve la ocupacion)
(() => {
    const MAXIMO_ASIENTOS = 10;

    const Asientos = {
        mapa: null,
        idEvento: 0,
        precio: 0,
        modo: 'visitante',
        seleccionados: new Set(),

        init() {
            this.mapa = $('#mapaAsientos');
            this.idEvento = Number(this.mapa.data('evento'));
            this.precio = Number(this.mapa.data('precio'));
            this.modo = this.mapa.data('modo');

            if (this.modo === 'admin') {
                this.mapa.find('.asiento').prop('disabled', true); // El administrador solo consulta la ocupacion
                return;
            }

            this.mapa.on('click', '.asiento:not(.ocupado):not(.en-carrito)', function () {
                Asientos.alternar($(this));
            });
            $('#btnAgregar').on('click', () => this.modo === 'asociado' ? this.agregar() : this.pedirSesion(this.mapa.data('login')));

            // El enlace "Regístrese" tambien conserva la seleccion
            $('.btn-guardar-seleccion').on('click', (e) => {
                e.preventDefault();
                this.pedirSesion($(e.currentTarget).attr('href'));
            });

            this.restaurarSeleccion();
        },

        claveSeleccion() {
            return `asientosSeleccionados-${this.idEvento}`;
        },

        alternar(boton) {
            const codigo = boton.data('codigo');
            if (this.seleccionados.has(codigo)) {
                this.seleccionados.delete(codigo);
                boton.removeClass('seleccionado');
            } else {
                if (this.seleccionados.size >= MAXIMO_ASIENTOS) {
                    App.error(`Solo puede seleccionar hasta ${MAXIMO_ASIENTOS} asientos.`);
                    return;
                }
                this.seleccionados.add(codigo);
                boton.addClass('seleccionado');
            }
            this.actualizarResumen();
        },

        actualizarResumen() {
            const lista = [...this.seleccionados];
            $('#txtAsientos').html(lista.length
                ? lista.map(c => `<span class="asiento-chip"><i class="bi bi-person-fill"></i>${App.escapar(c)}</span>`).join('')
                : 'Ninguno');
            $('#txtCantidad').text(lista.length);
            $('#txtTotal').text(App.colones(lista.length * this.precio));
            $('#btnAgregar').prop('disabled', lista.length === 0);
        },

        /**
         * Visitante sin sesion: guarda la seleccion en el navegador (sessionStorage) y lo envia al login o al registro.
         * Al volver al mapa, restaurarSeleccion() marca otra vez los mismos asientos.
         */
        async pedirSesion(url) {
            const confirmado = this.seleccionados.size === 0 || await App.confirmar('Inicie sesión para continuar',
                'Para agregar entradas al carrito debe iniciar sesión o registrarse como asociado. <strong>Sus asientos seleccionados se mantendrán.</strong>',
                'Continuar');
            if (!confirmado) return;

            try {
                sessionStorage.setItem(this.claveSeleccion(), JSON.stringify([...this.seleccionados]));
            } catch {
                // Si el navegador no permite sessionStorage, solo se pierde la seleccion
            }
            window.location.href = url;
        },

        restaurarSeleccion() {
            let guardados = [];
            try {
                guardados = JSON.parse(sessionStorage.getItem(this.claveSeleccion()) ?? '[]');
                sessionStorage.removeItem(this.claveSeleccion());
            } catch {
                return;
            }

            // Solo se restauran los asientos que siguen libres
            const restaurados = guardados
                .map(codigo => this.mapa.find(`.asiento[data-codigo="${codigo}"]`))
                .filter(boton => boton.length && !boton.hasClass('ocupado') && !boton.hasClass('en-carrito'))
                .slice(0, MAXIMO_ASIENTOS);

            restaurados.forEach(boton => {
                this.seleccionados.add(boton.data('codigo'));
                boton.addClass('seleccionado');
            });
            this.actualizarResumen();

            if (restaurados.length > 0 && this.modo === 'asociado') {
                App.toast('Recuperamos los asientos que había elegido. Ya puede agregarlos al carrito.', 'info');
            }
            if (restaurados.length < guardados.length) {
                App.error('Algunos asientos que había elegido ya no están disponibles.');
            }
        },

        // POST /api/carrito: agrega los asientos sin recargar la pagina
        agregar() {
            const boton = $('#btnAgregar');
            App.botonCargando(boton, true);

            App.api('POST', '/api/carrito', { idEvento: this.idEvento, asientos: [...this.seleccionados] })
                .then((respuesta) => {
                    App.toast(respuesta.mensaje, 'exito');
                    App.actualizarContadorCarrito(respuesta.dato.cantidadEntradas);
                    this.seleccionados.forEach(codigo =>
                        this.mapa.find(`[data-codigo="${codigo}"]`).removeClass('seleccionado').addClass('en-carrito').prop('disabled', true));
                    this.seleccionados.clear();
                })
                .catch((mensaje) => {
                    App.error(mensaje);
                    this.recargarAsientos();
                })
                .finally(() => {
                    App.botonCargando(boton, false);
                    this.actualizarResumen();
                });
        },

        // GET /api/eventos/{id}/asientos: refresca los vendidos (por si otro asociado compro mientras tanto)
        recargarAsientos() {
            App.api('GET', `/api/eventos/${this.idEvento}/asientos`).then((mapa) => {
                mapa.filas.flat().filter(a => a.ocupado || a.enCarrito).forEach(a => {
                    this.seleccionados.delete(a.codigo);
                    this.mapa.find(`[data-codigo="${a.codigo}"]`)
                        .removeClass('seleccionado').addClass(a.ocupado ? 'ocupado' : 'en-carrito').prop('disabled', true);
                });
                this.actualizarResumen();
            });
        }
    };

    $(() => Asientos.init());
})();
