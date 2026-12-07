// Historial de ordenes y tickets (GET /api/ordenes)
(() => {
    $(() => {
        App.api('GET', '/api/ordenes')
            .then((ordenes) => pintar(ordenes))
            .catch((mensaje) => {
                App.error(mensaje);
                $('#listaOrdenes').html(`<div class="alert alert-danger">${App.escapar(mensaje)}</div>`);
            });
    });

    function pintar(ordenes) {
        if (ordenes.length === 0) {
            $('#listaOrdenes').html(`
                <div class="card vacio">
                    <i class="bi bi-ticket-perforated"></i>
                    <h2 class="h4 fw-bold mt-3">Aún no tiene compras</h2>
                    <p class="text-muted">Explore la cartelera y reserve su lugar.</p>
                    <div><a href="/" class="btn btn-primary"><i class="bi bi-calendar2-week-fill"></i> Ver cartelera</a></div>
                </div>`);
            return;
        }

        App.pintarEstadisticas('#resumenCompras', [
            { icono: 'bi-receipt', color: 'i-azul', valor: ordenes.length, texto: 'Órdenes' },
            { icono: 'bi-ticket-fill', color: 'i-celeste', valor: ordenes.reduce((t, o) => t + o.cantidadEntradas, 0), texto: 'Entradas compradas' },
            { icono: 'bi-cash-coin', color: 'i-hielo', valor: App.colones(ordenes.reduce((t, o) => t + o.total, 0)), texto: 'Total invertido' }
        ]);

        $('#listaOrdenes').html(ordenes.map(orden => `
            <div class="card orden-card mb-4">
                <div class="orden-cabecera">
                    <span><i class="bi bi-receipt"></i> Orden #${orden.id}</span>
                    <span>${App.fechaHora(orden.fechaOrden)}</span>
                    <strong>${App.colones(orden.total)}</strong>
                </div>
                <div class="p-3 p-lg-4 d-flex flex-column gap-3">
                    ${orden.detalles.map(detalle => `
                        <div class="ticket ${detalle.eventoRealizado ? 'realizado' : ''}">
                            <div class="ticket-lado">
                                <span class="dia">${new Date(detalle.fechaEvento).getDate()}</span>
                                <span class="mes">${new Date(detalle.fechaEvento).toLocaleDateString('es-CR', { month: 'short', year: 'numeric' })}</span>
                                <span class="hora"><i class="bi bi-clock"></i> ${new Date(detalle.fechaEvento).toLocaleTimeString('es-CR', { hour: '2-digit', minute: '2-digit' })}</span>
                            </div>
                            <div class="ticket-cuerpo">
                                <div class="d-flex justify-content-between gap-2">
                                    <h2 class="h5"><a href="/Home/Detalle/${detalle.idEvento}" class="text-reset text-decoration-none">${App.escapar(detalle.nombreEvento)}</a></h2>
                                    ${detalle.eventoRealizado ? '<span class="badge bg-secondary align-self-start">Realizado</span>' : ''}
                                </div>
                                <div class="info-linea mb-2"><i class="bi bi-geo-alt-fill"></i> ${App.escapar(detalle.lugar)}</div>
                                <div class="d-flex flex-column gap-1 mb-2">
                                    ${detalle.tickets.map(t => `
                                        <div class="ticket-linea"><span class="asiento-chip"><i class="bi bi-person-fill"></i>${App.escapar(t.asiento)}</span>
                                        <code class="small text-muted">${App.escapar(t.codigo)}</code></div>`).join('')}
                                </div>
                                <div class="d-flex justify-content-between small text-muted border-top pt-2">
                                    <span>${detalle.cantidad} × ${App.colones(detalle.precioUnitario)}</span>
                                    <strong class="text-primary">${App.colones(detalle.subtotal)}</strong>
                                </div>
                                ${detalle.eventoRealizado ? `<a href="/Home/Detalle/${detalle.idEvento}#zonaResena" class="btn btn-sm btn-outline-primary mt-2"><i class="bi bi-star"></i> Dejar reseña</a>` : ''}
                            </div>
                        </div>`).join('')}
                </div>
            </div>`).join(''));
    }
})();
