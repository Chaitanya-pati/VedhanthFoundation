/* Scroll motion: GSAP + ScrollTrigger when present, IntersectionObserver fallback. */
(function () {
    "use strict";

    const prefersReduced = window.matchMedia("(prefers-reduced-motion: reduce)").matches;
    const revealTargets = document.querySelectorAll("[data-reveal], [data-reveal-stagger]");

    if (prefersReduced || revealTargets.length === 0) {
        document.documentElement.classList.add("no-motion");
        revealTargets.forEach((el) => el.classList.add("is-visible"));
        return;
    }

    const hasGsap = typeof window.gsap !== "undefined";

    if (hasGsap && window.ScrollTrigger) {
        window.gsap.registerPlugin(window.ScrollTrigger);

        revealTargets.forEach((el) => {
            if (el.hasAttribute("data-reveal-stagger")) {
                const children = Array.from(el.children);
                window.gsap.set(children, { opacity: 0, y: 22 });
                window.ScrollTrigger.create({
                    trigger: el,
                    start: "top 86%",
                    once: true,
                    onEnter: () => window.gsap.to(children, {
                        opacity: 1,
                        y: 0,
                        duration: 0.75,
                        ease: "power3.out",
                        stagger: 0.09
                    })
                });
            } else {
                window.gsap.set(el, { opacity: 0, y: 26 });
                window.ScrollTrigger.create({
                    trigger: el,
                    start: "top 88%",
                    once: true,
                    onEnter: () => window.gsap.to(el, { opacity: 1, y: 0, duration: 0.85, ease: "power3.out" })
                });
            }
        });

        // Gentle parallax on marked media.
        document.querySelectorAll("[data-parallax]").forEach((el) => {
            const strength = Number(el.dataset.parallaxStrength || 40);
            window.gsap.to(el, {
                y: -strength,
                ease: "none",
                scrollTrigger: {
                    trigger: el,
                    start: "top bottom",
                    end: "bottom top",
                    scrub: 0.6
                }
            });
        });

        // Hero entrance.
        const heroCopy = document.querySelector(".hero__copy");
        if (heroCopy) {
            window.gsap.from(heroCopy.children, {
                opacity: 0,
                y: 24,
                duration: 0.9,
                ease: "power3.out",
                stagger: 0.08,
                delay: 0.1
            });
        }

        // Counters for verified statistics only.
        document.querySelectorAll("[data-count]").forEach((el) => {
            const target = Number(el.dataset.count);
            if (!Number.isFinite(target) || target === 0) return;
            const proxy = { value: 0 };
            window.ScrollTrigger.create({
                trigger: el,
                start: "top 90%",
                once: true,
                onEnter: () => window.gsap.to(proxy, {
                    value: target,
                    duration: 1.4,
                    ease: "power2.out",
                    onUpdate: () => { el.textContent = Math.round(proxy.value).toLocaleString("en-IN"); }
                })
            });
        });

        window.ScrollTrigger.refresh();
        return;
    }

    // Fallback: CSS transitions driven by IntersectionObserver.
    if (!("IntersectionObserver" in window)) {
        revealTargets.forEach((el) => el.classList.add("is-visible"));
        return;
    }

    const observer = new IntersectionObserver((entries) => {
        entries.forEach((entry) => {
            if (entry.isIntersecting) {
                entry.target.classList.add("is-visible");
                observer.unobserve(entry.target);
            }
        });
    }, { threshold: 0.12, rootMargin: "0px 0px -8% 0px" });

    revealTargets.forEach((el) => observer.observe(el));
})();
