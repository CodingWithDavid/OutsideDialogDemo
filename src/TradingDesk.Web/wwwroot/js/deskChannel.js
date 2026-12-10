// BroadcastChannel bridge. Every window of the app (main window, popups, Picture-in-Picture iframes)
// opens the same named channel, so they can exchange JSON strings without a server.

let channel = null;

export function start(dotNetRef) {
    if (channel) {
        return;
    }
    channel = new BroadcastChannel("trading-desk");
    channel.onmessage = (event) => {
        if (typeof event.data === "string") {
            dotNetRef.invokeMethodAsync("OnMessage", event.data);
        }
    };
}

export function post(json) {
    if (channel) {
        channel.postMessage(json);
    }
}

export function stop() {
    if (channel) {
        channel.close();
        channel = null;
    }
}
