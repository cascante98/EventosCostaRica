// Dashboard del Administrador: GET /api/dashboard y graficos con Chart.js
(() => {
    const Dashboard = {
        graficoVentas: null,
        graficoIngresos: null,

        init() {
            $('#btnActualizar').on('click', () => this.cargar());
            this.cargar();
        },

        cargar() {
            $('.grafico-cargando').removeClass('d-none');
            const boton = $('#btnActualizar');
            App.botonCargando(boton, true);

            App.api('GET', '/api/dashboard')
                .then((datos) => {
                    this.pintarTarjetas(datos);
                    this.pintarVentas(datos.ventasUltimaSemana);
                    this.pintarIngresos(datos.ingresosPorEvento);
                    this.pintarBajoAforo(datos.eventosBajoAforo);
                })
                .catch((mensaje) => App.error(mensaje))
                .finally(() => {
                    $('.grafico-cargando').addClass('d-none');
                    App.botonCargando(boton, false);
                });
        },

        pintarTarjetas(d) {
            App.pintarEstadisticas('#tarjetasDashboard', [
                { icono: 'bi-people-fill', color: 'i-azul', valor: d.totalUsuarios, texto: `Usuarios (${d.usuariosActivos} activos · ${d.usuariosInactivos} inactivos)` },
                { icono: 'bi-calendar-event-fill', color: 'i-turquesa', valor: d.eventosEnCartelera, texto: 'Eventos en cartelera' },
                { icono: 'bi-rocket-takeoff-fill', color: 'i-celeste', valor: d.eventosProximos, texto: 'Eventos próximos' },
                { icono: 'bi-lightning-charge-fill', color: 'i-hielo', valor: d.eventosBajoAforo.length, texto: 'Con bajo aforo' }
            ]);
        },

        pintarVentas(ventas) {
            this.graficoVentas?.destroy();
            this.graficoVentas = new Chart(document.getElementById('graficoVentas'), {
                type: 'bar',
                data: {
                    labels: ventas.map(v => v.dia),
                    datasets: [
                        { label: 'Entradas', data: ventas.map(v => v.entradas), backgroundColor: '#38bdf8', borderRadius: 8, yAxisID: 'y' },
                        { label: 'Ingresos (₡)', data: ventas.map(v => v.ingresos), type: 'line', borderColor: '#1d6fe0', backgroundColor: '#1d6fe0', tension: .35, yAxisID: 'y1' }
                    ]
                },
                options: {
                    maintainAspectRatio: false,
                    interaction: { mode: 'index', intersect: false },
                    scales: {
                        y: { beginAtZero: true, ticks: { precision: 0 }, title: { display: true, text: 'Entradas' } },
                        y1: { beginAtZero: true, position: 'right', grid: { drawOnChartArea: false }, ticks: { callback: (v) => App.colones(v) } }
                    }
                }
            });
        },

        pintarIngresos(ingresos) {
            this.graficoIngresos?.destroy();
            this.graficoIngresos = new Chart(document.getElementById('graficoIngresos'), {
                type: 'bar',
                data: {
                    labels: ingresos.map(i => i.evento.length > 22 ? i.evento.substring(0, 21) + '…' : i.evento),
                    datasets: [{ label: 'Ingresos', data: ingresos.map(i => i.ingresos), backgroundColor: ['#1d6fe0', '#0ea5e9', '#38bdf8', '#06b6d4', '#7dd3fc', '#0284c7', '#2563eb', '#67e8f9'], borderRadius: 8 }]
                },
                options: {
                    indexAxis: 'y',
                    maintainAspectRatio: false,
                    plugins: {
                        legend: { display: false },
                        tooltip: { callbacks: { label: (c) => `${App.colones(c.raw)} · ${ingresos[c.dataIndex].entradas} entradas` } }
                    },
                    scales: { x: { beginAtZero: true, ticks: { callback: (v) => App.colones(v) } } }
                }
            });
        },

        pintarBajoAforo(eventos) {
            if (eventos.length === 0) {
                $('#tablaBajoAforo').html('<p class="text-muted mb-0"><i class="bi bi-emoji-smile"></i> Ningún evento está próximo a agotarse.</p>');
                return;
            }

            $('#tablaBajoAforo').html(`
                <div class="table-responsive"><table class="table align-middle mb-0">
                    <thead><tr><th>Código</th><th>Evento</th><th>Fecha</th><th>Disponibles</th><th style="width:30%">Ocupación</th></tr></thead>
                    <tbody>${eventos.map(e => `
                        <tr>
                            <td><span class="badge text-bg-light">${App.escapar(e.codigo)}</span></td>
                            <td><a href="/Home/Detalle/${e.id}" class="fw-semibold text-decoration-none">${App.escapar(e.nombre)}</a></td>
                            <td>${App.fechaHora(e.fechaEvento)}</td>
                            <td><span class="badge bg-warning text-dark">${e.entradasDisponibles} de ${e.aforo}</span></td>
                            <td><div class="ocupacion"><div style="width:${100 - e.porcentajeDisponible}%"></div></div>
                                <div class="ocupacion-texto"><span>${100 - e.porcentajeDisponible}% vendido</span></div></td>
                        </tr>`).join('')}</tbody>
                </table></div>`);
        }
    };

    $(() => Dashboard.init());
})();
