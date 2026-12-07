// Funciones comunes a todas las pantallas.
// Todas las llamadas AJAX van a la Web API interna (App.api) con el token JWT del usuario,
// y los mensajes usan componentes de Bootstrap: Toasts, Modal de confirmacion y Spinner.
(() => {
    const urlApi = $('meta[name="api-url"]').attr('content') ?? '';
    const tokenApi = $('meta[name="api-token"]').attr('content');

    // Si una imagen de evento no carga, se muestra un recuadro con degradado
    const reemplazarImagen = (img) => $(img).replaceWith(`<div class="${img.className} banner-vacio"><i class="bi bi-stars"></i></div>`);
    $('img[data-banner]').each(function () {
        if (this.complete && this.naturalWidth === 0) {
            reemplazarImagen(this);
        } else {
            $(this).on('error', () => reemplazarImagen(this));
        }
    });

    let peticionesActivas = 0;

    const App = {
        urlApi,

        /**
         * Llama a la Web API interna.
         * @param {string} metodo GET, POST, PUT, PATCH o DELETE.
         * @param {string} ruta Ruta relativa, ej. '/api/carrito'.
         * @param {object|FormData} [datos] Cuerpo (JSON) o FormData (archivos).
         * @param {{cargando?: boolean}} [opciones] cargando: muestra el spinner global mientras responde.
         * @returns {Promise<any>} Cuerpo de la respuesta. Si falla, rechaza con un mensaje listo para mostrar.
         */
        api(metodo, ruta, datos, opciones = {}) {
            const esFormulario = datos instanceof FormData;
            const ajustes = {
                url: urlApi + ruta,
                type: metodo,
                headers: tokenApi ? { Authorization: `Bearer ${tokenApi}` } : {},
                dataType: 'json'
            };

            if (datos !== undefined) {
                ajustes.data = esFormulario ? datos : JSON.stringify(datos);
                ajustes.contentType = esFormulario ? false : 'application/json';
                ajustes.processData = !esFormulario;
            }

            if (opciones.cargando) {
                App.cargando(true);
            }

            return new Promise((resolver, rechazar) => {
                $.ajax(ajustes)
                    .done((respuesta) => resolver(respuesta))
                    .fail((xhr) => rechazar(App.mensajeError(xhr)))
                    .always(() => opciones.cargando && App.cargando(false));
            });
        },

        /**
         * Convierte una respuesta fallida de la API en un mensaje para el usuario.
         */
        mensajeError(xhr) {
            if (xhr.status === 0) return 'No se pudo conectar con la API. Verifique que EventosCostaRica.API esté en ejecución.';
            if (xhr.status === 401) return 'Su sesión expiró. Recargue la página e inicie sesión de nuevo.';
            if (xhr.status === 403) return 'No tiene permisos para realizar esta operación.';
            return xhr.responseJSON?.mensaje ?? xhr.responseJSON?.description ?? 'Ocurrió un error inesperado.';
        },

        /**
         * Toast de Bootstrap. tipo: 'exito' | 'error' | 'info'.
         */
        toast(mensaje, tipo = 'exito') {
            const estilos = {
                exito: { clase: 'text-bg-success', icono: 'bi-check-circle-fill' },
                error: { clase: 'text-bg-danger', icono: 'bi-x-octagon-fill' },
                info: { clase: 'text-bg-primary', icono: 'bi-info-circle-fill' }
            };
            const estilo = estilos[tipo] ?? estilos.info;
            const toast = $(`
                <div class="toast align-items-center border-0 ${estilo.clase}" role="alert" aria-live="assertive" aria-atomic="true">
                    <div class="d-flex">
                        <div class="toast-body"><i class="bi ${estilo.icono} me-2"></i>${App.escapar(mensaje)}</div>
                        <button type="button" class="btn-close btn-close-white me-2 m-auto" data-bs-dismiss="toast" aria-label="Cerrar"></button>
                    </div>
                </div>`);
            $('#contenedorToasts').append(toast);
            toast.on('hidden.bs.toast', () => toast.remove());
            bootstrap.Toast.getOrCreateInstance(toast[0], { delay: tipo === 'error' ? 7000 : 4000 }).show();
        },

        exito(mensaje) { App.toast(mensaje, 'exito'); },

        error(mensaje) { App.toast(mensaje || 'Ocurrió un error inesperado.', 'error'); },

        /**
         * Modal de confirmacion de Bootstrap.
         * @returns {Promise<boolean>} true si el usuario confirma.
         */
        confirmar(titulo, texto, textoBoton = 'Aceptar', claseBoton = 'btn-primary') {
            const modal = $('#modalConfirmacion');
            modal.find('#modalConfirmacionTitulo span').text(titulo);
            modal.find('#modalConfirmacionTexto').html(texto);
            const boton = modal.find('#btnModalConfirmar').text(textoBoton).attr('class', `btn ${claseBoton}`);

            return new Promise((resolver) => {
                let confirmado = false;
                boton.off('click').on('click', () => {
                    confirmado = true;
                    bootstrap.Modal.getInstance(modal[0]).hide();
                });
                modal.off('hidden.bs.modal').on('hidden.bs.modal', () => resolver(confirmado));
                bootstrap.Modal.getOrCreateInstance(modal[0]).show();
            });
        },

        /**
         * Spinner de carga global (overlay) durante las operaciones asincronas.
         */
        cargando(mostrar) {
            peticionesActivas = Math.max(0, peticionesActivas + (mostrar ? 1 : -1));
            $('#cargandoGlobal').toggleClass('d-none', peticionesActivas === 0);
        },

        /**
         * Pone un spinner dentro de un boton mientras se espera la respuesta.
         */
        botonCargando(boton, cargando) {
            const $boton = $(boton);
            if (cargando) {
                $boton.data('html', $boton.html()).prop('disabled', true)
                    .html('<span class="spinner-border spinner-border-sm me-1" aria-hidden="true"></span> Procesando...');
            } else {
                $boton.prop('disabled', false).html($boton.data('html'));
            }
        },

        /**
         * Fuente de datos para DataTables que consume la API (con manejo de errores).
         */
        fuenteTabla(ruta, alCargar) {
            return (data, callback) => {
                App.api('GET', ruta)
                    .then((filas) => {
                        alCargar?.(filas);
                        callback({ data: filas });
                    })
                    .catch((mensaje) => {
                        App.error(mensaje);
                        callback({ data: [] });
                    });
            };
        },

        /**
         * Actualiza el contador del carrito en el menu (solo Asociados).
         * @param {number} [cantidad] Si no se indica, se consulta a la API.
         */
        actualizarContadorCarrito(cantidad) {
            const contador = $('#contadorCarrito');
            if (!contador.length) return;

            const pintar = (valor) => contador.text(valor).toggleClass('d-none', !valor);
            if (cantidad !== undefined) {
                pintar(cantidad);
                return;
            }
            App.api('GET', '/api/carrito').then((carrito) => pintar(carrito.cantidadEntradas)).catch(() => pintar(0));
        },

        urlImagen(id) {
            return `${urlApi}/api/eventos/imagenes/${id}`;
        },

        // Escapa texto antes de insertarlo como HTML (evita XSS)
        escapar(texto) {
            return $('<div>').text(texto ?? '').html();
        },

        colones(valor) {
            return '₡' + Number(valor).toLocaleString('es-CR', { maximumFractionDigits: 0 });
        },

        fecha(valor) {
            return new Date(valor).toLocaleDateString('es-CR', { day: '2-digit', month: 'short', year: 'numeric' });
        },

        fechaHora(valor) {
            return new Date(valor).toLocaleString('es-CR', { dateStyle: 'medium', timeStyle: 'short' });
        },

        estrellas(cantidad) {
            return [1, 2, 3, 4, 5].map(i => `<i class="bi ${i <= cantidad ? 'bi-star-fill' : 'bi-star'}"></i>`).join('');
        },

        botonesAcciones(id, extra = '') {
            return `<div class="d-flex gap-2">
                        ${extra}
                        <button type="button" class="btn-accion editar btn-editar" data-id="${id}" title="Editar"><i class="bi bi-pencil-fill"></i></button>
                        <button type="button" class="btn-accion eliminar btn-eliminar" data-id="${id}" title="Eliminar"><i class="bi bi-trash3-fill"></i></button>
                    </div>`;
        },

        // Tarjetas de estadisticas: [{ icono, color, valor, texto }]
        pintarEstadisticas(selector, datos) {
            $(selector).html(datos.map(d => `
                <div class="mini-stat">
                    <div class="dato-icono ${d.color}"><i class="bi ${d.icono}"></i></div>
                    <div><strong>${d.valor}</strong><span>${d.texto}</span></div>
                </div>`).join(''));
        },

        idiomaTabla: {
            search: 'Buscar:',
            lengthMenu: 'Mostrar _MENU_ registros',
            info: 'Mostrando _START_ a _END_ de _TOTAL_ registros',
            infoEmpty: 'Sin registros',
            zeroRecords: 'No se encontraron resultados',
            emptyTable: 'No hay datos',
            loadingRecords: '<span class="spinner-border spinner-border-sm"></span> Cargando...'
        }
    };

    window.App = App;

    $(() => App.actualizarContadorCarrito());
})();
