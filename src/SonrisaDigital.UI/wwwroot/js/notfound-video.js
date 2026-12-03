/* ============================================================================
   REPRODUCCION DEL VIDEO DEL 404

   ¿Por que existe este archivo?
     El atributo autoplay no es garantia: algunos navegadores lo retrasan si la
     pestana no esta visible, si el equipo esta en ahorro de energia o si la
     politica de reproduccion automatica es estricta. En esos casos el usuario
     veia solo la imagen fija de respaldo.

   ¿Que hace?
     Pide reproducir el video del 404 al cargar, al volver a la pestana, al
     recuperar el foco y en el primer gesto del usuario. Nunca fuerza nada si
     el sistema pidio "reducir movimiento": en ese caso se respeta la imagen
     fija que define el CSS.
   ============================================================================ */
(() => {
    const SELECTOR = 'video.notfound-video';

    function prefiereMenosMovimiento() {
        return window.matchMedia('(prefers-reduced-motion: reduce)').matches;
    }

    function reproducir(video) {
        if (prefiereMenosMovimiento()) {
            return;
        }

        // El silencio es obligatorio para que el navegador permita el autoplay.
        video.muted = true;
        video.defaultMuted = true;

        if (video.paused) {
            const intento = video.play();
            if (intento && typeof intento.catch === 'function') {
                // Un fallo de autoplay no es un error de la pagina: queda la imagen fija.
                intento.catch(() => {});
            }
        }
    }

    function reproducirTodos() {
        document.querySelectorAll(SELECTOR).forEach(reproducir);
    }

    if (document.readyState === 'loading') {
        document.addEventListener('DOMContentLoaded', reproducirTodos);
    } else {
        reproducirTodos();
    }

    // Al volver a la pestana o a la ventana, el navegador puede haber pausado
    // o ni siquiera cargado el video.
    document.addEventListener('visibilitychange', () => {
        if (!document.hidden) {
            reproducirTodos();
        }
    });
    window.addEventListener('focus', reproducirTodos);

    // Los navegadores mas estrictos solo permiten reproducir despues de una
    // interaccion. Se intenta de nuevo en el primer gesto, sin molestar.
    ['pointerdown', 'keydown', 'touchstart'].forEach((evento) => {
        window.addEventListener(evento, reproducirTodos, { passive: true });
    });
})();
