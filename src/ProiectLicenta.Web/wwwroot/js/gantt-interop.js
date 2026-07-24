// Interop pentru libraria Frappe Gantt (MIT, vendorizată local în lib/frappe-gantt),
// folosită pe pagina Gantt pentru drag (mutare) și resize (durată) direct pe bare.
// Instanțele sunt ținute într-un dicționar keyed pe elementId, ca la dashboardInterop,
// ca să putem re-desena (refresh) fără să recreăm complet obiectul Gantt la fiecare
// modificare de dată.
window.ganttInterop = (function () {
    const instances = {};

    function toIsoDate(date) {
        const pad = (n) => String(n).padStart(2, '0');
        return `${date.getFullYear()}-${pad(date.getMonth() + 1)}-${pad(date.getDate())}`;
    }

    // "el" e un ElementReference (Blazor ni-l dă ca element DOM real, nu un id de căutat
    // cu getElementById) — după navigare "enhanced" (Blazor intercepteaza click-urile pe
    // <a> și randează noua pagină fără reload complet), OnAfterRenderAsync poate rula
    // înainte ca DOM-ul să fie complet aplicat, deci un getElementById(id) găsea uneori
    // null exact în acel moment și ieșea tăcut, fără eroare. Element-referința elimină
    // cursa asta, fiindcă Blazor rezolvă nodul direct, nu prin căutare ulterioară.
    // "key" identifică instanța în dicționarul de mai jos (pt. refresh/dispose ulterior).
    // readOnly = true pentru Viewer (fără drag/resize, doar vizualizare + popup click).
    // Frappe declanșează "date_change" o dată la fiecare graniță de zi traversată în
    // timpul unui singur drag, nu o singură dată la final — fără debounce, fiecare
    // declanșare trimitea imediat un apel server, iar mai multe apeluri suprapuse pe
    // același DbContext (scoped per circuit) produceau "a second operation was started
    // on this context instance...". Așteptăm ca mutarea să se oprească (~400ms fără o
    // nouă declanșare) înainte să trimitem starea finală.
    const debounceMs = 400;
    const pendingTimers = {};

    function init(el, key, tasks, readOnly, dotNetRef) {
        if (!el) {
            return;
        }

        const gantt = new Gantt(el, tasks, {
            view_mode: 'Day',
            view_mode_select: true,
            language: 'ro',
            readonly: readOnly,
            // Progresul se schimbă din formularul de editare task, nu prin drag pe bară.
            readonly_progress: true,
            on_date_change: function (task, start, end) {
                clearTimeout(pendingTimers[task.id]);
                pendingTimers[task.id] = setTimeout(() => {
                    delete pendingTimers[task.id];
                    dotNetRef.invokeMethodAsync('OnDateChangeAsync', task.id, toIsoDate(start), toIsoDate(end));
                }, debounceMs);
            }
        });

        instances[key] = gantt;
    }

    // Re-desenează cu lista actualizată de taskuri (după persistare + recalcul avertizări
    // de dependență), fără să distrugem/recreăm instanța Gantt.
    function refresh(key, tasks) {
        const gantt = instances[key];
        if (gantt) {
            gantt.refresh(tasks);
        }
    }

    function dispose(key) {
        delete instances[key];
    }

    return { init, refresh, dispose };
})();
