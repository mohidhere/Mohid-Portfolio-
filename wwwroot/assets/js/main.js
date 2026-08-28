(function () {

    "use strict";


    /* =========================================================
       GLOBAL DOM REFERENCES
    ========================================================= */

    const body = document.body;

    const header =
        document.getElementById("header");

    const themeToggle =
        document.getElementById("theme-toggle");

    const themeIcon =
        themeToggle
            ? themeToggle.querySelector("i")
            : null;

    const mobileNavToggle =
        document.querySelector(".mobile-nav-toggle");

    const mobileNavIcon =
        mobileNavToggle
            ? mobileNavToggle.querySelector("i")
            : null;

    const navMenu =
        document.getElementById("navmenu");

    const scrollTop =
        document.getElementById("scroll-top");

    const navLinks =
        document.querySelectorAll(
            "#navmenu a[href^='#']"
        );

    const reduceMotion =
        window.matchMedia &&
        window.matchMedia(
            "(prefers-reduced-motion: reduce)"
        ).matches;


    /* =========================================================
       PAGE LOAD — ALWAYS START FROM TOP
    ========================================================= */

    if ("scrollRestoration" in history) {

        history.scrollRestoration = "manual";

    }


    function resetPagePosition() {

        if (window.location.hash) {
            return;
        }

        window.scrollTo({
            top: 0,
            left: 0,
            behavior: "auto"
        });

    }


    window.addEventListener(
        "load",
        resetPagePosition,
        {
            once: true
        }
    );


    /* =========================================================
       THEME SYSTEM
    ========================================================= */

    function updateThemeButton(theme) {

        if (!themeToggle) {
            return;
        }


        const isLight =
            theme === "light";


        if (themeIcon) {

            themeIcon.className =
                isLight
                    ? "bi bi-sun-fill"
                    : "bi bi-moon-fill";

        }


        themeToggle.setAttribute(
            "aria-label",
            isLight
                ? "Switch to dark mode"
                : "Switch to light mode"
        );


        themeToggle.setAttribute(
            "title",
            isLight
                ? "Switch to dark mode"
                : "Switch to light mode"
        );


        themeToggle.setAttribute(
            "aria-pressed",
            isLight ? "true" : "false"
        );

    }


    function applyTheme(theme) {

        const normalizedTheme =
            theme === "light"
                ? "light"
                : "dark";


        const isLight =
            normalizedTheme === "light";


        body.classList.remove(
            "dark-mode",
            "light-mode"
        );


        body.classList.add(
            isLight
                ? "light-mode"
                : "dark-mode"
        );


        updateThemeButton(
            normalizedTheme
        );

    }


    /* =========================================================
       LOAD SAVED THEME
    ========================================================= */

    let savedTheme = "dark";


    try {

        const storedTheme =
            localStorage.getItem(
                "mohid-theme"
            );


        if (
            storedTheme === "light" ||
            storedTheme === "dark"
        ) {

            savedTheme = storedTheme;

        }

    }
    catch (error) {

        console.warn(
            "Theme preference could not be loaded.",
            error
        );

    }


    applyTheme(savedTheme);


    /* =========================================================
       THEME TOGGLE CLICK
    ========================================================= */

    if (themeToggle) {

        themeToggle.addEventListener(
            "click",
            function () {

                const isLight =
                    body.classList.contains(
                        "light-mode"
                    );


                const newTheme =
                    isLight
                        ? "dark"
                        : "light";


                body.classList.add(
                    "theme-changing"
                );


                applyTheme(
                    newTheme
                );


                try {

                    localStorage.setItem(
                        "mohid-theme",
                        newTheme
                    );

                }
                catch (error) {

                    console.warn(
                        "Theme preference could not be saved.",
                        error
                    );

                }


                window.setTimeout(
                    function () {

                        body.classList.remove(
                            "theme-changing"
                        );

                    },
                    reduceMotion
                        ? 0
                        : 400
                );

            }
        );

    }


    /* =========================================================
       HEADER SCROLL EFFECT
    ========================================================= */

    function toggleScrolled() {

        if (!header) {
            return;
        }


        if (window.scrollY > 50) {

            body.classList.add(
                "scrolled"
            );

        }
        else {

            body.classList.remove(
                "scrolled"
            );

        }

    }


    window.addEventListener(
        "scroll",
        toggleScrolled,
        {
            passive: true
        }
    );


    window.addEventListener(
        "load",
        toggleScrolled,
        {
            once: true
        }
    );


    /* =========================================================
       MOBILE NAVIGATION
    ========================================================= */

    function setMobileNavState(open) {

        const shouldOpen =
            Boolean(open);


        body.classList.toggle(
            "mobile-nav-active",
            shouldOpen
        );


        if (mobileNavToggle) {

            mobileNavToggle.setAttribute(
                "aria-expanded",
                shouldOpen
                    ? "true"
                    : "false"
            );


            mobileNavToggle.setAttribute(
                "aria-label",
                shouldOpen
                    ? "Close navigation menu"
                    : "Open navigation menu"
            );


            mobileNavToggle.setAttribute(
                "title",
                shouldOpen
                    ? "Close navigation menu"
                    : "Open navigation menu"
            );

        }


        if (mobileNavIcon) {

            mobileNavIcon.classList.toggle(
                "bi-list",
                !shouldOpen
            );


            mobileNavIcon.classList.toggle(
                "bi-x",
                shouldOpen
            );

        }

    }


    function toggleMobileNav() {

        const isOpen =
            body.classList.contains(
                "mobile-nav-active"
            );


        setMobileNavState(
            !isOpen
        );

    }


    if (mobileNavToggle) {

        mobileNavToggle.addEventListener(
            "click",
            toggleMobileNav
        );

    }


    /* =========================================================
       CLOSE MOBILE NAV — NAV LINK
    ========================================================= */

    navLinks.forEach(
        function (link) {

            link.addEventListener(
                "click",
                function () {

                    if (
                        body.classList.contains(
                            "mobile-nav-active"
                        )
                    ) {

                        setMobileNavState(
                            false
                        );

                    }

                }
            );

        }
    );


    /* =========================================================
       CLOSE MOBILE NAV — ESCAPE
    ========================================================= */

    document.addEventListener(
        "keydown",
        function (event) {

            if (
                event.key === "Escape" &&
                body.classList.contains(
                    "mobile-nav-active"
                )
            ) {

                setMobileNavState(
                    false
                );


                if (mobileNavToggle) {

                    mobileNavToggle.focus();

                }

            }

        }
    );


    /* =========================================================
       CLOSE MOBILE NAV — OUTSIDE MENU
    ========================================================= */

    document.addEventListener(
        "click",
        function (event) {

            if (
                !body.classList.contains(
                    "mobile-nav-active"
                )
            ) {
                return;
            }


            if (!navMenu || !mobileNavToggle) {
                return;
            }


            const clickedInsideMenu =
                navMenu.contains(
                    event.target
                );


            const clickedToggle =
                mobileNavToggle.contains(
                    event.target
                );


            if (
                !clickedInsideMenu &&
                !clickedToggle
            ) {

                setMobileNavState(
                    false
                );

            }

        }
    );


    /* =========================================================
       CLOSE MOBILE NAV — DESKTOP RESIZE
    ========================================================= */

    window.addEventListener(
        "resize",
        function () {

            if (
                window.innerWidth > 1199 &&
                body.classList.contains(
                    "mobile-nav-active"
                )
            ) {

                setMobileNavState(
                    false
                );

            }

        },
        {
            passive: true
        }
    );


    /* =========================================================
       SCROLL TOP BUTTON
    ========================================================= */

    function toggleScrollTop() {

        if (!scrollTop) {
            return;
        }


        scrollTop.classList.toggle(
            "active",
            window.scrollY > 300
        );

    }


    if (scrollTop) {

        scrollTop.addEventListener(
            "click",
            function (event) {

                event.preventDefault();


                window.scrollTo({

                    top: 0,
                    left: 0,

                    behavior:
                        reduceMotion
                            ? "auto"
                            : "smooth"

                });

            }
        );

    }


    window.addEventListener(
        "scroll",
        toggleScrollTop,
        {
            passive: true
        }
    );


    window.addEventListener(
        "load",
        toggleScrollTop,
        {
            once: true
        }
    );


    /* =========================================================
       AOS
    ========================================================= */

    function initializeAOS() {

        if (
            typeof AOS === "undefined"
        ) {
            return;
        }


        AOS.init({

            duration:
                reduceMotion
                    ? 0
                    : 900,

            easing: "ease-out-cubic",

            once: true,

            mirror: false,

            offset:
                reduceMotion
                    ? 0
                    : 100,

            delay: 0

        });

    }


    window.addEventListener(
        "load",
        initializeAOS,
        {
            once: true
        }
    );


    /* =========================================================
       TYPED.JS
    ========================================================= */

    function initializeTyped() {

        const typedElement =
            document.querySelector(
                ".typed"
            );


        if (
            !typedElement ||
            typeof Typed === "undefined"
        ) {
            return;
        }


        if (
            typedElement.classList.contains(
                "typed-initialized"
            )
        ) {
            return;
        }


        const items =
            typedElement.getAttribute(
                "data-typed-items"
            );


        if (!items) {
            return;
        }


        const strings =
            items
                .split(",")
                .map(
                    function (item) {

                        return item.trim();

                    }
                )
                .filter(
                    function (item) {

                        return item.length > 0;

                    }
                );


        if (!strings.length) {
            return;
        }


        typedElement.classList.add(
            "typed-initialized"
        );


        try {

            new Typed(
                typedElement,
                {

                    strings: strings,

                    typeSpeed:
                        reduceMotion
                            ? 0
                            : 65,

                    backSpeed:
                        reduceMotion
                            ? 0
                            : 40,

                    backDelay:
                        reduceMotion
                            ? 0
                            : 1800,

                    startDelay:
                        reduceMotion
                            ? 0
                            : 500,

                    loop: true,

                    showCursor:
                        !reduceMotion,

                    cursorChar: "|"

                }
            );

        }
        catch (error) {

            typedElement.classList.remove(
                "typed-initialized"
            );


            console.warn(
                "Typed.js initialization failed:",
                error
            );

        }

    }


    window.addEventListener(
        "load",
        initializeTyped,
        {
            once: true
        }
    );


    /* =========================================================
       SKILLS / PROGRESS BARS
    ========================================================= */

    function initializeSkills() {

        const skillContainers =
            document.querySelectorAll(
                ".skills-animation"
            );


        if (!skillContainers.length) {
            return;
        }


        skillContainers.forEach(
            function (container) {

                const progressBars =
                    container.querySelectorAll(
                        ".progress-bar"
                    );


                if (!progressBars.length) {
                    return;
                }


                let initialized = false;


                function animateSkills() {

                    if (initialized) {
                        return;
                    }


                    initialized = true;


                    progressBars.forEach(
                        function (bar) {

                            const value =
                                parseFloat(
                                    bar.getAttribute(
                                        "aria-valuenow"
                                    )
                                );


                            if (
                                Number.isNaN(value)
                            ) {
                                return;
                            }


                            const safeValue =
                                Math.min(
                                    Math.max(
                                        value,
                                        0
                                    ),
                                    100
                                );


                            bar.style.width =
                                safeValue + "%";

                        }
                    );

                }


                /* -----------------------------------------
                   Waypoints available
                ----------------------------------------- */

                if (
                    typeof Waypoint !== "undefined"
                ) {

                    try {

                        new Waypoint({

                            element: container,

                            offset: "80%",

                            handler: function () {

                                animateSkills();

                                this.destroy();

                            }

                        });

                    }
                    catch (error) {

                        console.warn(
                            "Waypoint initialization failed:",
                            error
                        );


                        animateSkills();

                    }

                }
                else {

                    /* -------------------------------------
                       Fallback without Waypoint
                    ------------------------------------- */

                    const observer =
                        "IntersectionObserver" in window
                            ? new IntersectionObserver(
                                function (
                                    entries,
                                    observerInstance
                                ) {

                                    entries.forEach(
                                        function (entry) {

                                            if (
                                                entry.isIntersecting
                                            ) {

                                                animateSkills();

                                                observerInstance.unobserve(
                                                    entry.target
                                                );

                                            }

                                        }
                                    );

                                },
                                {
                                    threshold: 0.15
                                }
                            )
                            : null;


                    if (observer) {

                        observer.observe(
                            container
                        );

                    }
                    else {

                        animateSkills();

                    }

                }

            }
        );

    }


    window.addEventListener(
        "load",
        initializeSkills,
        {
            once: true
        }
    );


    /* =========================================================
       PURE COUNTER
    ========================================================= */

    function initializeCounter() {

        if (
            typeof PureCounter === "undefined"
        ) {
            return;
        }


        try {

            new PureCounter();

        }
        catch (error) {

            console.warn(
                "PureCounter initialization failed:",
                error
            );

        }

    }


    window.addEventListener(
        "load",
        initializeCounter,
        {
            once: true
        }
    );


    /* =========================================================
       GLIGHTBOX
    ========================================================= */

    function initializeLightbox() {

        if (
            typeof GLightbox === "undefined"
        ) {
            return;
        }


        const lightboxElements =
            document.querySelectorAll(
                ".glightbox"
            );


        if (!lightboxElements.length) {
            return;
        }


        try {

            GLightbox({

                selector: ".glightbox"

            });

        }
        catch (error) {

            console.warn(
                "GLightbox initialization failed:",
                error
            );

        }

    }


    window.addEventListener(
        "load",
        initializeLightbox,
        {
            once: true
        }
    );


    /* =========================================================
       SWIPER
    ========================================================= */

    function initializeSwiper() {

        if (
            typeof Swiper === "undefined"
        ) {
            return;
        }


        document
            .querySelectorAll(
                ".init-swiper"
            )
            .forEach(
                function (element) {

                    if (
                        element.dataset.swiperInitialized ===
                        "true"
                    ) {
                        return;
                    }


                    const configElement =
                        element.querySelector(
                            ".swiper-config"
                        );


                    if (!configElement) {
                        return;
                    }


                    try {

                        const configText =
                            configElement
                                .textContent
                                .trim();


                        if (!configText) {
                            return;
                        }


                        const config =
                            JSON.parse(
                                configText
                            );


                        new Swiper(
                            element,
                            config
                        );


                        element.dataset.swiperInitialized =
                            "true";

                    }
                    catch (error) {

                        console.warn(
                            "Swiper initialization failed:",
                            error
                        );

                    }

                }
            );

    }


    window.addEventListener(
        "load",
        initializeSwiper,
        {
            once: true
        }
    );


    /* =========================================================
       NAVIGATION — ACTIVE SECTION
    ========================================================= */

    function updateScrollSpy() {

        if (!navLinks.length) {
            return;
        }


        const currentPosition =
            window.scrollY +
            (
                header
                    ? header.offsetHeight + 80
                    : 150
            );


        let currentLink = null;


        navLinks.forEach(
            function (link) {

                const hash =
                    link.getAttribute(
                        "href"
                    );


                if (
                    !hash ||
                    hash === "#" ||
                    !hash.startsWith("#")
                ) {
                    return;
                }


                let section = null;


                try {

                    section =
                        document.querySelector(
                            hash
                        );

                }
                catch (error) {

                    return;

                }


                if (!section) {
                    return;
                }


                const sectionTop =
                    section.offsetTop;


                const sectionBottom =
                    sectionTop +
                    section.offsetHeight;


                if (
                    currentPosition >= sectionTop &&
                    currentPosition < sectionBottom
                ) {

                    currentLink = link;

                }

            }
        );


        navLinks.forEach(
            function (link) {

                link.classList.toggle(
                    "active",
                    link === currentLink
                );

            }
        );

    }


    window.addEventListener(
        "scroll",
        updateScrollSpy,
        {
            passive: true
        }
    );


    window.addEventListener(
        "resize",
        updateScrollSpy,
        {
            passive: true
        }
    );


    window.addEventListener(
        "load",
        updateScrollSpy,
        {
            once: true
        }
    );


    /* =========================================================
       SMOOTH NAVIGATION
    ========================================================= */

    function getHeaderOffset() {

        if (!header) {
            return 0;
        }


        return header.offsetHeight;

    }


    function scrollToSection(
        target
    ) {

        if (!target) {
            return;
        }


        const headerHeight =
            getHeaderOffset();


        const targetPosition =
            Math.max(
                0,
                target.getBoundingClientRect().top +
                window.scrollY -
                headerHeight -
                10
            );


        window.scrollTo({

            top: targetPosition,

            behavior:
                reduceMotion
                    ? "auto"
                    : "smooth"

        });

    }


    navLinks.forEach(
        function (link) {

            link.addEventListener(
                "click",
                function (event) {

                    const targetId =
                        this.getAttribute(
                            "href"
                        );


                    if (
                        !targetId ||
                        targetId === "#" ||
                        !targetId.startsWith("#")
                    ) {
                        return;
                    }


                    let target = null;


                    try {

                        target =
                            document.querySelector(
                                targetId
                            );

                    }
                    catch (error) {

                        return;

                    }


                    if (!target) {
                        return;
                    }


                    event.preventDefault();


                    if (
                        body.classList.contains(
                            "mobile-nav-active"
                        )
                    ) {

                        setMobileNavState(
                            false
                        );

                    }


                    scrollToSection(
                        target
                    );


                    try {

                        history.pushState(
                            null,
                            "",
                            targetId
                        );

                    }
                    catch (error) {

                        /*
                         History API may be unavailable
                         in restricted environments.
                        */

                    }

                }
            );

        }
    );


    /* =========================================================
       HANDLE BROWSER BACK / FORWARD
    ========================================================= */

    window.addEventListener(
        "popstate",
        function () {

            const hash =
                window.location.hash;


            if (!hash) {

                window.scrollTo({

                    top: 0,

                    left: 0,

                    behavior:
                        reduceMotion
                            ? "auto"
                            : "smooth"

                });

                return;

            }


            let target = null;


            try {

                target =
                    document.querySelector(
                        hash
                    );

            }
            catch (error) {

                return;

            }


            if (target) {

                scrollToSection(
                    target
                );

            }

        }
    );


    /* =========================================================
       REFRESH AOS
    ========================================================= */

    window.addEventListener(
        "load",
        function () {

            if (
                typeof AOS === "undefined"
            ) {
                return;
            }


            window.setTimeout(
                function () {

                    try {

                        AOS.refresh();

                    }
                    catch (error) {

                        console.warn(
                            "AOS refresh failed:",
                            error
                        );

                    }

                },
                reduceMotion
                    ? 0
                    : 300
            );

        },
        {
            once: true
        }
    );


    /* =========================================================
       INITIAL STATE
    ========================================================= */

    setMobileNavState(
        false
    );


    toggleScrolled();

    toggleScrollTop();

    updateScrollSpy();


})();