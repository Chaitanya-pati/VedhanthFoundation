/* Public site behaviour: navigation, modals, multi-step forms, lightbox. */
(function () {
    "use strict";

    const $ = (sel, root = document) => root.querySelector(sel);
    const $$ = (sel, root = document) => Array.from(root.querySelectorAll(sel));

    /* Sticky header state ------------------------------------------------- */
    const header = $(".site-header");
    if (header) {
        const onScroll = () => header.classList.toggle("is-stuck", window.scrollY > 8);
        onScroll();
        window.addEventListener("scroll", onScroll, { passive: true });
    }

    /* Mobile navigation --------------------------------------------------- */
    const navToggle = $(".nav-toggle");
    const mobileNav = $(".mobile-nav");
    if (navToggle && mobileNav) {
        navToggle.addEventListener("click", () => {
            const open = mobileNav.classList.toggle("is-open");
            navToggle.setAttribute("aria-expanded", String(open));
            mobileNav.setAttribute("aria-hidden", String(!open));
            mobileNav.inert = !open;
        });
    }

    /* Admin sidebar ------------------------------------------------------- */
    const adminShell = $("[data-admin-shell]");
    const adminToggle = $(".admin-nav-toggle");
    const adminSidebar = $(".admin-sidebar");
    const adminBackdrop = $("[data-admin-backdrop]");
    const adminCollapse = $("[data-admin-collapse]");
    const collapseKey = "vjf-admin-sidebar";

    if (adminShell && adminToggle && adminSidebar) {
        const isMobile = () => window.matchMedia("(max-width: 960px)").matches;

        const setDrawer = (open) => {
            adminSidebar.classList.toggle("is-open", open);
            adminToggle.setAttribute("aria-expanded", String(open));
            if (adminBackdrop) {
                adminBackdrop.classList.toggle("is-open", open);
                adminBackdrop.hidden = !open;
            }
            document.body.style.overflow = open ? "hidden" : "";
        };

        adminToggle.addEventListener("click", () => setDrawer(!adminSidebar.classList.contains("is-open")));
        if (adminBackdrop) adminBackdrop.addEventListener("click", () => setDrawer(false));
        adminSidebar.querySelectorAll("a").forEach((link) => {
            link.addEventListener("click", () => {
                if (isMobile()) setDrawer(false);
            });
        });
        document.addEventListener("keydown", (event) => {
            if (event.key === "Escape" && adminSidebar.classList.contains("is-open")) {
                setDrawer(false);
                adminToggle.focus();
            }
        });

        if (adminCollapse) {
            const applyCollapsed = (collapsed) => {
                adminShell.classList.toggle("is-collapsed", collapsed);
                adminCollapse.setAttribute("aria-expanded", String(!collapsed));
                adminCollapse.setAttribute("aria-label", collapsed ? "Expand sidebar" : "Collapse sidebar");
                adminCollapse.title = collapsed ? "Expand sidebar" : "Collapse sidebar";
            };
            let saved = false;
            try { saved = window.localStorage.getItem(collapseKey) === "1"; } catch (e) { saved = false; }
            applyCollapsed(saved);
            adminCollapse.addEventListener("click", () => {
                const next = !adminShell.classList.contains("is-collapsed");
                applyCollapsed(next);
                try { window.localStorage.setItem(collapseKey, next ? "1" : "0"); } catch (e) { /* storage unavailable */ }
            });
        }
    }

    /* Modal dialog -------------------------------------------------------- */
    const modalTriggers = $$("[data-modal-open]");
    const modals = $$("[data-modal]");

    const closeModal = (modal) => {
        modal.classList.remove("is-open");
        modal.setAttribute("aria-hidden", "true");
        const backdrop = $(".modal-backdrop");
        if (backdrop) backdrop.classList.remove("is-open");
        document.body.style.overflow = "";
        const focusTarget = modal.dataset.returnFocus;
        if (focusTarget) {
            const el = document.getElementById(focusTarget);
            if (el) el.focus();
        }
    };

    const openModal = (id, trigger) => {
        const modal = document.getElementById(id);
        if (!modal) return;
        modal.classList.add("is-open");
        modal.setAttribute("aria-hidden", "false");
        if (trigger && trigger.id) modal.dataset.returnFocus = trigger.id;
        const backdrop = $(".modal-backdrop");
        if (backdrop) backdrop.classList.add("is-open");
        document.body.style.overflow = "hidden";
        const focusable = modal.querySelector("[data-autofocus], input, button, select, textarea, a[href]");
        if (focusable) setTimeout(() => focusable.focus(), 120);
    };

    modalTriggers.forEach((trigger) => {
        trigger.addEventListener("click", (event) => {
            event.preventDefault();
            openModal(trigger.dataset.modalOpen, trigger);
        });
    });

    $$("[data-modal-close]").forEach((btn) => {
        btn.addEventListener("click", () => {
            const modal = btn.closest("[data-modal]");
            if (modal) closeModal(modal);
            const backdrop = btn.closest("[data-modal-backdrop]");
            if (backdrop) {
                const open = $("[data-modal].is-open");
                if (open) closeModal(open);
            }
        });
    });

    /* Volunteer registration: one form, moved into the dialog on demand ---- */
    const volunteerOpen = $("#volunteer-open");
    const volunteerHost = $("#volunteer-form-host");
    const volunteerDialog = $("#volunteer-dialog");
    if (volunteerOpen && volunteerHost && volunteerDialog) {
        const host = $("[data-modal-host]", volunteerDialog);
        const home = document.createComment("volunteer-form-home");
        volunteerHost.parentNode.insertBefore(home, volunteerHost);
        const moveIn = () => host && host.appendChild(volunteerHost);
        const moveOut = () => home.parentNode.insertBefore(volunteerHost, home);
        volunteerOpen.addEventListener("click", moveIn);
        $$("[data-modal-close]", volunteerDialog).forEach((btn) => btn.addEventListener("click", moveOut));
        document.addEventListener("keydown", (event) => {
            if (event.key === "Escape" && volunteerDialog.classList.contains("is-open")) moveOut();
        });
    }

    document.addEventListener("keydown", (event) => {
        if (event.key !== "Escape") return;
        const open = $("[data-modal].is-open");
        if (open) closeModal(open);
    });

    /* Multi-step forms ---------------------------------------------------- */
    $$("[data-stepper-form]").forEach((form) => {
        const steps = $$(".form-step", form);
        const dots = $$(".stepper li", form.closest("form") || document);
        let index = 0;

        const render = () => {
            steps.forEach((step, i) => step.classList.toggle("is-active", i === index));
            dots.forEach((dot, i) => {
                dot.classList.toggle("is-active", i === index);
                dot.classList.toggle("is-done", i < index);
                dot.setAttribute("aria-current", i === index ? "step" : "false");
            });
            const back = form.querySelector("[data-step-back]");
            const next = form.querySelector("[data-step-next]");
            const submit = form.querySelector("[data-step-submit]");
            if (back) back.hidden = index === 0;
            if (next) next.hidden = index === steps.length - 1;
            if (submit) submit.hidden = index !== steps.length - 1;
        };

        form.addEventListener("click", (event) => {
            const next = event.target.closest("[data-step-next]");
            const back = event.target.closest("[data-step-back]");
            if (next) {
                if (!validateStep(steps[index])) return;
                index = Math.min(index + 1, steps.length - 1);
                render();
                focusStep();
            }
            if (back) {
                index = Math.max(index - 1, 0);
                render();
                focusStep();
            }
        });

        function focusStep() {
            const active = steps[index];
            if (!active) return;
            active.setAttribute("tabindex", "-1");
            active.focus({ preventScroll: true });
            active.scrollIntoView({ block: "nearest" });
        }

        form.addEventListener("submit", (event) => {
            if (!validateStep(steps[index])) {
                event.preventDefault();
                return;
            }
            const submit = form.querySelector("[data-step-submit]");
            if (submit) {
                submit.disabled = true;
                submit.textContent = submit.dataset.loadingLabel || "Submitting…";
            }
        });

        render();
    });

    function validateStep(step) {
        if (!step) return true;
        const fields = $$("input, select, textarea", step).filter((f) => f.required || f.dataset.required);
        let valid = true;
        fields.forEach((field) => {
            const errorEl = field.closest(".field")?.querySelector(".field-error");
            const value = field.type === "checkbox" ? field.checked : field.value.trim();
            const ok = field.type === "checkbox" ? value : value.length > 0;
            field.setAttribute("aria-invalid", String(!ok));
            if (errorEl) {
                if (!errorEl.id) errorEl.id = (field.id || field.name || "field") + "-error";
                field.setAttribute("aria-describedby", errorEl.id);
                errorEl.textContent = ok ? "" : field.dataset.error || "This field is required.";
            }
            if (!ok) valid = false;
        });
        if (!valid) {
            const firstInvalid = step.querySelector('[aria-invalid="true"]');
            if (firstInvalid) firstInvalid.focus();
        }
        return valid;
    }

    /* Amount chips -------------------------------------------------------- */
    $$("[data-amount]").forEach((chip) => {
        chip.addEventListener("click", () => {
            const input = document.querySelector('input[name="Amount"]');
            if (input) {
                input.value = chip.dataset.amount;
                input.dispatchEvent(new Event("input", { bubbles: true }));
            }
        });
    });

    /* Print views --------------------------------------------------------- */
    if (document.body.dataset.autoprint === "true" && window.top === window.self) {
        window.addEventListener("load", () => window.print());
    }

    /* Copy-to-clipboard fields -------------------------------------------- */
    $$("[data-copy]").forEach((btn) => {
        btn.addEventListener("click", async () => {
            const target = document.querySelector(btn.dataset.copy);
            if (!target) return;
            const value = target.dataset.value || target.textContent.trim();
            try {
                await navigator.clipboard.writeText(value);
                toast("Copied to clipboard");
            } catch {
                toast("Copy is unavailable in this browser");
            }
        });
    });

    /* Toast --------------------------------------------------------------- */
    function toast(message) {
        let stack = $(".toast-stack");
        if (!stack) {
            stack = document.createElement("div");
            stack.className = "toast-stack";
            stack.setAttribute("role", "status");
            stack.setAttribute("aria-live", "polite");
            document.body.appendChild(stack);
        }
        const el = document.createElement("div");
        el.className = "toast";
        el.textContent = message;
        stack.appendChild(el);
        setTimeout(() => el.remove(), 4000);
    }

    window.vjfToast = toast;

    /* Lightbox ------------------------------------------------------------ */
    const gallery = $$("[data-lightbox]");
    if (gallery.length) {
        let overlay = null;
        let returnFocus = null;

        const close = () => {
            if (!overlay) return;
            overlay.remove();
            overlay = null;
            document.removeEventListener("keydown", onKeydown);
            if (returnFocus && document.contains(returnFocus)) returnFocus.focus();
            returnFocus = null;
        };

        const onKeydown = (event) => {
            if (!overlay) return;
            if (event.key === "Escape") {
                event.preventDefault();
                close();
            } else if (event.key === "Tab") {
                const button = overlay.querySelector(".modal-close");
                if (button) {
                    event.preventDefault();
                    button.focus();
                }
            }
        };

        const open = (src, alt) => {
            returnFocus = document.activeElement;
            overlay = document.createElement("div");
            overlay.className = "modal is-open";
            overlay.setAttribute("role", "dialog");
            overlay.setAttribute("aria-modal", "true");
            overlay.setAttribute("aria-label", alt ? `Image: ${alt}` : "Gallery image");

            const panel = document.createElement("div");
            panel.className = "modal__panel";
            panel.style.cssText = "width:min(1100px,100%);background:transparent;box-shadow:none;";

            const bar = document.createElement("div");
            bar.style.cssText = "display:flex;justify-content:flex-end;margin-bottom:.75rem;";

            const button = document.createElement("button");
            button.type = "button";
            button.className = "modal-close";
            button.setAttribute("aria-label", "Close image");
            button.textContent = "\u00D7";
            button.addEventListener("click", close);

            const image = document.createElement("img");
            image.src = src;
            image.alt = alt || "Gallery image";
            image.style.cssText = "width:100%;border-radius:14px;box-shadow:0 32px 80px rgba(14,42,34,.4);";

            bar.appendChild(button);
            panel.append(bar, image);
            overlay.appendChild(panel);
            overlay.addEventListener("click", (event) => {
                if (event.target === overlay) close();
            });

            document.addEventListener("keydown", onKeydown);
            document.body.appendChild(overlay);
            button.focus();
        };

        gallery.forEach((item) => {
            const trigger = () => {
                const img = item.querySelector("img");
                if (img) open(img.src, img.alt);
            };
            item.addEventListener("click", (event) => {
                event.preventDefault();
                trigger();
            });
            item.addEventListener("keydown", (event) => {
                if (event.key === "Enter" || event.key === " ") {
                    event.preventDefault();
                    trigger();
                }
            });
        });
    }

    /* Confirmation dialogs ------------------------------------------------- */
    $$("[data-confirm]").forEach((el) => {
        el.addEventListener("click", (event) => {
            if (!window.confirm(el.dataset.confirm)) {
                event.preventDefault();
                event.stopImmediatePropagation();
            }
        });
    });

    /* Image upload preview (admin forms) ---------------------------------- */
    $$("input[type='file'][data-image-preview]").forEach((input) => {
        input.addEventListener("change", () => {
            const preview = $(input.dataset.imagePreview);
            if (!preview) return;
            const file = input.files && input.files[0];
            if (!file) return;
            if (preview.dataset.objectUrl) URL.revokeObjectURL(preview.dataset.objectUrl);
            const url = URL.createObjectURL(file);
            preview.dataset.objectUrl = url;
            preview.src = url;
            preview.hidden = false;
        });
    });

    /* CMS ordering: move a row up/down, renumber and save ------------------ */
    $$("[data-cms-move]").forEach((btn) => {
        btn.addEventListener("click", () => {
            const form = btn.closest("form");
            const row = btn.closest("tr[data-cms-row]");
            if (!form || !row) return;
            const rows = Array.from(form.querySelectorAll("tr[data-cms-row]"));
            const index = rows.indexOf(row);
            const target = rows[index + (btn.dataset.cmsMove === "up" ? -1 : 1)];
            if (!target) return;
            if (btn.dataset.cmsMove === "up") row.parentNode.insertBefore(row, target);
            else row.parentNode.insertBefore(target, row);
            Array.from(form.querySelectorAll("tr[data-cms-row]")).forEach((r, i) => {
                const input = r.querySelector("input[data-cms-order]");
                if (input) input.value = i + 1;
                const up = r.querySelector('[data-cms-move="up"]');
                const down = r.querySelector('[data-cms-move="down"]');
                if (up) up.disabled = i === 0;
                if (down) down.disabled = i === rows.length - 1;
            });
            form.submit();
        });
    });

    /* CMS toggle label text follows the checkbox state -------------------- */
    $$(".cms-toggle input[type='checkbox']").forEach((box) => {
        box.addEventListener("change", () => {
            const label = box.closest(".cms-toggle")?.querySelector("span");
            if (label) label.textContent = box.checked ? "Shown" : "Hidden";
        });
    });
})();
