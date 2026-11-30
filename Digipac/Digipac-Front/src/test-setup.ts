// Se carga antes de cada archivo de pruebas (angular.json › test › setupFiles).
// Las suites que renderizan catálogos o tableros completos en jsdom tardan 5–6 s cuando la máquina está cargada
// (CI o compilaciones en paralelo): con el límite por omisión de 5 s fallaban de forma intermitente.
vi.setConfig({ testTimeout: 20_000 });
