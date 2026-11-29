jQuery(function ($) {
    var fileInput = document.getElementById("imageFile");
    var urlInput = document.getElementById("ImageUrl");
    if (!fileInput || !urlInput || !$.fn.validate) return;

    var $url = $(urlInput);
    var validator = $url.closest("form").data("validator");
    if (!validator) return;

    var msg = $url.attr("data-val-required") || "Upload an image or enter an image URL.";
    $url.rules("remove", "required");
    $url.rules("add", {
        required: {
            depends: function () {
                return !(fileInput.files && fileInput.files.length > 0);
            }
        },
        messages: {
            required: msg
        }
    });

    fileInput.addEventListener("change", function () {
        validator.element(urlInput);
    });
});
