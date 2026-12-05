// Dashboard grafikleri (Chart.js). Her <canvas data-grafik="..." data-veri='{...}'> otomatik çizilir.
(function () {
    if (typeof Chart === 'undefined') return;

    // Genel görünüm: panelin yazı tipi, silik ızgara, koyu tooltip
    Chart.defaults.font.family = "'Plus Jakarta Sans', sans-serif";
    Chart.defaults.font.size = 12;
    Chart.defaults.color = '#64748b';
    Chart.defaults.plugins.legend.display = false;   // açıklamalar HTML'de
    Chart.defaults.plugins.tooltip.backgroundColor = '#0f172a';
    Chart.defaults.plugins.tooltip.padding = 10;
    Chart.defaults.plugins.tooltip.cornerRadius = 8;
    Chart.defaults.plugins.tooltip.titleFont = { weight: '700' };
    Chart.defaults.plugins.tooltip.displayColors = false;

    var izgara = '#f1f5f9';

    function bicim(deger, birim) {
        return Number(deger).toLocaleString('tr-TR', { maximumFractionDigits: 2 }) + (birim ? ' ' + birim : '');
    }

    document.querySelectorAll('canvas[data-grafik]').forEach(function (tuval) {
        var tur = tuval.dataset.grafik;
        var veri = JSON.parse(tuval.dataset.veri);
        var birim = veri.birim || '';
        var ayar = null;

        // ---------- Çizgi (alan dolgulu) ----------
        if (tur === 'cizgi') {
            var ctx = tuval.getContext('2d');
            var yukseklik = tuval.parentElement.clientHeight || 280;
            var dolgu = ctx.createLinearGradient(0, 0, 0, yukseklik);
            dolgu.addColorStop(0, 'rgba(13, 148, 136, 0.22)');
            dolgu.addColorStop(1, 'rgba(13, 148, 136, 0)');

            ayar = {
                type: 'line',
                data: {
                    labels: veri.etiketler,
                    datasets: [{
                        label: veri.seri,
                        data: veri.degerler,
                        borderColor: '#0d9488',
                        backgroundColor: dolgu,
                        fill: true,
                        borderWidth: 2,
                        tension: 0.35,
                        pointRadius: 0,
                        pointHoverRadius: 5,
                        pointHoverBackgroundColor: '#0d9488',
                        pointHoverBorderColor: '#fff',
                        pointHoverBorderWidth: 2
                    }]
                },
                options: {
                    maintainAspectRatio: false,
                    interaction: { mode: 'index', intersect: false },   // fare nerede olursa olsun en yakın günü göster
                    scales: {
                        x: { grid: { display: false }, ticks: { maxTicksLimit: 8, maxRotation: 0 } },
                        y: { beginAtZero: true, grid: { color: izgara }, border: { display: false }, ticks: { precision: 0 } }
                    },
                    plugins: {
                        tooltip: { callbacks: { label: function (c) { return bicim(c.parsed.y, birim) + ' randevu'; } } }
                    }
                }
            };
        }

        // ---------- Sütun / yatay çubuk ----------
        else if (tur === 'sutun' || tur === 'yatay') {
            var yatay = tur === 'yatay';
            ayar = {
                type: 'bar',
                data: {
                    labels: veri.etiketler,
                    datasets: [{
                        label: veri.seri,
                        data: veri.degerler,
                        backgroundColor: veri.renk || '#0d9488',
                        hoverBackgroundColor: veri.hoverRenk || '#0f766e',
                        borderRadius: 4,
                        borderSkipped: 'start',            // sadece uç kısım yuvarlak
                        maxBarThickness: yatay ? 22 : 36
                    }]
                },
                options: {
                    maintainAspectRatio: false,
                    indexAxis: yatay ? 'y' : 'x',
                    scales: yatay
                        ? {
                            x: { beginAtZero: true, grid: { color: izgara }, border: { display: false }, ticks: { precision: 0 } },
                            y: { grid: { display: false }, border: { display: false } }
                        }
                        : {
                            x: { grid: { display: false } },
                            y: {
                                beginAtZero: true, grid: { color: izgara }, border: { display: false },
                                ticks: { callback: function (t) { return bicim(t, birim); } }
                            }
                        },
                    plugins: {
                        tooltip: {
                            callbacks: {
                                label: function (c) {
                                    var d = yatay ? c.parsed.x : c.parsed.y;
                                    return birim ? bicim(d, birim) : bicim(d) + ' randevu';
                                }
                            }
                        }
                    }
                }
            };
        }

        // ---------- Halka / pasta ----------
        else if (tur === 'halka' || tur === 'pasta') {
            ayar = {
                type: tur === 'halka' ? 'doughnut' : 'pie',
                data: {
                    labels: veri.etiketler,
                    datasets: [{
                        data: veri.degerler,
                        backgroundColor: veri.renkler,
                        borderColor: '#fff',          // dilimler arasında ince boşluk
                        borderWidth: 2,
                        hoverOffset: 6
                    }]
                },
                options: {
                    maintainAspectRatio: false,
                    cutout: tur === 'halka' ? '72%' : 0,
                    plugins: {
                        tooltip: {
                            callbacks: {
                                label: function (c) {
                                    var toplam = c.dataset.data.reduce(function (a, b) { return a + b; }, 0);
                                    var yuzde = toplam ? Math.round(c.parsed / toplam * 100) : 0;
                                    return ' ' + bicim(c.parsed, birim) + ' (%' + yuzde + ')';
                                }
                            }
                        }
                    }
                }
            };
        }

        if (ayar) new Chart(tuval, ayar);
    });
})();