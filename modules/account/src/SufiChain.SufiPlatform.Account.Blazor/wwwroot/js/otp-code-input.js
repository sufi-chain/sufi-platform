window.sufiOtpCodeInput = {
    ping: function () {
        return true;
    },

    init: function (root, dotNetRef, length, value) {
        if (!root) {
            return;
        }

        var state = {
            root: root,
            dotNetRef: dotNetRef,
            length: length || 6,
            abort: typeof AbortController === "function" ? new AbortController() : null,
            completed: ""
        };
        root._sufiOtp = state;

        var boxes = this.boxes(root);
        var autofill = root.querySelector(".account-otp-autofill");

        var notify = function (code, forceComplete) {
            code = (code || "").replace(/\D/g, "").slice(0, state.length);
            sufiOtpCodeInput.write(root, code);
            if (state.dotNetRef) {
                state.dotNetRef.invokeMethodAsync("OnCodeChanged", code);
            }
            if (forceComplete) {
                state.completed = code;
            }
        };

        boxes.forEach(function (box, index) {
            box.addEventListener("input", function (event) {
                var digits = (event.target.value || "").replace(/\D/g, "");
                if (digits.length > 1) {
                    notify(digits);
                    sufiOtpCodeInput.focusBox(root, Math.min(digits.length, state.length - 1));
                    return;
                }

                event.target.value = digits.slice(-1);
                var code = sufiOtpCodeInput.read(root);
                notify(code);
                if (digits && index < state.length - 1) {
                    sufiOtpCodeInput.focusBox(root, index + 1);
                }
            });

            box.addEventListener("keydown", function (event) {
                if (event.key === "Backspace" && !event.target.value && index > 0) {
                    event.preventDefault();
                    var previous = boxes[index - 1];
                    previous.value = "";
                    previous.focus();
                    notify(sufiOtpCodeInput.read(root));
                } else if (event.key === "ArrowLeft" && index > 0) {
                    event.preventDefault();
                    boxes[index - 1].focus();
                } else if (event.key === "ArrowRight" && index < state.length - 1) {
                    event.preventDefault();
                    boxes[index + 1].focus();
                }
            });

            box.addEventListener("paste", function (event) {
                event.preventDefault();
                var pasted = "";
                if (event.clipboardData) {
                    pasted = event.clipboardData.getData("text") || "";
                }
                notify(pasted);
                var filled = pasted.replace(/\D/g, "").slice(0, state.length);
                sufiOtpCodeInput.focusBox(root, Math.min(Math.max(filled.length - 1, 0), state.length - 1));
            });

            box.addEventListener("focus", function () {
                eventSelect(box);
            });
        });

        if (autofill) {
            autofill.addEventListener("input", function () {
                notify(autofill.value || "");
            });
        }

        this.write(root, value || "");
        this.listenForSms(state, notify);
        if (boxes[0]) {
            boxes[0].focus();
        }
    },

    sync: function (root, value, disabled) {
        if (!root) {
            return;
        }

        this.write(root, value || "");
        this.boxes(root).forEach(function (box) {
            box.disabled = !!disabled;
        });
        var autofill = root.querySelector(".account-otp-autofill");
        if (autofill) {
            autofill.disabled = !!disabled;
        }
    },

    dispose: function (root) {
        if (!root || !root._sufiOtp) {
            return;
        }

        if (root._sufiOtp.abort) {
            root._sufiOtp.abort.abort();
        }
        root._sufiOtp = null;
    },

    listenForSms: function (state, notify) {
        if (!state.abort || !navigator.credentials || !window.OTPCredential) {
            return;
        }

        navigator.credentials.get({
            otp: { transport: ["sms"] },
            signal: state.abort.signal
        }).then(function (credential) {
            if (credential && credential.code) {
                notify(credential.code, true);
            }
        }).catch(function () {
        });
    },

    boxes: function (root) {
        return Array.prototype.slice.call(root.querySelectorAll(".account-otp-box"));
    },

    read: function (root) {
        return this.boxes(root).map(function (box) {
            return (box.value || "").replace(/\D/g, "").slice(-1);
        }).join("");
    },

    write: function (root, value) {
        var digits = (value || "").replace(/\D/g, "");
        this.boxes(root).forEach(function (box, index) {
            box.value = digits.charAt(index) || "";
        });
        var autofill = root.querySelector(".account-otp-autofill");
        if (autofill) {
            autofill.value = digits;
        }
    },

    focusBox: function (root, index) {
        var boxes = this.boxes(root);
        if (boxes[index]) {
            boxes[index].focus();
            eventSelect(boxes[index]);
        }
    }
};

function eventSelect(box) {
    if (box && typeof box.select === "function") {
        box.select();
    }
}
