export function open(dialog, receiver) {
    dialog.addEventListener("cancel", event => {
        event.preventDefault();
        receiver.invokeMethodAsync("Stay");
    }, { once: true });
    dialog.showModal();
    dialog.querySelector(".stay-button").focus();
}
