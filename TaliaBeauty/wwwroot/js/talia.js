document.addEventListener("DOMContentLoaded", () => {
    const navbar = document.querySelector(".talia-navbar");
    const updateNavbar = () => navbar?.classList.toggle("scrolled", window.scrollY > 32);
    updateNavbar();
    window.addEventListener("scroll", updateNavbar, { passive: true });

    const reducedMotion = window.matchMedia("(prefers-reduced-motion: reduce)").matches;
    const revealItems = document.querySelectorAll(".reveal");
    if (reducedMotion || !("IntersectionObserver" in window)) {
        revealItems.forEach(item => item.classList.add("visible"));
    } else {
        const observer = new IntersectionObserver(entries => {
            entries.forEach(entry => {
                if (entry.isIntersecting) {
                    entry.target.classList.add("visible");
                    observer.unobserve(entry.target);
                }
            });
        }, { threshold: 0.08, rootMargin: "0px 0px -32px" });
        revealItems.forEach(item => observer.observe(item));
    }

    const nav = document.getElementById("navMain");
    nav?.querySelectorAll("a").forEach(link => link.addEventListener("click", () => {
        const instance = bootstrap.Collapse.getInstance(nav);
        instance?.hide();
    }));
});
