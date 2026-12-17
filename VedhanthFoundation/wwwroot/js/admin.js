/* Admin workspace behaviour: collapsible nav groups and guided record forms. */
(function () {
    "use strict";

    const $ = (sel, root = document) => root.querySelector(sel);
    const $$ = (sel, root = document) => Array.from(root.querySelectorAll(sel));

    /* Frontend error reporter ---------------------------------------------- */
    (() => {
        const seen = new Set();
        const MAX_CARDS = 3;

        const describe = (err) => {
            if (!err) return "Unknown error";
            if (typeof err === "string") return err;
            const name = err.name || "Error";
            const message = err.message || String(err);
            return `${name}: ${message}`;
        };

        const ensureHost = () => {
            let host = $("[data-error-log]");
            if (!host) {
                host = document.createElement("div");
                host.className = "error-log";
                host.setAttribute("data-error-log", "");
                host.setAttribute("role", "alert");
                host.setAttribute("aria-live", "assertive");
                document.body.appendChild(host);
            }
            host.hidden = false;
            return host;
        };

        const removeCard = (card) => {
            if (card.dataset.errorKey) seen.delete(card.dataset.errorKey);
            card.remove();
            const host = $("[data-error-log]");
            if (host && !host.children.length) host.hidden = true;
        };

        const render = (title, detail, source, key) => {
            const host = ensureHost();
            while (host.children.length >= MAX_CARDS) removeCard(host.firstElementChild);

            const card = document.createElement("div");
            card.className = "error-log__card";
            card.dataset.errorKey = key;

            const heading = document.createElement("p");
            heading.className = "error-log__title";
            heading.textContent = title;

            const message = document.createElement("p");
            message.className = "error-log__message";
            message.textContent = "The page hit an unexpected error and stopped that action. Your form entries are still here — check the detail below, then try again or reload the page.";

            const code = document.createElement("code");
            code.className = "error-log__detail";
            code.textContent = source ? `${detail} (${source})` : detail;

            const actions = document.createElement("div");
            actions.className = "error-log__actions";

            const copyBtn = document.createElement("button");
            copyBtn.type = "button";
            copyBtn.className = "btn btn--ghost btn--sm";
            copyBtn.textContent = "Copy details";
            copyBtn.addEventListener("click", () => {
                const text = `${title}\n${detail}${source ? `\n${source}` : ""}`;
                const done = () => {
                    copyBtn.textContent = "Copied";
                    window.setTimeout(() => { copyBtn.textContent = "Copy details"; }, 1600);
                };
                if (navigator.clipboard && navigator.clipboard.writeText) {
                    navigator.clipboard.writeText(text).then(done, () => { copyBtn.textContent = "Press Ctrl+C to copy"; });
                }
            });

            const closeBtn = document.createElement("button");
            closeBtn.type = "button";
            closeBtn.className = "btn btn--ghost btn--sm";
            closeBtn.textContent = "Dismiss";
            closeBtn.addEventListener("click", () => removeCard(card));

            actions.append(copyBtn, closeBtn);
            card.append(heading, message, code, actions);
            host.appendChild(card);
            if (typeof card.scrollIntoView === "function") {
                const reduce = window.matchMedia && window.matchMedia("(prefers-reduced-motion: reduce)").matches;
                card.scrollIntoView({ block: "center", behavior: reduce ? "auto" : "smooth" });
            }
        };

        const report = (title, err, source) => {
            const detail = describe(err);
            const key = `${title}|${detail}|${source || ""}`;
            console.error(`[Vedhanth admin] ${title}: ${detail}${source ? ` (${source})` : ""}`, err);
            if (seen.has(key)) return;
            seen.add(key);
            render(title, detail, source, key);
        };

        window.addEventListener("error", (event) => {
            if (event.target && event.target !== window) return;
            const where = event.filename ? `${event.filename.split("/").pop()}:${event.lineno}:${event.colno}` : "";
            report("Something went wrong on this page", event.error || event.message || "Script error", where);
        });

        window.addEventListener("unhandledrejection", (event) => {
            report("A background action failed", event.reason || "The request did not complete", "");
        });
    })();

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
    $$("[data-counter]").forEach((counter) => {
        const target = $(counter.dataset.counter);
        if (!target || typeof target.value === "undefined") return;
        const max = target.getAttribute("maxlength") || counter.dataset.max || "";
        const update = () => {
            counter.textContent = max ? `${target.value.length} / ${max}` : String(target.value.length);
        };
        target.addEventListener("input", update);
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
        const scope = repeater.closest("[data-repeater-wrap]") || repeater;
        const template = $("template[data-repeater-template]", scope);
        const addButton = $("[data-repeater-add]", scope);
        const status = $("[data-repeater-status]", scope);
        const labels = $("[data-repeater-labels]", scope);
        const empty = $("[data-repeater-empty]", scope);
        const announce = (text) => { if (status) status.textContent = text; };
        const syncRowRequirements = (row) => {
            const inputs = $$("input", row);
            const name = $("input[name$='.DisplayName']", row);
            if (!name) return;
            const othersFilled = inputs.some((input) => input !== name && input.value.trim() !== "");
            name.required = othersFilled;
            name.dataset.requiredMessage = "Enter the coordinator name, or remove this row.";
            if (name.getAttribute("aria-invalid") === "true") validateField(name);
        };
        const syncState = () => {
            const rows = $$("[data-repeater-row]", repeater);
            if (labels) labels.hidden = rows.length === 0;
            if (empty) empty.hidden = rows.length > 0;
            rows.forEach(syncRowRequirements);
        };
        const reindex = () => {
            $$("[data-repeater-row]", repeater).forEach((row, index) => {
                $$("[name]", row).forEach((field) => {
                    field.name = field.name.replace(/Drive\.Coordinators\[\d+\]/, `Drive.Coordinators[${index}]`);
                });
                $$("[id]", row).forEach((field) => {
                    field.id = field.id.replace(/-\d+$/, `-${index}`);
                });
                $$("label[for]", row).forEach((label) => {
                    label.htmlFor = label.htmlFor.replace(/-\d+$/, `-${index}`);
                });
            });
            syncState();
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
                announce("Coordinator row added. Enter the coordinator name to continue.");
                const first = $("input", row);
                if (first) first.focus();
            });
        }
        repeater.addEventListener("input", (event) => {
            const row = event.target.closest("[data-repeater-row]");
            if (row) syncRowRequirements(row);
        });
        repeater.addEventListener("click", (event) => {
            const remove = event.target.closest("[data-repeater-remove]");
            if (!remove) return;
            const row = remove.closest("[data-repeater-row]");
            if (!row) return;
            const rows = $$("[data-repeater-row]", repeater);
            const position = rows.indexOf(row);
            row.remove();
            reindex();
            announce("Coordinator row removed.");
            const remaining = $$("[data-repeater-row]", repeater);
            if (remaining.length > 0) {
                const next = remaining[Math.min(position, remaining.length - 1)];
                const nextInput = $("input", next);
                if (nextInput) nextInput.focus();
            } else if (addButton) {
                addButton.focus();
            }
        });
        window.setTimeout(syncState, 0);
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

    /* Image upload: validate, preview and compression feedback ------------ */
    const UPLOAD_MAX_BYTES = 15 * 1024 * 1024;
    const UPLOAD_MAX_FILES = 12;
    const UPLOAD_TYPES = ["image/jpeg", "image/png", "image/webp", "image/gif"];
    const formatBytes = (bytes) => {
        if (bytes >= 1048576) return `${(bytes / 1048576).toFixed(1)} MB`;
        if (bytes >= 1024) return `${Math.max(1, Math.round(bytes / 1024))} KB`;
        return `${bytes} B`;
    };

    $$("input[type='file'][data-upload-field], input[type='file'][data-image-preview]").forEach((input) => {
        const container = input.closest(".media-field, .media-drop") || input.parentElement;
        const multi = Boolean(input.multiple);
        const maxBytes = Number(input.dataset.maxBytes) || UPLOAD_MAX_BYTES;
        const maxFiles = Number(input.dataset.maxFiles) || (multi ? UPLOAD_MAX_FILES : 1);
        const singlePreview = input.dataset.imagePreview ? $(input.dataset.imagePreview) : null;
        let previewList = $("[data-upload-previews]", container);
        if (!previewList && multi) {
            previewList = document.createElement("div");
            previewList.className = "upload-previews";
            previewList.dataset.uploadPreviews = "";
            previewList.setAttribute("aria-hidden", "true");
            previewList.hidden = true;
            const anchor = container.classList.contains("media-field") ? ($(".media-field__row", container) || container) : container;
            anchor.after(previewList);
        }
        let status = $("[data-upload-status]", container);
        if (!status) {
            status = document.createElement("p");
            status.className = "upload-status";
            status.dataset.uploadStatus = "";
            status.setAttribute("role", "status");
            status.setAttribute("aria-live", "polite");
            status.hidden = true;
            const hint = $(".media-drop__hint", container);
            if (hint) hint.before(status);
            else container.appendChild(status);
        }
        let objectUrls = [];

        const setStatus = (kind, text) => {
            status.hidden = !text;
            status.className = "upload-status" + (kind ? ` is-${kind}` : "");
            status.textContent = text || "";
        };
        const clearPreviews = () => {
            objectUrls.forEach((url) => URL.revokeObjectURL(url));
            objectUrls = [];
            if (previewList) {
                previewList.innerHTML = "";
                previewList.hidden = true;
            }
            if (singlePreview) {
                delete singlePreview.dataset.objectUrl;
                if (singlePreview.dataset.keepSrc) {
                    singlePreview.src = singlePreview.dataset.keepSrc;
                    singlePreview.hidden = singlePreview.dataset.keepHidden === "true";
                } else if (!singlePreview.getAttribute("src")) {
                    singlePreview.hidden = true;
                }
            }
        };

        input.addEventListener("change", () => {
            const previous = singlePreview && singlePreview.dataset.objectUrl;
            if (previous) {
                if (!singlePreview.dataset.keepSrc && singlePreview.getAttribute("src")) {
                    singlePreview.dataset.keepSrc = singlePreview.getAttribute("src");
                    singlePreview.dataset.keepHidden = singlePreview.hidden ? "true" : "false";
                }
                if (singlePreview.dataset.keepSrc && singlePreview.dataset.keepHidden === undefined) {
                    singlePreview.dataset.keepHidden = "false";
                }
            }
            clearPreviews();
            const files = Array.from(input.files || []);
            if (!files.length) {
                input.removeAttribute("aria-invalid");
                setStatus("", "");
                return;
            }
            const errors = [];
            if (files.length > maxFiles) {
                errors.push(maxFiles === 1
                    ? "Choose one image for this field."
                    : `Choose up to ${maxFiles} images at a time. You selected ${files.length}.`);
            }
            files.forEach((file) => {
                const looksLikeImage = UPLOAD_TYPES.includes(file.type) || /\.(jpe?g|png|webp|gif)$/i.test(file.name);
                if (!looksLikeImage) errors.push(`${file.name}: only JPG, PNG, WebP or GIF images can be uploaded.`);
                else if (file.size === 0) errors.push(`${file.name} is empty. Choose another file.`);
                else if (file.size > maxBytes) errors.push(`${file.name} is ${formatBytes(file.size)} — the limit is ${formatBytes(maxBytes)}.`);
            });
            if (errors.length) {
                input.value = "";
                input.setAttribute("aria-invalid", "true");
                setStatus("error", errors.join(" "));
                return;
            }
            input.removeAttribute("aria-invalid");
            const total = files.reduce((sum, file) => sum + file.size, 0);
            if (multi && previewList) {
                files.forEach((file) => {
                    const url = URL.createObjectURL(file);
                    objectUrls.push(url);
                    const item = document.createElement("figure");
                    item.className = "upload-preview";
                    const img = document.createElement("img");
                    img.src = url;
                    img.alt = "";
                    const caption = document.createElement("figcaption");
                    const name = document.createElement("span");
                    name.className = "upload-preview__name";
                    name.textContent = file.name;
                    name.title = file.name;
                    const meta = document.createElement("span");
                    meta.className = "upload-preview__meta";
                    meta.textContent = file.size >= 1024 * 1024 && !file.type.startsWith("image/gif")
                        ? `${formatBytes(file.size)} · will be compressed`
                        : formatBytes(file.size);
                    caption.append(name, meta);
                    item.append(img, caption);
                    previewList.appendChild(item);
                });
                previewList.hidden = false;
            } else if (singlePreview) {
                if (!singlePreview.dataset.keepSrc) {
                    const src = singlePreview.getAttribute("src");
                    singlePreview.dataset.keepSrc = src || "";
                    singlePreview.dataset.keepHidden = src ? (singlePreview.hidden ? "true" : "false") : "true";
                }
                const url = URL.createObjectURL(files[0]);
                objectUrls.push(url);
                singlePreview.dataset.objectUrl = url;
                singlePreview.src = url;
                singlePreview.hidden = false;
            }
            const hasGif = files.some((file) => file.type === "image/gif" || /\.gif$/i.test(file.name));
            const noun = files.length === 1 ? "1 image" : `${files.length} images`;
            setStatus("ready", `Ready to upload: ${noun} (${formatBytes(total)}). Images are resized to max 1920 px and compressed to WebP on upload${hasGif ? "; GIFs are kept as-is to preserve animation" : ""}.`);
        });
    });

    $$("form").forEach((form) => {
        const inputs = $$("input[type='file'][data-upload-field], input[type='file'][data-image-preview]", form);
        if (!inputs.length) return;
        form.addEventListener("submit", (event) => {
            window.setTimeout(() => {
                if (event.defaultPrevented) return;
                const hasFiles = inputs.some((input) => input.files && input.files.length > 0);
                if (!hasFiles) return;
                const status = $("[data-upload-status]", form);
                if (status) {
                    status.hidden = false;
                    status.className = "upload-status is-uploading";
                    status.textContent = "Compressing and uploading images… this can take a moment for large photos.";
                }
                if (!form.hasAttribute("data-validate")) {
                    const submit = event.submitter || $("button[type='submit'], input[type='submit']", form);
                    if (submit) {
                        const label = submit.dataset.uploadingLabel || "Uploading…";
                        submit.dataset.idleLabel = submit.tagName === "INPUT" ? submit.value : submit.textContent;
                        if (submit.tagName === "INPUT") submit.value = label;
                        else submit.textContent = label;
                        submit.disabled = true;
                    }
                }
            }, 0);
        });
    });

    window.addEventListener("pageshow", () => {
        $$("form button[type='submit'][disabled][data-idle-label], form input[type='submit'][disabled][data-idle-label]").forEach((submit) => {
            submit.disabled = false;
            if (submit.tagName === "INPUT") submit.value = submit.dataset.idleLabel;
            else submit.textContent = submit.dataset.idleLabel;
        });
        $$(".upload-status.is-uploading").forEach((status) => {
            status.className = "upload-status";
            status.hidden = true;
            status.textContent = "";
        });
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

    /* CMS visibility and order --------------------------------------------- */
    $$("form[data-cms-form]").forEach((form) => {
        const section = form.closest(".cms-section") || document;
        const rows = () => $$("[data-cms-row]", form);
        const orders = () => rows().map((row) => $("[data-cms-order]", row));

        const updateLiveCount = () => {
            const all = rows();
            const live = all.filter((row) => row.dataset.cmsPublished === "true" && $(".cms-toggle input[type='checkbox']", row)?.checked).length;
            const badge = $("[data-cms-live-count]", section);
            if (badge) badge.textContent = `${live} of ${all.length} live`;
        };

        const submitForm = () => {
            if (form.dataset.submitting === "true") return;
            form.dataset.submitting = "true";
            if (typeof form.requestSubmit === "function") form.requestSubmit();
            else form.submit();
        };

        form.addEventListener("change", (event) => {
            const box = event.target.closest(".cms-toggle input[type='checkbox']");
            if (!box) return;
            const label = box.closest(".cms-toggle")?.querySelector("span");
            if (label) label.textContent = box.checked ? "Shown" : "Hidden";
            updateLiveCount();
        });

        form.addEventListener("click", (event) => {
            const btn = event.target.closest("[data-cms-move]");
            if (!btn || btn.disabled) return;
            const all = rows();
            const row = btn.closest("[data-cms-row]");
            const index = all.indexOf(row);
            const target = btn.dataset.cmsMove === "up" ? index - 1 : index + 1;
            if (index < 0 || target < 0 || target >= all.length) return;

            const inputs = orders();
            if ((Number(inputs[index].value) || 0) === (Number(inputs[target].value) || 0)) {
                inputs.forEach((input, i) => { input.value = String(i + 1); });
            }
            const swap = inputs[index].value;
            inputs[index].value = inputs[target].value;
            inputs[target].value = swap;
            submitForm();
        });
    });
})();
