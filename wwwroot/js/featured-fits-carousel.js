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

    if (!track || slides.length <= 1) {
        if (prevBtn) prevBtn.hidden = true;
        if (nextBtn) nextBtn.hidden = true;
        return;
    }

    const canLoop = slides.length >= 3;
    const reducedMotion = () => window.matchMedia("(prefers-reduced-motion: reduce)").matches;
    let pendingTarget = null;
    let pendingStartScrollLeft = null;
    let replayDirection = null;
    let rafId = 0;
    let debounceTimer = 0;

    if (canLoop) {
        carousel.dataset.loop = "true";
        if (!CSS.supports("order: sibling-count()")) {
            track.style.setProperty("--children-count", String(slides.length));
        }
    }

    const markers = slides.map((_, idx) => {
        const btn = document.createElement("button");
        btn.type = "button";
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
            markers[i].classList.toggle("is-active", i === idx);
        }
    }

    function updateFiniteButtons(idx) {
        if (canLoop) return;
        if (prevBtn) prevBtn.disabled = idx === 0;
        if (nextBtn) nextBtn.disabled = idx === slides.length - 1;
    }

    function scrollToSlideElement(slide) {
        const trackCenter = track.scrollLeft + track.clientWidth / 2;
        const slideCenter = slide.offsetLeft + slide.offsetWidth / 2;
        const delta = slideCenter - trackCenter;
        if (Math.abs(delta) < 1) return false;
        track.scrollBy({
            left: delta,
            behavior: reducedMotion() ? "auto" : "smooth"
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

        if (!scrollToSlideElement(targetEl)) finishSettle();
    }

    function goToSlide(targetIdx) {
        if (targetIdx === nearestSlideIndex() && pendingTarget == null) return;

        if (canLoop) {
            compensateOrderChange(() => {
                track.style.setProperty("--current", "initial");
            }, false);
        }

        pendingTarget = targetIdx;
        pendingStartScrollLeft = track.scrollLeft;
        setActiveMarker(targetIdx);

        if (!scrollToSlideElement(slides[targetIdx])) finishSettle();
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

        if (canLoop && track.style.getPropertyValue("--current") !== String(current)) {
            compensateOrderChange(() => {
                track.style.setProperty("--current", String(current));
            }, !wasInDomOrder);
        }

        setActiveMarker(current);
        updateFiniteButtons(current);

        if (replayDirection) {
            const dir = replayDirection;
            replayDirection = null;
            step(dir);
        }
    }

    prevBtn?.addEventListener("click", () => step("previous"));
    nextBtn?.addEventListener("click", () => step("next"));

    track.addEventListener("scroll", () => {
        if (pendingTarget !== null) return;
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

    if (canLoop) {
        compensateOrderChange(() => {
            track.style.setProperty("--current", "0");
        }, false);
    }
    setActiveMarker(0);
    updateFiniteButtons(0);
}
