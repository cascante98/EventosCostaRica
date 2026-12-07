// Carrito de compras: todas las operaciones consumen la Web API (/api/carrito)
(() => {
    const Carrito = {
        datos: null,

        init() {
            $('#btnConfirmar').on('click', () => this.confirmar());
            $('#btnVaciar').on('click', () => this.vaciar());
            $('#listaCarrito').on('click', '.btn-quitar', (e) => this.quitar(Number($(e.currentTarget).data('id'))));
            this.cargar();
        },

        // GET /api/carrito
        cargar() {
            App.api('GET', '/api/carrito')
                .then((carrito) => this.pintar(carrito))
                .catch((mensaje) => {
                    App.error(mensaje);
                    $('#listaCarrito').html(`<div class="alert alert-danger">${App.escapar(mensaje)}</div>`);
                });
        },

        pintar(carrito) {
            this.datos = carrito;
            App.actualizarContadorCarrito(carrito.cantidadEntradas);

            $('#txtEventos').text(carrito.eventos.length);
            $('#txtEntradas').text(carrito.cantidadEntradas);
            $('#txtTotalCarrito').text(App.colones(carrito.total));
            $('#btnConfirmar').prop('disabled', !carrito.puedeConfirmarse);
            $('#btnVaciar').prop('disabled', carrito.eventos.length === 0);

            if (carrito.eventos.length === 0) {
                $('#listaCarrito').html(`
                    <div class="card vacio">
                        <i class="bi bi-cart-x"></i>
                        <h2 class="h4 fw-bold mt-3">Su carrito está vacío</h2>
                        <p class="text-muted">Explore la cartelera y elija sus asientos.</p>
                        <div><a href="/" class="btn btn-primary"><i class="bi bi-calendar2-week-fill"></i> Ver cartelera</a></div>
                    </div>`);
                return;
            }

            $('#listaCarrito').html(carrito.eventos.map(evento => `
                <div class="card carrito-evento mb-3 ${evento.disponible ? '' : 'no-disponible'}">
                    <div class="card-body p-4">
                        <div class="d-flex flex-wrap justify-content-between gap-2 mb-2">
                            <div>
                                <span class="small text-muted">${App.escapar(evento.codigoEvento)}</span>
                                <h2 class="h5 fw-bold mb-1">${App.escapar(evento.nombreEvento)}</h2>
                                <div class="info-linea mb-0"><i class="bi bi-calendar-event-fill"></i> ${App.fechaHora(evento.fechaEvento)} · <i class="bi bi-geo-alt-fill"></i> ${App.escapar(evento.lugar)}</div>
                            </div>
                            <div class="text-end">
                                <div class="small text-muted">${evento.items.length} × ${App.colones(evento.precioUnitario)}</div>
                                <strong class="fs-5 text-primary">${App.colones(evento.subtotal)}</strong>
                            </div>
                        </div>
                        ${evento.aviso ? `<div class="alert alert-warning py-2 small mb-2"><i class="bi bi-exclamation-triangle-fill"></i> ${App.escapar(evento.aviso)}</div>` : ''}
                        <div class="d-flex flex-wrap gap-2">
                            ${evento.items.map(item => `
                                <span class="asiento-chip ${item.yaVendido ? 'vendido' : ''}" title="${item.yaVendido ? 'Ya vendido' : 'Asiento'}">
                                    <i class="bi bi-person-fill"></i>${App.escapar(item.asiento)}
                                    <button type="button" class="btn-quitar" data-id="${item.id}" aria-label="Quitar asiento ${App.escapar(item.asiento)}"><i class="bi bi-x-lg"></i></button>
                                </span>`).join('')}
                        </div>
                    </div>
                </div>`).join(''));
        },

        // DELETE /api/carrito/items/{id}
        quitar(idItem) {
            App.api('DELETE', `/api/carrito/items/${idItem}`, undefined, { cargando: true })
                .then((respuesta) => {
                    App.toast(respuesta.mensaje, 'info');
                    this.pintar(respuesta.dato);
                })
                .catch((mensaje) => App.error(mensaje));
        },

        // DELETE /api/carrito
        async vaciar() {
            if (!await App.confirmar('Vaciar carrito', '¿Desea quitar todas las entradas del carrito?', 'Sí, vaciar', 'btn-danger')) return;

            App.api('DELETE', '/api/carrito', undefined, { cargando: true })
                .then((respuesta) => {
                    App.toast(respuesta.mensaje, 'info');
                    this.pintar(respuesta.dato);
                })
                .catch((mensaje) => App.error(mensaje));
        },

        // POST /api/carrito/confirmar: el aforo se valida y descuenta en una transaccion
        async confirmar() {
            const carrito = this.datos;
            const detalle = carrito.eventos.map(e => `<li>${App.escapar(e.nombreEvento)}: ${e.items.length} entrada(s) — ${App.colones(e.subtotal)}</li>`).join('');
            const confirmado = await App.confirmar('Confirmar compra',
                `<ul class="mb-2">${detalle}</ul><strong>Total: ${App.colones(carrito.total)}</strong><p class="small text-muted mt-2 mb-0">No se realiza el pago en línea.</p>`,
                'Comprar ahora');
            if (!confirmado) return;

            const boton = $('#btnConfirmar');
            App.botonCargando(boton, true);
            App.api('POST', '/api/carrito/confirmar', undefined, { cargando: true })
                .then((respuesta) => {
                    App.actualizarContadorCarrito(0);
                    this.mostrarTickets(respuesta);
                })
                .catch((mensaje) => {
                    // Aforo insuficiente o asiento vendido: la orden no se crea y se refresca el carrito
                    App.error(mensaje);
                    App.botonCargando(boton, false);
                    this.cargar();
                });
        },

        mostrarTickets(respuesta) {
            const orden = respuesta.dato;
            const tickets = orden.detalles.flatMap(d => d.tickets.map(t => `
                <li class="list-group-item d-flex justify-content-between">
                    <span><strong>${App.escapar(d.nombreEvento)}</strong> · Asiento ${App.escapar(t.asiento)}</span>
                    <code class="small">${App.escapar(t.codigo)}</code>
                </li>`)).join('');

            $('#listaCarrito').html(`
                <div class="card p-4">
                    <div class="text-center mb-3">
                        <i class="bi bi-patch-check-fill text-success" style="font-size:3.5rem"></i>
                        <h2 class="h4 fw-bold mt-2">${App.escapar(respuesta.mensaje)}</h2>
                        <p class="text-muted mb-0">Total pagado: <strong>${App.colones(orden.total)}</strong></p>
                    </div>
                    <h3 class="h6 fw-bold">Sus tickets</h3>
                    <ul class="list-group mb-3">${tickets}</ul>
                    <a href="/Compra/Historial" class="btn btn-primary"><i class="bi bi-ticket-detailed-fill"></i> Ver mis compras</a>
                </div>`);
            $('#txtEventos, #txtEntradas').text(0);
            $('#txtTotalCarrito').text(App.colones(0));
            $('#btnConfirmar').html('<i class="bi bi-bag-check-fill"></i> Confirmar compra').prop('disabled', true);
            $('#btnVaciar').prop('disabled', true);
            App.exito('Compra confirmada.');
        }
    };

    $(() => Carrito.init());
})();
