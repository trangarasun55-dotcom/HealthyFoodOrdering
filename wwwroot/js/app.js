(function () {
  function scrollToElement(id) {
    const target = document.getElementById(id);
    if (!target) return false;

    target.scrollIntoView({ behavior: "smooth", block: "start" });
    return true;
  }

  window.scrollToMenu = function () {
    if (!scrollToElement("menu")) {
      window.location.href = "/Home/Index#menu";
    }
  };

  window.toggleCart = function () {
    document.getElementById("cartPanel")?.classList.toggle("active");
  };

  document.addEventListener("DOMContentLoaded", function () {
    document.querySelectorAll('a[href^="#"]').forEach(function (link) {
      link.addEventListener("click", function (event) {
        const id = this.getAttribute("href").slice(1);
        if (scrollToElement(id)) {
          event.preventDefault();
          history.replaceState(null, "", "#" + id);
        }
      });
    });

    const hash = window.location.hash.replace("#", "");
    if (hash) {
      setTimeout(function () {
        scrollToElement(hash);
      }, 80);
    }
  });
})();
