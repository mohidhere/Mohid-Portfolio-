document.addEventListener("DOMContentLoaded", function () {

    const sidebar = document.getElementById("adminSidebar");
    const toggle = document.getElementById("sidebarToggle");
    const overlay = document.getElementById("sidebarOverlay");

    if (!sidebar || !toggle || !overlay) {
        return;
    }


    // =========================
    // OPEN SIDEBAR
    // =========================

    function openSidebar() {

        sidebar.classList.add("show");
        overlay.classList.add("show");

        document.body.classList.add("sidebar-open");
    }


    // =========================
    // CLOSE SIDEBAR
    // =========================

    function closeSidebar() {

        sidebar.classList.remove("show");
        overlay.classList.remove("show");

        document.body.classList.remove("sidebar-open");
    }


    // =========================
    // HAMBURGER BUTTON
    // =========================

    toggle.addEventListener("click", function (event) {

        event.preventDefault();

        if (sidebar.classList.contains("show")) {
            closeSidebar();
        } else {
            openSidebar();
        }

    });


    // =========================
    // OVERLAY CLICK
    // =========================

    overlay.addEventListener("click", function () {

        closeSidebar();

    });


    // =========================
    // MENU LINKS
    // =========================

    document.querySelectorAll(".admin-menu a").forEach(function (link) {

        link.addEventListener("click", function () {

            // Mobile only
            if (window.innerWidth <= 768) {

                closeSidebar();

            }

        });

    });


    // =========================
    // ESC KEY
    // =========================

    document.addEventListener("keydown", function (event) {

        if (event.key === "Escape") {

            closeSidebar();

        }

    });


    // =========================
    // WINDOW RESIZE
    // =========================

    window.addEventListener("resize", function () {

        if (window.innerWidth > 768) {

            closeSidebar();

        }

    });

});