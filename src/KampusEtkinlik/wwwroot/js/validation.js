// Client-side rules that mirror the server checks, so forms are validated
// with jQuery Validation before they are submitted.
(function ($) {
    // Turkish fallbacks for rules that have no message from the server.
    $.extend($.validator.messages, {
        required: "Bu alan zorunludur.",
        email: "Geçerli bir e-posta adresi girin.",
        number: "Geçerli bir sayı gir.",
        digits: "Yalnızca rakam gir.",
        equalTo: "Değerler eşleşmiyor.",
        maxlength: $.validator.format("En fazla {0} karakter girebilirsin."),
        minlength: $.validator.format("En az {0} karakter girmelisin."),
        range: $.validator.format("{0} ile {1} arasında bir değer gir."),
        max: $.validator.format("{0} veya daha küçük bir değer gir."),
        min: $.validator.format("{0} veya daha büyük bir değer gir.")
    });

    // data-val-after-other="#StartsAt": value must be later than the other field.
    $.validator.addMethod("after", function (value, element, other) {
        const start = $(other).val();
        return this.optional(element) || !start || new Date(value) > new Date(start);
    });
    $.validator.unobtrusive.adapters.add("after", ["other"], function (options) {
        options.rules.after = options.params.other;
        options.messages.after = options.message;
    });

    // data-val-requiredif-field="#RoleCode" data-val-requiredif-value="Producer":
    // required only while the other field has the given value.
    $.validator.addMethod("requiredif", function (value, element, params) {
        return $(params.field).val() !== params.value || $.trim(value) !== "";
    });
    $.validator.unobtrusive.adapters.add("requiredif", ["field", "value"], function (options) {
        options.rules.requiredif = { field: options.params.field, value: options.params.value };
        options.messages.requiredif = options.message;
    });

    $(function () {
        // Re-check the end time when the start time changes.
        $("[data-val-after-other]").each(function () {
            const end = $(this);
            $(end.data("valAfterOther")).on("change", function () {
                if (end.val()) {
                    end.valid();
                }
            });
        });

        // The club field only matters for producers: show it only for that role.
        $("[data-val-requiredif-field]").each(function () {
            const field = $(this);
            const group = field.closest(".mb-3");
            const role = $(field.data("valRequiredifField"));
            const value = field.data("valRequiredifValue");
            function toggle() {
                const needed = role.val() === value;
                group.toggle(needed);
                if (!needed) {
                    field.val("");
                }
            }
            role.on("change", toggle);
            toggle();
        });
    });
})(jQuery);
