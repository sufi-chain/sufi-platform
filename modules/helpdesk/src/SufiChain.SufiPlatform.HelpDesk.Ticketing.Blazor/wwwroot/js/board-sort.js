// Pointer sorting for the help desk board. The gap moves in the page.
// The server is called once, when the pointer is released.

const DRAG_THRESHOLD = 4;

export function attach(root, dotnet) {
    const state = {
        root,
        dotnet,
        active: false,
        dragging: false,
        pointerId: null,
        startX: 0,
        startY: 0,
        offsetX: 0,
        offsetY: 0,
        slot: null,
        ticketId: null,
        float: null,
        placeholder: null,
        suppressClick: false
    };

    const onDown = (event) => onPointerDown(state, event);
    const onMove = (event) => onPointerMove(state, event);
    const onUp = (event) => onPointerUp(state, event);
    const onClick = (event) => {
        if (!state.suppressClick) {
            return;
        }

        state.suppressClick = false;
        event.preventDefault();
        event.stopPropagation();
    };

    root.addEventListener("pointerdown", onDown);
    root.addEventListener("click", onClick, true);
    window.addEventListener("pointermove", onMove);
    window.addEventListener("pointerup", onUp);
    window.addEventListener("pointercancel", onUp);

    return {
        dispose() {
            root.removeEventListener("pointerdown", onDown);
            root.removeEventListener("click", onClick, true);
            window.removeEventListener("pointermove", onMove);
            window.removeEventListener("pointerup", onUp);
            window.removeEventListener("pointercancel", onUp);
            clearDrag(state);
        }
    };
}

function onPointerDown(state, event) {
    if (event.button !== 0 || state.active) {
        return;
    }

    const target = event.target;
    if (!(target instanceof Element)) {
        return;
    }

    const handle = target.closest(".hd-card-handle");
    const card = handle?.closest("article.hd-card");
    const slot = card?.closest(".hd-card-slot");
    const column = slot?.closest("section.hd-col[data-status-id]");
    if (!slot || !column || !state.root.contains(slot)) {
        return;
    }

    const rect = slot.getBoundingClientRect();
    state.active = true;
    state.dragging = false;
    state.pointerId = event.pointerId;
    state.startX = event.clientX;
    state.startY = event.clientY;
    state.offsetX = event.clientX - rect.left;
    state.offsetY = event.clientY - rect.top;
    state.slot = slot;
    state.ticketId = slot.dataset.ticketId;
}

function onPointerMove(state, event) {
    if (!state.active || event.pointerId !== state.pointerId) {
        return;
    }

    if (!state.dragging) {
        const distance = Math.hypot(event.clientX - state.startX, event.clientY - state.startY);
        if (distance < DRAG_THRESHOLD) {
            return;
        }

        beginDrag(state, event);
    }

    moveFloat(state, event);
    const column = columnAt(event.clientX, event.clientY, state);
    if (column) {
        scrollColumn(column, event.clientY);
        placeGap(state, column, event.clientY);
    }

    event.preventDefault();
}

function onPointerUp(state, event) {
    if (!state.active || (event.pointerId !== state.pointerId && event.type !== "pointercancel")) {
        return;
    }

    const ticketId = state.ticketId;
    const placeholder = state.placeholder;
    const column = placeholder?.closest("section.hd-col[data-status-id]");
    const statusId = column?.dataset.statusId ?? "";
    const beforeId = nextTicketId(placeholder, ticketId);
    const dropped = state.dragging && ticketId && statusId;
    if (state.dragging) {
        state.suppressClick = true;
    }

    clearDrag(state);

    if (dropped) {
        state.dotnet.invokeMethodAsync("OnSorted", ticketId, statusId, beforeId);
    }
}

function beginDrag(state, event) {
    const slot = state.slot;
    const rect = slot.getBoundingClientRect();
    state.dragging = true;
    slot.classList.add("hd-card-slot--hidden");

    const placeholder = document.createElement("div");
    placeholder.className = "hd-card-slot hd-card-slot--gap";
    placeholder.style.height = `${rect.height}px`;
    slot.after(placeholder);
    state.placeholder = placeholder;

    const float = slot.querySelector("article.hd-card")?.cloneNode(true);
    if (float instanceof HTMLElement) {
        float.classList.add("hd-card-float");
        float.style.position = "fixed";
        float.style.zIndex = "80";
        float.style.pointerEvents = "none";
        float.style.margin = "0";
        float.style.boxShadow = "0 8px 24px rgba(0,0,0,.18)";
        float.style.width = `${rect.width}px`;
        document.body.appendChild(float);
        state.float = float;
        moveFloat(state, event);
    }

    slot.setPointerCapture?.(event.pointerId);
}

function moveFloat(state, event) {
    const float = state.float;
    if (!float) {
        return;
    }

    float.style.left = `${event.clientX - state.offsetX}px`;
    float.style.top = `${event.clientY - state.offsetY}px`;
}

function columnAt(x, y, state) {
    const float = state.float;
    if (float) {
        float.style.visibility = "hidden";
    }

    const hit = document.elementFromPoint(x, y);
    if (float) {
        float.style.visibility = "";
    }

    const column = hit instanceof Element ? hit.closest("section.hd-col[data-status-id]") : null;
    if (!column || !state.root.contains(column) || column.classList.contains("hd-col--add")) {
        return null;
    }

    return column;
}

function placeGap(state, column, y) {
    const placeholder = state.placeholder;
    const slots = [...column.querySelectorAll(".hd-card-slot:not(.hd-card-slot--hidden):not(.hd-card-slot--gap)")];
    for (const slot of slots) {
        const rect = slot.getBoundingClientRect();
        if (y < rect.top + (rect.height / 2)) {
            if (placeholder.previousElementSibling !== slot.previousElementSibling) {
                slot.before(placeholder);
            }

            return;
        }
    }

    const last = slots[slots.length - 1];
    if (last) {
        if (placeholder.previousElementSibling !== last) {
            last.after(placeholder);
        }

        return;
    }

    const list = column.querySelector(".hd-column");
    if (list && placeholder.parentElement !== list) {
        list.prepend(placeholder);
    }
}

function scrollColumn(column, y) {
    const scroller = column.querySelector(".hd-column");
    if (!scroller) {
        return;
    }

    const rect = scroller.getBoundingClientRect();
    if (y < rect.top + 40) {
        scroller.scrollTop -= 14;
    } else if (y > rect.bottom - 40) {
        scroller.scrollTop += 14;
    }
}

function nextTicketId(placeholder, ticketId) {
    let sibling = placeholder?.nextElementSibling ?? null;
    while (sibling) {
        const id = sibling.dataset?.ticketId;
        if (id && id !== ticketId) {
            return id;
        }

        sibling = sibling.nextElementSibling;
    }

    return null;
}

function clearDrag(state) {
    state.slot?.classList.remove("hd-card-slot--hidden");
    state.placeholder?.remove();
    state.float?.remove();
    state.active = false;
    state.dragging = false;
    state.pointerId = null;
    state.slot = null;
    state.ticketId = null;
    state.float = null;
    state.placeholder = null;
}
