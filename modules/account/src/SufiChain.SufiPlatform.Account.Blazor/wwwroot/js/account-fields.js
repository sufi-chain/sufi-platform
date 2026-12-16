window.sufiAccountFields = {
    getValue: function (id) {
        var el = document.getElementById(id);
        return el && typeof el.value === "string" ? el.value : "";
    }
};
