/* Admin workspace behaviour: collapsible nav groups and guided record forms. */
(function () {
    "use strict";

    const $ = (sel, root = document) => root.querySelector(sel);
    const $$ = (sel, root = document) => Array.from(root.querySelectorAll(sel));

    /* Collapsible sidebar groups ------------------------------------------ */
    const navKey = "vjf-admin-nav-groups";
    const shell = $("[data-admin-shell]");
    const groups = $$("[data-nav-group]");

    if (groups.length) {
        let saved = {};
        try { saved = JSON.parse(window.localStorage.getItem(navKey) || "{}") || {}; } catch (e) { saved = {}; }

        groups.forEach((group) => {
            const id = group.dataset.navGroup;
            const toggle = $("[data-nav-toggle]", group);
            const panel = $("[data-nav-panel]", group);
            if (!toggle || !panel) return;

            const hasActive = Boolean($(".is-active", panel));
            const setOpen = (open, persist) => {
                group.classList.toggle("is-open", open);
                toggle.setAttribute("aria-expanded", String(open));
                panel.hidden = !open;
                if (persist) {
                    saved[id] = open;
                    try { window.localStorage.setItem(navKey, JSON.stringify(saved)); } catch (e) { /* storage unavailable */ }
                }
            };

            setOpen(hasActive || saved[id] !== false, false);

            toggle.addEventListener("click", () => {
                if (shell && shell.classList.contains("is-collapsed") && window.matchMedia("(min-width: 961px)").matches) {
                    shell.classList.remove("is-collapsed");
                    const collapse = $("[data-admin-collapse]");
                    if (collapse) {
                        collapse.setAttribute("aria-expanded", "true");
                        collapse.setAttribute("aria-label", "Collapse sidebar");
                        collapse.title = "Collapse sidebar";
                    }
                    setOpen(true, true);
                    try { window.localStorage.setItem("vjf-admin-sidebar", "0"); } catch (e) { /* storage unavailable */ }
                    return;
                }
                setOpen(!group.classList.contains("is-open"), true);
            });
        });
    }

    /* Quick create menu ---------------------------------------------------- */
    $$("[data-quick-create]").forEach((menu) => {
        document.addEventListener("click", (event) => {
            if (menu.open && !menu.contains(event.target)) menu.open = false;
        });
        menu.addEventListener("keydown", (event) => {
            if (event.key === "Escape" && menu.open) {
                menu.open = false;
                const summary = $("summary", menu);
                if (summary) summary.focus();
            }
        });
    });

    /* Character counters --------------------------------------------------- */
    $$("[data-counter]").forEach((field) => {
        const target = $(field.dataset.counter);
        if (!target) return;
        const max = field.getAttribute("maxlength") || field.dataset.max || "";
        const update = () => { target.textContent = max ? `${field.value.length} / ${max}` : String(field.value.length); };
        field.addEventListener("input", update);
        update();
    });

    /* Amount / target prefill chips --------------------------------------- */
    $$("[data-prefill]").forEach((chip) => {
        chip.addEventListener("click", () => {
            const target = $(chip.dataset.prefill);
            if (!target) return;
            target.value = chip.dataset.value || chip.textContent.trim();
            target.dispatchEvent(new Event("input", { bubbles: true }));
            target.dispatchEvent(new Event("change", { bubbles: true }));
            $$("[data-prefill]", chip.closest("[data-prefill-group]") || chip.parentElement).forEach((other) => {
                const selected = other === chip;
                other.classList.toggle("is-selected", selected);
                other.setAttribute("aria-pressed", String(selected));
            });
            target.focus();
        });
    });

    /* Toggle cards: show or hide a dependent block and disable its fields -- */
    $$("[data-toggle-target]").forEach((control) => {
        const target = $(control.dataset.toggleTarget);
        if (!target) return;
        const invert = control.dataset.toggleInvert === "true";
        const apply = () => {
            const show = invert ? !control.checked : control.checked;
            target.hidden = !show;
            $$("input, select, textarea, button", target).forEach((el) => {
                if (el.dataset.alwaysEnabled !== undefined) return;
                el.disabled = !show;
            });
        };
        control.addEventListener("change", apply);
        apply();
    });

    /* Uppercase inputs (PAN) ---------------------------------------------- */
    $$("[data-uppercase]").forEach((input) => {
        input.addEventListener("input", () => {
            const start = input.selectionStart;
            const end = input.selectionEnd;
            const upper = input.value.toUpperCase();
            if (upper !== input.value) {
                input.value = upper;
                try { input.setSelectionRange(start, end); } catch (e) { /* unsupported input type */ }
            }
        });
    });

    /* Slug generated from title ------------------------------------------- */
    $$("[data-slug]").forEach((slug) => {
        const source = $(slug.dataset.slugSource);
        if (!source) return;
        const slugify = (value) => value
            .toLowerCase()
            .normalize("NFKD")
            .replace(/[\u0300-\u036f]/g, "")
            .replace(/[^a-z0-9]+/g, "-")
            .replace(/^-+|-+$/g, "")
            .slice(0, 120);
        if (!slug.value.trim()) slug.value = slugify(source.value);
        source.addEventListener("input", () => {
            if (slug.dataset.touched === "1") return;
            slug.value = slugify(source.value);
        });
        slug.addEventListener("input", () => {
            slug.dataset.touched = slug.value.trim() ? "1" : "0";
        });
    });

    /* Donation live summary ------------------------------------------------ */
    const donationSummary = $("[data-donation-summary]");
    if (donationSummary) {
        const amount = $("#don-amount");
        const campaign = $("#don-campaign");
        const donor = $("#don-name");
        const anonymous = $("input[name='IsAnonymous']");
        const status = () => {
            const checked = $("input[name='Status']:checked");
            return checked ? checked.value : "Confirmed";
        };
        const money = (value) => {
            const number = Number(value);
            return Number.isFinite(number) && number > 0
                ? "INR " + number.toLocaleString("en-IN", { maximumFractionDigits: 2 })
                : "INR —";
        };
        const update = () => {
            const set = (key, value) => {
                const el = $(`[data-sum-${key}]`, donationSummary);
                if (el) el.textContent = value;
            };
            set("amount", money(amount ? amount.value : ""));
            const isAnonymous = anonymous && anonymous.checked;
            set("donor", isAnonymous ? "Anonymous donor" : (donor && donor.value.trim()) || "Donor not named yet");
            const option = campaign && campaign.selectedOptions[0];
            set("cause", option && option.value ? option.textContent : "General fund");
            set("status", status() === "Pending" ? "Pending verification" : "Confirmed payment");
        };
        [amount, campaign, donor, anonymous].forEach((el) => {
            if (!el) return;
            el.addEventListener("input", update);
            el.addEventListener("change", update);
        });
        $$("input[name='Status']").forEach((radio) => radio.addEventListener("change", update));
        update();
    }

    /* Campaign live preview ------------------------------------------------ */
    const campaignPreview = $("[data-campaign-preview]");
    if (campaignPreview) {
        const title = $("#camp-title");
        const tagline = $("#camp-tagline");
        const target = $("#camp-target");
        const raised = $("#camp-raised");
        const state = $("#camp-state");
        const statusSelect = $("#camp-status");
        const money = (value) => {
            const number = Number(value);
            return Number.isFinite(number) && number > 0
                ? "INR " + number.toLocaleString("en-IN", { maximumFractionDigits: 0 })
                : "INR 0";
        };
        const update = () => {
            const set = (key, value) => {
                const el = $(`[data-prev-${key}]`, campaignPreview);
                if (el) el.textContent = value;
            };
            set("title", (title && title.value.trim()) || "Untitled campaign");
            set("tagline", (tagline && tagline.value.trim()) || "Add a one-line tagline to show here.");
            set("target", money(target ? target.value : ""));
            set("raised", money(raised ? raised.value : ""));
            const goal = Number(target ? target.value : 0);
            const have = Number(raised ? raised.value : 0);
            const pct = goal > 0 ? Math.min(100, Math.round((have / goal) * 100)) : 0;
            const bar = $("[data-prev-bar]", campaignPreview);
            if (bar) bar.style.width = pct + "%";
            set("percent", goal > 0 ? pct + "% of goal" : "Set a target amount");
            const published = statusSelect && statusSelect.value === "Published";
            const archived = state && state.value === "Archived";
            set("state", archived ? "Archived" : published ? "Published on website" : "Draft");
        };
        [title, tagline, target, raised].forEach((el) => {
            if (!el) return;
            el.addEventListener("input", update);
        });
        [state, statusSelect].forEach((el) => {
            if (el) el.addEventListener("change", update);
        });
        update();
    }

    /* Coordinator repeater ------------------------------------------------- */
    $$("[data-repeater]").forEach((repeater) => {
        const template = $("template[data-repeater-template]", repeater.closest("[data-repeater-wrap]") || repeater);
        const addButton = $("[data-repeater-add]", repeater.closest("[data-repeater-wrap]") || repeater);
        const reindex = () => {
            $$("[data-repeater-row]", repeater).forEach((row, index) => {
                $$("[name]", row).forEach((field) => {
                    field.name = field.name.replace(/Drive\.Coordinators\[\d+\]/, `Drive.Coordinators[${index}]`);
                });
                $$(".input", row).forEach((input) => input.setAttribute("aria-label", input.getAttribute("aria-label") || input.placeholder || "Coordinator field"));
            });
        };
        if (template && addButton) {
            addButton.addEventListener("click", () => {
                const index = $$("[data-repeater-row]", repeater).length;
                const wrapper = document.createElement("div");
                wrapper.innerHTML = template.innerHTML.replace(/__index__/g, String(index)).trim();
                const row = wrapper.firstElementChild;
                if (!row) return;
                repeater.appendChild(row);
                reindex();
                const first = $("input", row);
                if (first) first.focus();
            });
        }
        repeater.addEventListener("click", (event) => {
            const remove = event.target.closest("[data-repeater-remove]");
            if (!remove) return;
            const row = remove.closest("[data-repeater-row]");
            if (!row) return;
            const rows = $$("[data-repeater-row]", repeater);
            if (rows.length <= 1) {
                $$("input", row).forEach((input) => { input.value = ""; });
                return;
            }
            row.remove();
            reindex();
        });
    });

    /* Volunteer / option picker filter ------------------------------------ */
    $$("[data-filter-input]").forEach((input) => {
        const scope = input.closest("[data-filter-scope]") || document;
        const list = $(input.dataset.filterList, scope);
        if (!list) return;
        const empty = $("[data-filter-empty]", scope);
        const counter = $("[data-filter-count]", scope);
        const items = $$("[data-filter-item]", list);
        const apply = () => {
            const needle = input.value.trim().toLowerCase();
            let shown = 0;
            items.forEach((item) => {
                const haystack = (item.dataset.filterText || item.textContent || "").toLowerCase();
                const match = !needle || haystack.includes(needle);
                item.hidden = !match;
                if (match) shown += 1;
            });
            if (empty) empty.hidden = shown > 0;
            if (counter) counter.textContent = needle ? `${shown} of ${items.length} shown` : `${items.length} available`;
        };
        input.addEventListener("input", apply);
        const selectVisible = $("[data-select-visible]", scope);
        if (selectVisible) {
            selectVisible.addEventListener("click", () => {
                items.forEach((item) => {
                    if (item.hidden) return;
                    const box = $("input[type='checkbox']", item);
                    if (box) box.checked = true;
                });
            });
        }
        apply();
    });

    /* Inline validation ---------------------------------------------------- */
    const formControls = (form) => $$("input, select, textarea", form).filter((field) =>
        field.type !== "hidden" && field.type !== "submit" && field.type !== "button" && field.name && !field.disabled);

    const errorFor = (field) => {
        const box = field.closest(".field") || field.closest(".toggle-card") || field.parentElement;
        if (!box) return null;
        let error = $(".field-error[data-js-error]", box);
        if (!error) {
            error = document.createElement("span");
            error.className = "field-error";
            error.dataset.jsError = "true";
            box.appendChild(error);
        }
        return error;
    };

    const validateField = (field) => {
        if (field.disabled || field.closest("[hidden]")) return true;
        const label = field.dataset.label || field.closest(".field")?.querySelector(".field__label, legend")?.textContent?.replace("*", "").trim() || field.name;
        let message = "";
        const value = (field.value || "").trim();

        let required = field.required;
        if (field.dataset.requiredIf) {
            const driver = $(field.dataset.requiredIf);
            required = Boolean(driver && driver.checked);
        } else if (field.dataset.requiredUnless) {
            const driver = $(field.dataset.requiredUnless);
            required = Boolean(driver && !driver.checked);
        }
        if (required && field.type === "checkbox" && !field.checked) message = `Please tick ${label.toLowerCase()}.`;
        else if (required && !value && field.type !== "checkbox") message = field.dataset.requiredMessage || `${label} is required.`;
        else if (value && field.type === "email" && !/^[^@\s]+@[^@\s]+\.[^@\s]+$/.test(value)) message = "Enter a valid email address, like name@example.com.";
        else if (value && field.dataset.pattern && !(new RegExp(field.dataset.pattern).test(value))) message = field.dataset.patternMessage || `${label} is not in the right format.`;
        else if (value && field.type === "number") {
            const number = Number(value);
            if (field.min !== "" && number < Number(field.min)) message = field.dataset.minMessage || `${label} must be at least ${field.min}.`;
            else if (field.max !== "" && number > Number(field.max)) message = field.dataset.maxMessage || `${label} must be ${Number(field.max).toLocaleString("en-IN")} or less.`;
        } else if (value && field.dataset.after) {
            const start = $(field.dataset.after);
            if (start && start.value && new Date(value) <= new Date(start.value)) message = field.dataset.afterMessage || "This must be after the start date and time.";
        }

        const box = field.closest(".field") || field.closest(".toggle-card") || field.parentElement;
        const error = box ? $(".field-error[data-js-error]", box) : null;
        if (message) {
            const target = errorFor(field);
            if (target) target.textContent = message;
            field.setAttribute("aria-invalid", "true");
            if (target && box) {
                if (!target.id) target.id = (field.id || field.name) + "-js-error";
                field.setAttribute("aria-describedby", target.id);
            }
            return false;
        }
        if (error) error.textContent = "";
        field.removeAttribute("aria-invalid");
        return true;
    };

    $$("form[data-validate]").forEach((form) => {
        const alertBox = $("[data-form-alert]", form);
        const showAlert = (count) => {
            if (!alertBox) return;
            if (count > 0) {
                alertBox.hidden = false;
                alertBox.textContent = count === 1
                    ? "One field below needs attention before this can be saved."
                    : `${count} fields below need attention before this can be saved.`;
            } else {
                alertBox.hidden = true;
                alertBox.textContent = "";
            }
        };

        form.addEventListener("input", (event) => {
            const field = event.target;
            if (field.matches && field.matches("input, select, textarea") && field.getAttribute("aria-invalid") === "true") validateField(field);
        });
        form.addEventListener("change", (event) => {
            const field = event.target;
            if (field.matches && field.matches("input, select, textarea") && field.getAttribute("aria-invalid") === "true") validateField(field);
        });

        form.addEventListener("submit", (event) => {
            const invalid = formControls(form).filter((field) => !validateField(field));
            if (invalid.length) {
                event.preventDefault();
                showAlert(invalid.length);
                const first = invalid[0];
                if (first) {
                    first.focus({ preventScroll: true });
                    const box = first.closest(".field, .toggle-card, .form-section") || first;
                    const reduce = window.matchMedia("(prefers-reduced-motion: reduce)").matches;
                    box.scrollIntoView({ behavior: reduce ? "auto" : "smooth", block: "center" });
                }
                return;
            }
            showAlert(0);
            const submit = event.submitter || $("button[type='submit'], input[type='submit']", form);
            if (submit) {
                const label = submit.dataset.savingLabel || "Saving…";
                window.setTimeout(() => {
                    if (submit.tagName === "INPUT") submit.value = label;
                    else submit.textContent = label;
                    submit.disabled = true;
                    submit.classList.add("is-saving");
                }, 0);
            }
        });
    });
})();
