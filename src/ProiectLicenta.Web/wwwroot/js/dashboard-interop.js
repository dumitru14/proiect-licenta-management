// Interop chemat din componente Blazor (JSInterop) pentru animații care nu au sens
// să fie reimplementate în C# — count-up pe numere și randare grafice ApexCharts.
// Respectă prefers-reduced-motion peste tot: fără el, valorile apar direct, fără animație.
window.dashboardInterop = (function () {
    const chartInstances = {};
    const reducePrefers = () => window.matchMedia('(prefers-reduced-motion: reduce)').matches;

    function countUp(elementId, target, durationMs) {
        const el = document.getElementById(elementId);
        if (!el) {
            return;
        }

        if (reducePrefers()) {
            el.textContent = target;
            return;
        }

        const start = performance.now();
        const from = 0;

        function tick(now) {
            const elapsed = now - start;
            const progress = Math.min(elapsed / durationMs, 1);
            // ease-out-quart — decelerare naturală, fără bounce.
            const eased = 1 - Math.pow(1 - progress, 4);
            const current = Math.round(from + (target - from) * eased);
            el.textContent = current;

            if (progress < 1) {
                requestAnimationFrame(tick);
            } else {
                el.textContent = target;
            }
        }

        requestAnimationFrame(tick);
    }

    // Bară de progres care se "umple" de la 0 la lățimea ei reală (deja setată server-side
    // în stil) — animăm transform: scaleX (compositor-only), nu width, ca să evităm layout
    // thrash. Dublu requestAnimationFrame ca browserul să apuce să picteze scaleX(0) înainte
    // să pornească tranziția CSS spre scaleX(1).
    function animateFill(elementId) {
        const el = document.getElementById(elementId);
        if (!el) {
            return;
        }

        if (reducePrefers()) {
            el.style.transform = 'scaleX(1)';
            return;
        }

        el.style.transform = 'scaleX(0)';
        requestAnimationFrame(() => {
            requestAnimationFrame(() => {
                el.style.transform = 'scaleX(1)';
            });
        });
    }

    function destroyChart(elementId) {
        if (chartInstances[elementId]) {
            chartInstances[elementId].destroy();
            delete chartInstances[elementId];
        }
    }

    // Grafic bar orizontal — folosit pentru "Proiecte după status" / "Taskuri după status".
    function renderStatusBarChart(elementId, categories, values, colors) {
        destroyChart(elementId);
        const el = document.getElementById(elementId);
        if (!el) {
            return;
        }

        const chart = new ApexCharts(el, {
            chart: {
                type: 'bar',
                height: Math.max(160, categories.length * 46),
                background: 'transparent',
                toolbar: { show: false },
                animations: {
                    enabled: !reducePrefers(),
                    easing: 'easeout',
                    speed: 500
                },
                fontFamily: 'inherit'
            },
            theme: { mode: 'dark' },
            series: [{ name: 'Număr', data: values }],
            xaxis: {
                categories: categories,
                labels: {
                    style: { colors: '#8a8f98', fontSize: '12px' },
                    formatter: (val) => Math.round(val)
                },
                tickAmount: Math.min(Math.max(...values), 5),
                axisBorder: { show: false },
                axisTicks: { show: false }
            },
            yaxis: {
                labels: { style: { colors: '#d0d6e0', fontSize: '13px' } }
            },
            grid: {
                borderColor: '#23252a',
                xaxis: { lines: { show: true } },
                yaxis: { lines: { show: false } }
            },
            plotOptions: {
                bar: {
                    horizontal: true,
                    borderRadius: 6,
                    barHeight: '55%',
                    distributed: true
                }
            },
            colors: colors,
            dataLabels: {
                enabled: true,
                style: { colors: ['#f7f8f8'], fontSize: '12px', fontWeight: 600 }
            },
            legend: { show: false },
            tooltip: {
                theme: 'dark',
                y: { formatter: (val) => val + (val === 1 ? ' element' : ' elemente') }
            }
        });

        chart.render();
        chartInstances[elementId] = chart;
    }

    // Grafic radial (gauge) cu gradient — element-vedetă pentru buget planificat vs. cheltuit.
    function renderBudgetRadial(elementId, percent, label) {
        destroyChart(elementId);
        const el = document.getElementById(elementId);
        if (!el) {
            return;
        }

        const overBudget = percent > 100;
        const displayPercent = Math.min(percent, 100);

        const chart = new ApexCharts(el, {
            chart: {
                type: 'radialBar',
                height: 280,
                background: 'transparent',
                animations: {
                    enabled: !reducePrefers(),
                    easing: 'easeout',
                    speed: 700
                },
                dropShadow: {
                    enabled: true,
                    top: 4,
                    left: 0,
                    blur: 12,
                    opacity: 0.35,
                    color: overBudget ? '#e34948' : '#5e6ad2'
                },
                fontFamily: 'inherit'
            },
            theme: { mode: 'dark' },
            series: [displayPercent],
            labels: [label],
            plotOptions: {
                radialBar: {
                    startAngle: -135,
                    endAngle: 135,
                    hollow: { size: '62%', background: 'transparent' },
                    track: { background: '#18191a', strokeWidth: '100%' },
                    dataLabels: {
                        name: { color: '#8a8f98', fontSize: '13px', offsetY: 24 },
                        value: {
                            color: '#f7f8f8',
                            fontSize: '32px',
                            fontWeight: 600,
                            offsetY: -12,
                            formatter: () => Math.round(percent) + '%'
                        }
                    }
                }
            },
            fill: {
                type: 'gradient',
                gradient: {
                    shade: 'dark',
                    type: 'diagonal1',
                    gradientToColors: [overBudget ? '#e34948' : '#828fff'],
                    stops: [0, 100]
                }
            },
            colors: [overBudget ? '#e34948' : '#5e6ad2'],
            stroke: { lineCap: 'round' }
        });

        chart.render();
        chartInstances[elementId] = chart;
    }

    return { countUp, animateFill, renderStatusBarChart, renderBudgetRadial, destroyChart };
})();
