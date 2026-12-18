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

    /* Gallery carousel ----------------------------------------------------- */
    $$("[data-carousel]").forEach((root) => {
        const viewport = $("[data-carousel-viewport]", root);
        const slides = $$("[data-carousel-slide]", root);
        const prev = $("[data-carousel-prev]", root);
        const next = $("[data-carousel-next]", root);
        const dots = $$("[data-carousel-dot]", root);
        const current = $("[data-carousel-current]", root);
        if (!viewport || slides.length < 2) return;

        const reduced = window.matchMedia("(prefers-reduced-motion: reduce)");
        let index = 0;
        let lockUntil = 0;

        const setIndex = (i) => {
            index = Math.max(0, Math.min(slides.length - 1, i));
            dots.forEach((dot, n) => {
                if (n === index) dot.setAttribute("aria-current", "true");
                else dot.removeAttribute("aria-current");
            });
            if (current) current.textContent = String(index + 1);
            if (prev) prev.disabled = index === 0;
            if (next) next.disabled = index === slides.length - 1;
        };

        const goTo = (i, smooth = true) => {
            const target = Math.max(0, Math.min(slides.length - 1, i));
            const animate = smooth && !reduced.matches;
            if (animate) {
                lockUntil = performance.now() + 700;
                viewport.scrollTo({ left: slides[target].offsetLeft, behavior: "smooth" });
            } else {
                viewport.scrollTo({ left: slides[target].offsetLeft, behavior: "instant" });
            }
            setIndex(target);
        };

        let frame = 0;
        viewport.addEventListener("scroll", () => {
            if (frame) return;
            frame = requestAnimationFrame(() => {
                frame = 0;
                if (performance.now() < lockUntil) return;
                let best = 0;
                let bestDistance = Infinity;
                slides.forEach((slide, n) => {
                    const distance = Math.abs(slide.offsetLeft - viewport.scrollLeft);
                    if (distance < bestDistance) {
                        bestDistance = distance;
                        best = n;
                    }
                });
                setIndex(best);
            });
        }, { passive: true });

        if (prev) prev.addEventListener("click", () => goTo(index - 1));
        if (next) next.addEventListener("click", () => goTo(index + 1));
        dots.forEach((dot, n) => dot.addEventListener("click", () => goTo(n)));

        viewport.addEventListener("keydown", (event) => {
            if (event.key === "ArrowLeft") {
                event.preventDefault();
                goTo(index - 1);
            } else if (event.key === "ArrowRight") {
                event.preventDefault();
                goTo(index + 1);
            } else if (event.key === "Home") {
                event.preventDefault();
                goTo(0);
            } else if (event.key === "End") {
                event.preventDefault();
                goTo(slides.length - 1);
            }
        });

        let resizeTimer = 0;
        window.addEventListener("resize", () => {
            window.clearTimeout(resizeTimer);
            resizeTimer = window.setTimeout(() => goTo(index, false), 150);
        });

        setIndex(0);
    });

    /* Lightbox ------------------------------------------------------------ */
    const lightboxTriggers = $$("[data-lightbox]");
    if (lightboxTriggers.length) {
        let overlay = null;
        let returnFocus = null;
        let items = [];
        let position = 0;
        let parts = null;

        const icon = (name) => `<svg class="icon" aria-hidden="true" focusable="false"><use href="/icons/sprite.svg#${name}"></use></svg>`;

        const close = () => {
            if (!overlay) return;
            overlay.remove();
            overlay = null;
            parts = null;
            document.removeEventListener("keydown", onKeydown);
            if (returnFocus && document.contains(returnFocus)) returnFocus.focus();
            returnFocus = null;
        };

        const render = () => {
            const entry = items[position];
            if (!entry || !parts) return;
            parts.image.src = entry.src;
            parts.image.alt = entry.alt;
            const multiple = items.length > 1;
            overlay.setAttribute("aria-label", multiple
                ? `Image ${position + 1} of ${items.length}: ${entry.alt}`
                : `Image: ${entry.alt}`);
            parts.count.textContent = multiple ? `${position + 1} / ${items.length}` : "";
            if (entry.caption) {
                parts.caption.textContent = entry.caption;
                parts.caption.hidden = false;
            } else {
                parts.caption.textContent = "";
                parts.caption.hidden = true;
            }
            parts.prev.hidden = !multiple;
            parts.next.hidden = !multiple;
            parts.prev.disabled = position === 0;
            parts.next.disabled = position === items.length - 1;
        };

        const step = (delta) => {
            const target = position + delta;
            if (target < 0 || target >= items.length) return;
            position = target;
            render();
        };

        const onKeydown = (event) => {
            if (!overlay) return;
            if (event.key === "Escape") {
                event.preventDefault();
                close();
            } else if (event.key === "ArrowLeft") {
                event.preventDefault();
                step(-1);
            } else if (event.key === "ArrowRight") {
                event.preventDefault();
                step(1);
            } else if (event.key === "Tab") {
                const focusable = $$("button:not([hidden]):not(:disabled)", overlay);
                if (!focusable.length) return;
                const first = focusable[0];
                const last = focusable[focusable.length - 1];
                if (event.shiftKey && document.activeElement === first) {
                    event.preventDefault();
                    last.focus();
                } else if (!event.shiftKey && document.activeElement === last) {
                    event.preventDefault();
                    first.focus();
                }
            }
        };

        const open = (item) => {
            returnFocus = document.activeElement;
            const scope = item.closest("[data-gallery]");
            const triggers = scope ? $$("[data-lightbox]", scope) : [item];
            items = triggers.map((el) => {
                const img = el.querySelector("img");
                return {
                    el,
                    src: img ? (img.currentSrc || img.src) : "",
                    alt: img?.alt || "Gallery image",
                    caption: (el.closest("[data-carousel-slide]")?.querySelector(".gallery-slide__caption")
                        ?? el.querySelector(".gallery-item__caption, .gallery-slide__caption"))?.textContent?.trim() || ""
                };
            }).filter((entry) => entry.src);
            position = Math.max(0, items.findIndex((entry) => entry.el === item));
            if (!items.length) return;

            overlay = document.createElement("div");
            overlay.className = "modal is-open lightbox";
            overlay.setAttribute("role", "dialog");
            overlay.setAttribute("aria-modal", "true");

            const panel = document.createElement("div");
            panel.className = "lightbox__panel";

            const bar = document.createElement("div");
            bar.className = "lightbox__bar";

            const count = document.createElement("span");
            count.className = "lightbox__count";

            const closeBtn = document.createElement("button");
            closeBtn.type = "button";
            closeBtn.className = "modal-close";
            closeBtn.setAttribute("aria-label", "Close image");
            closeBtn.innerHTML = icon("x");
            closeBtn.addEventListener("click", close);
            bar.append(count, closeBtn);

            const stage = document.createElement("div");
            stage.className = "lightbox__stage";

            const prev = document.createElement("button");
            prev.type = "button";
            prev.className = "lightbox__nav lightbox__nav--prev";
            prev.setAttribute("aria-label", "Previous image");
            prev.innerHTML = icon("chevron-left");
            prev.addEventListener("click", () => step(-1));

            const next = document.createElement("button");
            next.type = "button";
            next.className = "lightbox__nav lightbox__nav--next";
            next.setAttribute("aria-label", "Next image");
            next.innerHTML = icon("chevron-right");
            next.addEventListener("click", () => step(1));

            const image = document.createElement("img");
            image.className = "lightbox-image";
            image.decoding = "async";

            const caption = document.createElement("p");
            caption.className = "lightbox-caption";

            stage.append(prev, image, next);
            panel.append(bar, stage, caption);
            overlay.appendChild(panel);
            overlay.addEventListener("click", (event) => {
                if (event.target === overlay) close();
            });

            parts = { image, caption, count, prev, next };
            render();
            document.addEventListener("keydown", onKeydown);
            document.body.appendChild(overlay);
            closeBtn.focus();
        };

        lightboxTriggers.forEach((item) => {
            const trigger = () => {
                if (item.querySelector("img")) open(item);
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
