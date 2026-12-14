/* Dashboard charts. The same figures are always present as a table in the markup,
   so a missing library or an old browser leaves a readable dashboard behind. */
(function () {
    'use strict';

    var cards = document.querySelectorAll('[data-chart-card]');
    if (!cards.length) return;

    if (!window.Chart) {
        document.documentElement.classList.add('no-charts');
        return;
    }

    var palette = ['#1F5B47', '#C49B59', '#7C9A74', '#A8653F', '#5B7C8D', '#8C6D9B', '#B08A3E'];
    var reducedMotion = window.matchMedia && window.matchMedia('(prefers-reduced-motion: reduce)').matches;
    var inr = new Intl.NumberFormat('en-IN', { maximumFractionDigits: 0 });

    function formatValue(value, format) {
        if (value === null || value === undefined) return '—';
        return format === 'currency' ? 'INR ' + inr.format(value) : inr.format(value);
    }

    function parse(card) {
        var source = card.querySelector('.chart-data');
        if (!source) return null;
        try {
            return JSON.parse(source.textContent);
        } catch (error) {
            return null;
        }
    }

    Array.prototype.forEach.call(cards, function (card) {
        var canvas = card.querySelector('canvas[data-chart]');
        var points = parse(card);
        if (!canvas || !points || !points.length) return;

        var kind = canvas.dataset.kind || 'line';
        var format = canvas.dataset.format || 'number';
        var seriesLabel = canvas.dataset.seriesLabel || 'Value';
        var comparisonLabel = canvas.dataset.comparisonLabel;
        var labels = points.map(function (point) { return point.label; });
        var values = points.map(function (point) { return point.value; });
        var comparisons = points.map(function (point) { return point.secondary; });
        var hasComparison = comparisonLabel && comparisons.some(function (value) { return value !== null && value !== undefined; });

        var datasets = [{
            label: seriesLabel,
            data: values,
            borderColor: palette[0],
            backgroundColor: kind === 'line' ? 'rgba(31, 91, 71, 0.14)' : palette.slice(0, points.length),
            borderWidth: kind === 'line' ? 2 : 0,
            fill: kind === 'line',
            tension: 0.32,
            pointRadius: kind === 'line' ? (points.length > 12 ? 0 : 3) : 0,
            pointHitRadius: 12,
            borderRadius: kind === 'bar' ? 4 : 0
        }];

        if (hasComparison) {
            datasets.push({
                label: comparisonLabel,
                data: comparisons,
                backgroundColor: 'rgba(196, 155, 89, 0.55)',
                borderColor: '#C49B59',
                borderWidth: 0,
                borderRadius: 4
            });
        }

        var options = {
            responsive: true,
            maintainAspectRatio: false,
            animation: reducedMotion ? false : { duration: 450 },
            interaction: { mode: kind === 'doughnut' ? 'nearest' : 'index', intersect: false },
            plugins: {
                legend: {
                    display: kind === 'doughnut' || hasComparison,
                    position: 'bottom',
                    labels: { boxWidth: 10, boxHeight: 10, padding: 14, font: { size: 11 } }
                },
                tooltip: {
                    callbacks: {
                        label: function (context) {
                            var label = context.dataset.label ? context.dataset.label + ': ' : '';
                            return label + formatValue(context.parsed.y !== undefined ? context.parsed.y : context.parsed, format);
                        }
                    }
                }
            }
        };

        if (kind !== 'doughnut') {
            options.scales = {
                x: {
                    grid: { display: false },
                    ticks: { font: { size: 11 }, color: '#5C5A52', maxRotation: 0, autoSkipPadding: 12 }
                },
                y: {
                    beginAtZero: true,
                    grid: { color: 'rgba(21, 61, 50, 0.08)' },
                    ticks: {
                        font: { size: 11 },
                        color: '#5C5A52',
                        callback: function (value) { return formatValue(value, format); }
                    }
                }
            };
        } else {
            options.cutout = '62%';
        }

        new window.Chart(canvas.getContext('2d'), {
            type: kind === 'doughnut' ? 'doughnut' : kind,
            data: { labels: labels, datasets: datasets },
            options: options
        });
    });
})();
