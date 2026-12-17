document.getElementById("boom").addEventListener("click", function () {
    window.dispatchEvent(new ErrorEvent("error", { message: "Simulated script failure", filename: "/js/admin.js", lineno: 42, colno: 7 }));
});
