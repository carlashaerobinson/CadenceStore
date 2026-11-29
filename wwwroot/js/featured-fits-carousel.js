const carousels = document.querySelectorAll(".fits-carousel");

for (const carousel of carousels) {
    initCarousel(carousel);
}

function initCarousel(carousel) {
    const track = carousel.querySelector(".fits-track");
    const slides = Array.from(track?.children ?? []);
    const prevBtn = carousel.querySelector('[data-direction="previous"]');
    const nextBtn = carousel.querySelector('[data-direction="next"]');
    const markersNav = carousel.querySelector(".fits-markers");
    const status = carousel.querySelector('[role="status"]');

    if (!track || slides.length <= 1) {
        if (prevBtn) prevBtn.hidden = true;
        if (nextBtn) nextBtn.hidden = true;
        return;
    }

    const canLoop = slides.length >= 3;
    const reducedMotion = () => window.matchMedia("(prefers-reduced-motion: reduce)").matches;
    let settledIndex = 0;
    let pendingTarget = null;
    let pendingStartScrollLeft = null;
    let replayDirection = null;
    let rafId = 0;
    let debounceTimer = 0;
    let suppressLiveAnnouncements = true;

    if (canLoop) {
        carousel.dataset.loop = "true";
        if (!CSS.supports("order: sibling-count()")) {
            track.style.setProperty("--children-count", String(slides.length));
        }
    }

    // Build direct slide marker buttons from each slide's data-marker-name.
    const markers = slides.map((slide, idx) => {
        const btn = document.createElement("button");
        btn.type = "button";
        btn.setAttribute("aria-label", slide.dataset.markerName || `Slide ${idx + 1}`);
        btn.addEventListener("click", () => goToSlide(idx));
        markersNav?.appendChild(btn);
        return btn;
    });

    function visualSlides() {
        if (!canLoop) return slides;
        return [...slides].sort((a, b) => {
            const orderDiff = Number(getComputedStyle(a).order) - Number(getComputedStyle(b).order);
            return orderDiff !== 0 ? orderDiff : slides.indexOf(a) - slides.indexOf(b);
        });
    }

    function nearestSlideIndex() {
        const center = track.scrollLeft + track.clientWidth / 2;
        let bestIdx = 0;
        let bestDist = Infinity;
        for (let i = 0; i < slides.length; i++) {
            const slideCenter = slides[i].offsetLeft + slides[i].offsetWidth / 2;
            const dist = Math.abs(slideCenter - center);
            if (dist < bestDist) {
                bestDist = dist;
                bestIdx = i;
            }
        }
        return bestIdx;
    }

    function setActiveMarker(idx) {
        for (let i = 0; i < markers.length; i++) {
            if (i === idx) markers[i].setAttribute("aria-current", "true");
            else markers[i].removeAttribute("aria-current");
        }
    }

    function updateFiniteButtons(idx) {
        if (canLoop) return;
        const atStart = idx === 0;
        const atEnd = idx === slides.length - 1;
        if (prevBtn) {
            if (atStart && document.activeElement === prevBtn && nextBtn) nextBtn.focus();
            prevBtn.disabled = atStart;
        }
        if (nextBtn) {
            if (atEnd && document.activeElement === nextBtn && prevBtn) prevBtn.focus();
            nextBtn.disabled = atEnd;
        }
    }

    function scrollToSlideElement(slide, instant = false) {
        const trackCenter = track.scrollLeft + track.clientWidth / 2;
        const slideCenter = slide.offsetLeft + slide.offsetWidth / 2;
        const delta = slideCenter - trackCenter;
        if (Math.abs(delta) < 1) return false;
        track.scrollBy({
            left: delta,
            behavior: instant || reducedMotion() ? "auto" : "smooth"
        });
        return true;
    }

    function compensateOrderChange(applyOrderChange, lockOverflow) {
        const anchor = slides[nearestSlideIndex()];
        const before = anchor.offsetLeft;
        const prevSnap = track.style.scrollSnapType;
        const prevBehavior = track.style.scrollBehavior;
        track.style.scrollSnapType = "none";
        track.style.scrollBehavior = "auto";
        if (lockOverflow) track.style.overflowX = "hidden";

        applyOrderChange();

        const diff = anchor.offsetLeft - before;
        if (diff !== 0) {
            track.scrollLeft += diff;
        }
        // Commit the jump while scrollBehavior is still "auto" before restoring smooth scrolling.
        void track.scrollLeft;
        track.style.scrollBehavior = prevBehavior;

        if (lockOverflow) {
            requestAnimationFrame(() => {
                requestAnimationFrame(() => {
                    track.style.overflowX = "";
                    track.style.scrollSnapType = prevSnap;
                });
            });
        } else {
            track.style.scrollSnapType = prevSnap;
        }
    }

    function step(direction) {
        if (canLoop && track.style.getPropertyValue("--current") === "initial") {
            replayDirection = direction;
            return;
        }

        const ordered = visualSlides();
        const currentEl = slides[pendingTarget ?? nearestSlideIndex()];
        const visIdx = ordered.indexOf(currentEl);
        const nextVisIdx = visIdx + (direction === "next" ? 1 : -1);
        if (nextVisIdx < 0 || nextVisIdx >= ordered.length) return;

        const targetEl = ordered[nextVisIdx];
        const targetIdx = slides.indexOf(targetEl);
        pendingTarget = targetIdx;
        pendingStartScrollLeft = track.scrollLeft;
        setActiveMarker(targetIdx);

        const started = scrollToSlideElement(targetEl);
        if (!started) finishSettle();
    }

    function goToSlide(targetIdx) {
        if (targetIdx === nearestSlideIndex() && pendingTarget == null) return;
        suppressLiveAnnouncements = false;

        if (canLoop) {
            compensateOrderChange(() => {
                track.style.setProperty("--current", "initial");
            }, false);
        }

        pendingTarget = targetIdx;
        pendingStartScrollLeft = track.scrollLeft;
        setActiveMarker(targetIdx);

        const started = scrollToSlideElement(slides[targetIdx]);
        if (!started) finishSettle();
    }

    function finishSettle() {
        if (pendingStartScrollLeft !== null && track.scrollLeft === pendingStartScrollLeft) {
            pendingStartScrollLeft = null;
            return;
        }

        pendingTarget = null;
        pendingStartScrollLeft = null;

        const current = nearestSlideIndex();
        const wasInDomOrder = canLoop && track.style.getPropertyValue("--current") === "initial";

        if (canLoop) {
            const currentVal = track.style.getPropertyValue("--current");
            if (currentVal !== String(current)) {
                compensateOrderChange(() => {
                    track.style.setProperty("--current", String(current));
                }, !wasInDomOrder);
            }
        }

        setActiveMarker(current);
        updateFiniteButtons(current);

        if (!suppressLiveAnnouncements && current !== settledIndex && status) {
            status.textContent = `Slide ${current + 1} of ${slides.length}`;
        }
        settledIndex = current;
        suppressLiveAnnouncements = false;

        if (replayDirection) {
            const dir = replayDirection;
            replayDirection = null;
            step(dir);
        }
    }

    prevBtn?.addEventListener("click", () => {
        suppressLiveAnnouncements = false;
        step("previous");
    });
    nextBtn?.addEventListener("click", () => {
        suppressLiveAnnouncements = false;
        step("next");
    });

    track.addEventListener("scroll", () => {
        if (pendingTarget !== null) return;
        suppressLiveAnnouncements = false;
        if (!rafId) {
            rafId = requestAnimationFrame(() => {
                rafId = 0;
                if (pendingTarget === null) setActiveMarker(nearestSlideIndex());
            });
        }
        if (!("onscrollend" in window)) {
            clearTimeout(debounceTimer);
            debounceTimer = setTimeout(finishSettle, 120);
        }
    }, { passive: true });

    if ("onscrollend" in window) {
        track.addEventListener("scrollend", finishSettle);
    }

    // Initial sync with silent status region.
    if (canLoop) {
        compensateOrderChange(() => {
            track.style.setProperty("--current", "0");
        }, false);
    }
    setActiveMarker(0);
    updateFiniteButtons(0);
    settledIndex = 0;
}
