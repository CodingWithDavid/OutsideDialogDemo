// Opens and tracks the detached panel windows. Only the main window loads this module.
// Requests and results are JSON strings so the .NET side can use source-generated serializers.

const windows = new Map(); // panel id -> { win, kind, timer, closed }

function result(ok, kind, error) {
    return JSON.stringify({ ok, kind: kind ?? null, error: error ?? null });
}

export function capabilities() {
    return JSON.stringify({
        pictureInPicture: "documentPictureInPicture" in window,
        multiScreen: "getScreenDetails" in window,
        secureContext: window.isSecureContext
    });
}

function track(id, win, kind, dotNetRef) {
    const entry = { win, kind, timer: 0, closed: null };
    entry.closed = () => {
        if (windows.get(id) !== entry) {
            return;
        }
        clearInterval(entry.timer);
        windows.delete(id);
        dotNetRef.invokeMethodAsync("OnPanelClosed", id);
    };
    if (kind === "pip") {
        win.addEventListener("pagehide", entry.closed);
    }
    // A popup navigates, so its own pagehide listener would be lost. Polling covers both kinds.
    entry.timer = setInterval(() => {
        if (win.closed) {
            entry.closed();
        }
    }, 500);
    windows.set(id, entry);
}

async function targetPosition(request) {
    const offset = request.offset ?? 0;
    let left = window.screenX + window.outerWidth - 120 + offset;
    let top = window.screenY + 70 + offset;
    if (request.otherScreen && "getScreenDetails" in window) {
        try {
            const details = await window.getScreenDetails();
            const other = details.screens.find((s) => s !== details.currentScreen) ?? details.currentScreen;
            left = other.availLeft + 40 + offset * 6;
            top = other.availTop + 40;
        } catch {
            // Permission declined: keep the default position.
        }
    }
    return { left: Math.round(left), top: Math.round(top) };
}

export async function open(requestJson, dotNetRef) {
    const request = JSON.parse(requestJson);

    const existing = windows.get(request.id);
    if (existing) {
        existing.win.focus?.();
        return result(true, existing.kind);
    }

    const url = new URL(request.route, document.baseURI).href;
    const hasPip = "documentPictureInPicture" in window;
    const usePip = request.mode === "pip" || (request.mode === "auto" && request.preferPictureInPicture && hasPip);

    try {
        if (usePip) {
            if (!hasPip) {
                return result(false, null, "Picture-in-Picture is not available in this browser. Choose Popup instead.");
            }
            if (window.documentPictureInPicture.window) {
                return result(false, null, "Only one Picture-in-Picture window can be open at a time. Dock the other panel or choose Popup.");
            }
            const win = await window.documentPictureInPicture.requestWindow({ width: request.width, height: request.height });
            win.document.title = request.title;
            win.document.body.style.margin = "0";
            win.document.body.style.height = "100vh";
            win.document.body.style.overflow = "hidden";
            // The picture-in-picture window cannot navigate, so it hosts the panel route in an iframe.
            const frame = win.document.createElement("iframe");
            frame.src = url;
            frame.title = request.title;
            frame.style.cssText = "border:0;width:100%;height:100%;display:block";
            win.document.body.append(frame);
            track(request.id, win, "pip", dotNetRef);
            return result(true, "pip");
        }

        const { left, top } = await targetPosition(request);
        const features = `popup=yes,width=${request.width},height=${request.height},left=${left},top=${top}`;
        const win = window.open(url, "trading-desk-" + request.id, features);
        if (!win) {
            return result(false, null, "The popup was blocked. Allow popups for this site, then try again.");
        }
        track(request.id, win, "popup", dotNetRef);
        return result(true, "popup");
    } catch (error) {
        return result(false, null, error && error.message ? error.message : String(error));
    }
}

export function close(id) {
    const entry = windows.get(id);
    if (entry) {
        entry.win.close();
        entry.closed();
    }
}

export function closeAll() {
    for (const id of [...windows.keys()]) {
        close(id);
    }
}

window.addEventListener("beforeunload", closeAll);
