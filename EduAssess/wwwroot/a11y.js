/* ==========================================================================
   NOVO — acessibilidade (WCAG 2.1 AA). Pequenos enriquecimentos que valem para o site todo, sem mexer página por página:
   1) "Pular para o conteúdo" (2.4.1)         2) janelas (modais): foco preso, Esc fecha, foco volta (2.1.2 / 2.4.3)
   3) aria-current="page" no menu (1.3.1)     4) erros de formulário anunciados e ligados ao campo (3.3.1 / 4.1.3)
   5) <th> de cabeçalho com scope="col" (1.3.1)
   O Blazor redesenha a tela o tempo todo, então (3), (4) e (5) rodam por um MutationObserver.
   ========================================================================== */
(() => {
    // ── 1) Pular para o conteúdo ──
    document.addEventListener("click", (e) => {
        const link = e.target.closest?.("a.skip-link");
        if (!link) return;
        e.preventDefault();   // sem isso, href="#conteudo" + <base href="/"> levaria à página inicial
        const main = document.getElementById("conteudo");
        if (main) { main.focus(); main.scrollIntoView(); }
    });

    // ── 2) Janelas (role="dialog") ──
    let opener = null;
    let dialogEl = null;
    const focusable = (root) => [...root.querySelectorAll(
        'a[href], button:not([disabled]), input:not([disabled]):not([type="hidden"]), select:not([disabled]), textarea:not([disabled]), [tabindex]:not([tabindex="-1"])')]
        .filter((el) => el.offsetParent !== null);

    function onKeydown(e) {
        if (!dialogEl) return;
        if (e.key === "Escape") {
            const close = dialogEl.querySelector(".modal-x");
            if (close) { e.preventDefault(); close.click(); }
            return;
        }
        if (e.key !== "Tab") return;
        const items = focusable(dialogEl);
        if (items.length === 0) { e.preventDefault(); dialogEl.focus(); return; }
        const first = items[0], last = items[items.length - 1];
        if (e.shiftKey && (document.activeElement === first || document.activeElement === dialogEl)) { e.preventDefault(); last.focus(); }
        else if (!e.shiftKey && document.activeElement === last) { e.preventDefault(); first.focus(); }
    }

    window.eduAssessA11y = {
        openDialog(el) {
            opener = document.activeElement;
            dialogEl = el;
            document.addEventListener("keydown", onKeydown, true);
            // foco no primeiro campo/botão útil; se não houver, na própria janela
            const target = el.querySelector("[autofocus]") || focusable(el).find((x) => !x.classList.contains("modal-x")) || el;
            target.focus();
        },
        closeDialog() {
            document.removeEventListener("keydown", onKeydown, true);
            dialogEl = null;
            if (opener && document.contains(opener)) opener.focus();
            opener = null;
        }
    };

    // ── 3, 4, 5) Ajustes que acompanham o redesenho do Blazor ──
    function enhance() {
        document.querySelectorAll(".nav-link.active").forEach((a) => a.setAttribute("aria-current", "page"));
        document.querySelectorAll(".nav-link:not(.active)[aria-current]").forEach((a) => a.removeAttribute("aria-current"));

        document.querySelectorAll(".validation-message").forEach((m) => {
            if (!m.hasAttribute("role")) m.setAttribute("role", "alert");
            if (!m.id) m.id = "err-" + Math.random().toString(36).slice(2, 9);
            const field = m.closest(".field")?.querySelector("input, select, textarea");
            if (field) {
                field.setAttribute("aria-invalid", "true");
                const ids = new Set((field.getAttribute("aria-describedby") || "").split(" ").filter(Boolean));
                ids.add(m.id);
                field.setAttribute("aria-describedby", [...ids].join(" "));
            }
        });
        document.querySelectorAll("input.valid[aria-invalid], select.valid[aria-invalid], textarea.valid[aria-invalid]")
            .forEach((f) => f.removeAttribute("aria-invalid"));

        document.querySelectorAll("thead th:not([scope])").forEach((th) => th.setAttribute("scope", "col"));
    }

    let scheduled = false;
    new MutationObserver(() => {
        if (scheduled) return;
        scheduled = true;
        requestAnimationFrame(() => { scheduled = false; enhance(); });
    }).observe(document.documentElement, { childList: true, subtree: true });
    document.addEventListener("DOMContentLoaded", enhance);
})();
